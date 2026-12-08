import { Inject, Injectable, NgZone } from '@angular/core';
import { Router } from '@angular/router';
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
  /** Whether the Paste URL page is on screen; the page sets it. */
  pageShown = false;
  readonly videoList = new VideoList();
  readonly stream: SearchStream<VideoResult>;

  constructor(
    private utubeService: UtubeApiService,
    private router: Router,
    ngZone: NgZone,
    @Inject(EVENT_SOURCE) openStream: (url: string) => EventSource) {
    this.stream = new SearchStream<VideoResult>(
      { running: 'Loading link...', name: 'Link', items: 'video(s)' }, ngZone, openStream, 'Paste a YouTube link.');
  }

  /** Stops the last link and lists or opens the pasted one; the server checks the link (R19). */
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
      { link: (data) => this.take(JSON.parse(data) as PastedLink) });
  }

  stop() {
    this.stream.stop();
  }

  /**
   * Names what the link is; a video is opened on the format page, once, instead of listed.
   * Not when the user has left the page meanwhile: they are not pulled back from where they went.
   */
  private take(link: PastedLink) {
    this.linkLabel = describeLink(link);
    if (link.kind !== 'video') {
      return;
    }

    this.stream.stop(false);
    if (!this.pageShown) {
      this.stream.statusMessage = `Video ${link.id} not opened: press Load to open it.`;
      return;
    }

    this.stream.statusMessage = `Opened video ${link.id}.`;
    this.router.navigate(['/manifest', link.id]);
  }
}

/** What YouTube calls the channel tabs a link may name besides videos. */
const TAB_NAMES = { shorts: 'Shorts', streams: 'Live' } as const;

/** Short words for what a pasted link points to. */
export function describeLink(link: PastedLink): string {
  switch (link.kind) {
    case 'video':
      return `Video ${link.id}`;
    case 'playlist':
      return `Playlist ${link.id}`;
    case 'channel': {
      if (link.phrase) {
        return `Channel ${link.id}, search "${link.phrase}"`;
      }

      const tab = link.tab ? `, ${TAB_NAMES[link.tab]}` : '';
      return `Channel ${link.id}${tab}`;
    }
    default:
      return link.sp ? `Search "${link.query}" with YouTube filters` : `Search "${link.query}"`;
  }
}
