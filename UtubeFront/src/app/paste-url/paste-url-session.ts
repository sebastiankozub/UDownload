import { Inject, Injectable, NgZone } from '@angular/core';
import { clampCount, EVENT_SOURCE, SearchStream } from '../search-stream';
import { PastedLink, PlaylistDone, UtubeApiService, VideoResult } from '../service/utube.service';
import { VideoList } from '../video-list/video-list';

/**
 * The last pasted link of the Paste URL page: the link, what it points to, its videos and status.
 * It outlives the page, so leaving the page neither stops nor clears it (R14).
 */
@Injectable({ providedIn: 'root' })
export class PasteUrlSession {
  url = '';
  count = 20;
  /** What the server took the link for, e.g. "Playlist PL..."; empty until it says so. */
  linkLabel = '';
  readonly videoList = new VideoList();
  readonly stream: SearchStream<VideoResult>;

  constructor(
    private utubeService: UtubeApiService,
    ngZone: NgZone,
    @Inject(EVENT_SOURCE) openStream: (url: string) => EventSource) {
    this.stream = new SearchStream<VideoResult>(
      { running: 'Loading link...', name: 'Link', items: 'video(s)' }, ngZone, openStream, 'Paste a YouTube link.');
  }

  /** Stops the last link and lists the videos of the pasted one; the server checks the link (R19). */
  start() {
    const link = this.url.trim();
    if (!link) {
      this.stream.statusMessage = 'Paste a YouTube link first.';
      return;
    }

    this.count = clampCount(this.count);
    this.stream.stop(false);
    this.linkLabel = '';
    this.videoList.clear();
    this.videoList.scrollOffset = 0;

    const url = this.utubeService.getPastedUrlStreamUrl(link, this.count);
    this.stream.start(
      url,
      (video) => this.videoList.add(video),
      (data, received) => {
        const total = (JSON.parse(data) as PlaylistDone).playlistCount;
        return total ? `Done. ${received} of ${total} video(s).` : undefined;
      },
      { link: (data) => this.linkLabel = describeLink(JSON.parse(data) as PastedLink) });
  }

  stop() {
    this.stream.stop();
  }
}

/** Short words for what a pasted link points to. */
export function describeLink(link: PastedLink): string {
  switch (link.kind) {
    case 'playlist':
      return `Playlist ${link.id}`;
    case 'channel':
      return link.phrase ? `Channel ${link.id}, search "${link.phrase}"` : `Channel ${link.id}`;
    default:
      return link.sp ? `Search "${link.query}" with YouTube filters` : `Search "${link.query}"`;
  }
}
