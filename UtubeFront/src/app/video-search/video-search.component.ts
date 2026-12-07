import { Component, NgZone, OnDestroy, OnInit, ViewChild } from '@angular/core';
import { CdkPortal } from '@angular/cdk/portal';
import { BottomBar } from '../bottom-bar';
import { SearchFailure, UtubeApiService, VideoResult } from '../service/utube.service';
import { VideoListComponent } from '../video-list/video-list.component';
import { summarizeFilters } from './filter-summary';

@Component({
  selector: 'app-video-search',
  templateUrl: './video-search.component.html',
  styleUrl: './video-search.component.css',
  standalone: false
})
export class VideoSearchComponent implements OnInit, OnDestroy {
  /** Status line and Stop, shown in the bottom bar. */
  @ViewChild(CdkPortal, { static: true }) private bottomBarContent!: CdkPortal;
  @ViewChild(VideoListComponent, { static: true }) private videoList!: VideoListComponent;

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
  /** Videos received by the current search. */
  received = 0;
  statusMessage = 'Ready to search.';
  isSearching = false;

  private eventSource?: EventSource;

  constructor(
    private utubeService: UtubeApiService,
    private ngZone: NgZone,
    private bottomBar: BottomBar) {}

  ngOnInit(): void {
    this.bottomBar.show(this.bottomBarContent);
  }

  startSearch() {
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

    this.stopSearch(false);
    this.received = 0;
    this.videoList.clear();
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
    const eventSource = new EventSource(streamUrl);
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

  stopSearch(updateStatus = true) {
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

  ngOnDestroy(): void {
    this.bottomBar.clear(this.bottomBarContent);
    this.closeStream();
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
