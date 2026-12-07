import { Component, NgZone, OnDestroy, OnInit, ViewChild } from '@angular/core';
import { CdkPortal } from '@angular/cdk/portal';
import { BottomBar } from '../bottom-bar';
import { UtubeApiService, VideoResult } from '../service/utube.service';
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
    // The server rejects this too, but the stream can only say that it failed.
    const hasDuration = this.length !== '' || this.minMinutes !== null || this.maxMinutes !== null;
    if (hasDuration && features.includes('live')) {
      this.statusMessage = 'Live cannot be combined with a length or duration.';
      return;
    }

    // An emptied number input gives null.
    this.count ||= 20;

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
