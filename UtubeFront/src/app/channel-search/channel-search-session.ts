import { Inject, Injectable, NgZone } from '@angular/core';
import { clampCount, EVENT_SOURCE, SearchStream } from '../search-stream';
import { ChannelResult, UtubeApiService, VideoResult } from '../service/utube.service';
import { VideoList } from '../video-list/video-list';

/**
 * The last channel search and the channel panel: query, channels, the opened channel and its videos.
 * It outlives the page, so leaving the page neither stops nor clears either of them (R14).
 */
@Injectable({ providedIn: 'root' })
export class ChannelSearchSession {
  query = 'lofi';
  count = 20;
  titleFilter = '';

  /** Channels in arrival order. */
  channels: ChannelResult[] = [];
  /** Pixels scrolled down the channel list, so a page drawn again lands on the same rows. */
  channelsScrollOffset = 0;
  readonly search: SearchStream<ChannelResult>;

  /** The channel shown in the panel, if any. */
  opened?: ChannelResult;
  panelCount = 20;
  /** Channel search phrase; empty lists the videos tab. */
  panelPhrase = '';
  readonly videoList = new VideoList();
  readonly panel: SearchStream<VideoResult>;

  constructor(
    private utubeService: UtubeApiService,
    ngZone: NgZone,
    @Inject(EVENT_SOURCE) openStream: (url: string) => EventSource) {
    this.search = new SearchStream<ChannelResult>(
      { running: 'Searching...', name: 'Search', items: 'channel(s)' }, ngZone, openStream, 'Ready to search.');
    this.panel = new SearchStream<VideoResult>(
      { running: 'Loading channel...', name: 'Channel', items: 'video(s)' }, ngZone, openStream, '');
  }

  start() {
    const trimmedQuery = this.query.trim();
    if (!trimmedQuery) {
      this.search.statusMessage = 'Enter a search phrase first.';
      return;
    }

    this.count = clampCount(this.count);
    this.channels = [];
    this.channelsScrollOffset = 0;
    const url = this.utubeService.getChannelSearchStreamUrl(trimmedQuery, this.count, this.titleFilter.trim());
    this.search.start(url, (channel) => this.channels = [...this.channels, channel]);
  }

  /** Shows a channel's videos tab in the panel; a channel that was open there is stopped and cleared. */
  open(channel: ChannelResult) {
    this.opened = channel;
    this.panelPhrase = '';
    this.load(channel);
  }

  /** Loads the opened channel again, with the current count and channel search phrase. */
  reload() {
    if (this.opened) {
      this.load(this.opened);
    }
  }

  private load(channel: ChannelResult) {
    this.panelCount = clampCount(this.panelCount);
    this.panel.stop(false);
    this.videoList.clear();
    this.videoList.scrollOffset = 0;

    // YouTube gives no total for a channel, so `done` keeps the plain "Done. Received N" status.
    const url = this.utubeService.getChannelVideosStreamUrl(channel.id, this.panelCount, this.panelPhrase);
    this.panel.start(url, (video) => this.videoList.add(video));
  }
}
