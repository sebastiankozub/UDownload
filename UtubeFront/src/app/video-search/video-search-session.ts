import { Inject, Injectable, InjectionToken, NgZone } from '@angular/core';
import { SearchFailure, UtubeApiService, VideoResult } from '../service/utube.service';
import { VideoList } from '../video-list/video-list';
import { summarizeFilters } from './filter-summary';

/** Opens a search stream; specs replace it with a fake. */
export const EVENT_SOURCE = new InjectionToken<(url: string) => EventSource>('EVENT_SOURCE', {
  providedIn: 'root',
  factory: () => (url: string) => new EventSource(url),
});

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
  /** Videos received by the current search. */
  received = 0;
  statusMessage = 'Ready to search.';
  isSearching = false;

  private eventSource?: EventSource;

  constructor(
    private utubeService: UtubeApiService,
    private ngZone: NgZone,
    @Inject(EVENT_SOURCE) private openStream: (url: string) => EventSource) {}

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

    this.stop(false);
    this.received = 0;
    this.videoList.clear();
    this.videoList.scrollOffset = 0;
    this.isSearching = true;
    this.statusMessage = 'Searching...';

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
    const eventSource = this.openStream(streamUrl);
    this.eventSource = eventSource;

    eventSource.onmessage = (event) => {
      this.ngZone.run(() => {
        this.videoList.add(JSON.parse(event.data) as VideoResult);
        this.received++;
        this.statusMessage = `Received ${this.received} result(s)...`;
      });
    };

    eventSource.addEventListener('done', () => {
      this.ngZone.run(() => {
        this.isSearching = false;
        this.statusMessage = `Done. Received ${this.received} result(s).`;
        this.closeStream();
      });
    });

    eventSource.addEventListener('failed', (event) => {
      this.ngZone.run(() => {
        const failure = JSON.parse((event as MessageEvent).data) as SearchFailure;
        this.isSearching = false;
        this.statusMessage = failure.kind === 'rejected'
          ? `Search rejected: ${failure.message}`
          : this.received > 0
            ? `Failed after ${this.received} result(s): ${failure.message}`
            : `Search failed: ${failure.message}`;
        this.closeStream();
      });
    });

    eventSource.onerror = () => {
      this.ngZone.run(() => {
        if (!this.isSearching) {
          return;
        }

        this.isSearching = false;
        this.statusMessage = this.received > 0
          ? `Stream closed after ${this.received} result(s).`
          : 'Search stream failed.';
        this.closeStream();
      });
    };
  }

  stop(updateStatus = true) {
    if (updateStatus && this.isSearching) {
      this.statusMessage = `Stopped after ${this.received} result(s).`;
    }

    this.isSearching = false;
    this.closeStream();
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

  private closeStream() {
    this.eventSource?.close();
    this.eventSource = undefined;
  }
}
