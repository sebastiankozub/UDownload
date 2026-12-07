import { Inject, Injectable, NgZone } from '@angular/core';
import { EVENT_SOURCE, SearchStream } from '../search-stream';
import { UtubeApiService, VideoResult } from '../service/utube.service';
import { VideoList } from '../video-list/video-list';
import { summarizeFilters } from './filter-summary';

export { EVENT_SOURCE } from '../search-stream';

/**
 * The last search of the video search page: query, video list and status.
 * It outlives the page, so leaving the page neither stops nor clears it (R14);
 * only Stop, a new search or a reload ends it.
 */
@Injectable({ providedIn: 'root' })
export class VideoSearchSession {
  query = `can't touch this`;
  count = 20;
  minMinutes: number | null = null;
  maxMinutes: number | null = null;
  minViews: number | null = null;
  titleFilter = '';
  uploaded = '';
  length = '';
  order = '';
  readonly features = [
    { value: 'live', label: 'Live', selected: false },
    { value: 'hd', label: 'HD', selected: false },
    { value: 'subtitles', label: 'Subtitles', selected: false },
    { value: '4k', label: '4K', selected: false },
  ];

  readonly videoList = new VideoList();
  private readonly stream: SearchStream<VideoResult>;

  constructor(
    private utubeService: UtubeApiService,
    ngZone: NgZone,
    @Inject(EVENT_SOURCE) openStream: (url: string) => EventSource) {
    this.stream = new SearchStream<VideoResult>(
      { running: 'Searching...', name: 'Search', items: 'result(s)' }, ngZone, openStream, 'Ready to search.');
  }

  /** Videos received by the current search. */
  get received(): number { return this.stream.received; }
  get statusMessage(): string { return this.stream.statusMessage; }
  set statusMessage(message: string) { this.stream.statusMessage = message; }
  get isSearching(): boolean { return this.stream.isRunning; }

  start() {
    const trimmedQuery = this.query.trim();
    if (!trimmedQuery) {
      this.statusMessage = 'Enter a search phrase first.';
      return;
    }

    const features = this.selectedFeatures();
    // The server rejects this too; checking here spares a request.
    const hasDuration = this.length !== '' || this.minMinutes !== null || this.maxMinutes !== null;
    if (hasDuration && features.includes('live')) {
      this.statusMessage = 'Live cannot be combined with a length or duration.';
      return;
    }

    // Show what is sent: an emptied number input gives null, the server takes 1-10000 whole results.
    this.count = this.count ? Math.min(10000, Math.max(1, Math.round(this.count))) : 20;
    if (this.minViews !== null) {
      this.minViews = Math.max(0, Math.round(this.minViews));
    }

    this.stream.stop(false);
    this.videoList.clear();
    this.videoList.scrollOffset = 0;

    const streamUrl = this.utubeService.getSearchStreamUrl(trimmedQuery, this.count, {
      minDuration: this.toSeconds(this.minMinutes),
      maxDuration: this.toSeconds(this.maxMinutes),
      minViews: this.minViews ?? undefined,
      title: this.titleFilter.trim(),
      uploaded: this.uploaded,
      length: this.length,
      features: features.join(','),
      order: this.order,
    });
    this.stream.start(streamUrl, (video) => this.videoList.add(video));
  }

  stop(updateStatus = true) {
    this.stream.stop(updateStatus);
  }

  /** What the folded filters panel shows. */
  filterSummary(): string {
    const words = summarizeFilters({
      uploaded: this.uploaded,
      length: this.length,
      features: this.selectedFeatures(),
      order: this.order,
      minMinutes: this.minMinutes,
      maxMinutes: this.maxMinutes,
      minViews: this.minViews,
      title: this.titleFilter,
    });

    return words.length > 0 ? words.join(' · ') : 'No filters';
  }

  private selectedFeatures(): string[] {
    return this.features.filter((feature) => feature.selected).map((feature) => feature.value);
  }

  private toSeconds(minutes: number | null): number | undefined {
    return minutes === null ? undefined : Math.round(minutes * 60);
  }
}
