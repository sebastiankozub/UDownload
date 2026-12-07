import { Inject, Injectable, NgZone } from '@angular/core';
import { EVENT_SOURCE, SearchStream } from '../search-stream';
import { PlaylistDone, PlaylistResult, UtubeApiService, VideoResult } from '../service/utube.service';
import { VideoList } from '../video-list/video-list';

/**
 * The last playlist search and the playlist panel: query, playlists, the opened playlist and its videos.
 * It outlives the page, so leaving the page neither stops nor clears either of them (R14).
 */
@Injectable({ providedIn: 'root' })
export class PlaylistSearchSession {
  query = 'lofi';
  count = 20;
  titleFilter = '';

  /** Playlists in arrival order. */
  playlists: PlaylistResult[] = [];
  /** Pixels scrolled down the playlist list, so a page drawn again lands on the same rows. */
  playlistsScrollOffset = 0;
  readonly search: SearchStream<PlaylistResult>;

  /** The playlist shown in the panel, if any. */
  opened?: PlaylistResult;
  panelCount = 20;
  readonly videoList = new VideoList();
  readonly panel: SearchStream<VideoResult>;

  constructor(
    private utubeService: UtubeApiService,
    ngZone: NgZone,
    @Inject(EVENT_SOURCE) openStream: (url: string) => EventSource) {
    this.search = new SearchStream<PlaylistResult>(
      { running: 'Searching...', name: 'Search', items: 'playlist(s)' }, ngZone, openStream, 'Ready to search.');
    this.panel = new SearchStream<VideoResult>(
      { running: 'Loading playlist...', name: 'Playlist', items: 'video(s)' }, ngZone, openStream, '');
  }

  start() {
    const trimmedQuery = this.query.trim();
    if (!trimmedQuery) {
      this.search.statusMessage = 'Enter a search phrase first.';
      return;
    }

    this.count = clampCount(this.count);
    this.playlists = [];
    this.playlistsScrollOffset = 0;
    const url = this.utubeService.getPlaylistSearchStreamUrl(trimmedQuery, this.count, this.titleFilter.trim());
    this.search.start(url, (playlist) => this.playlists = [...this.playlists, playlist]);
  }

  /** Shows a playlist's videos in the panel; a playlist that was open there is stopped and cleared. */
  open(playlist: PlaylistResult) {
    this.opened = playlist;
    this.panelCount = clampCount(this.panelCount);
    this.panel.stop(false);
    this.videoList.clear();
    this.videoList.scrollOffset = 0;

    const url = this.utubeService.getPlaylistVideosStreamUrl(playlist.id, this.panelCount);
    this.panel.start(url, (video) => this.videoList.add(video), (data, received) => {
      const total = (JSON.parse(data) as PlaylistDone).playlistCount;
      return total ? `Done. ${received} of ${total} video(s).` : undefined;
    });
  }

  /** Loads the opened playlist again, e.g. with another count. */
  reload() {
    if (this.opened) {
      this.open(this.opened);
    }
  }
}

/** An emptied number input gives null; the server takes 1-10000 whole results. */
function clampCount(count: number | null): number {
  return count ? Math.min(10000, Math.max(1, Math.round(count))) : 20;
}
