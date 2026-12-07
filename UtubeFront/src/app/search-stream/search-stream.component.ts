import { Component, NgZone, OnDestroy, OnInit, ViewChild } from '@angular/core';
import { CdkPortal } from '@angular/cdk/portal';
import { BottomBar } from '../bottom-bar';
import { UtubeApiService } from '../service/utube.service';
import { summarizeFilters } from './filter-summary';
import { insertSorted, SortDirection, SortKey, sortResults } from './search-sort';

interface SearchResultItem {
  id: string;
  title: string;
  duration?: number;
  uploader?: string;
  channel?: string;
  viewCount?: number;
  webpageUrl?: string;
  thumbnail?: string;
  uploadDate?: string;
  dateIsApproximate?: boolean;
  liveStatus?: 'live' | 'upcoming' | 'was_live';
  channelUrl?: string;
  channelVerified?: boolean;
  description?: string;
}

@Component({
  selector: 'app-search-stream',
  templateUrl: './search-stream.component.html',
  styleUrl: './search-stream.component.css',
  standalone: false
})
export class SearchStreamComponent implements OnInit, OnDestroy {
  /** Status line and Stop, shown in the bottom bar. */
  @ViewChild(CdkPortal, { static: true }) private bottomBarContent!: CdkPortal;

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
  /** In arrival (relevance) order; `sortedResults` is what the table shows. */
  results: SearchResultItem[] = [];
  sortedResults: SearchResultItem[] = [];
  sortKey: SortKey = 'relevance';
  sortDirection: SortDirection = 'asc';
  statusMessage = 'Ready to search.';
  /** Pixels; the row height in the CSS must match. */
  readonly rowHeight = 76;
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
    this.results = [];
    this.sortedResults = [];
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
        const item = JSON.parse(event.data) as SearchResultItem;
        // Only the new result is placed; the list is not sorted again.
        this.results.push(item);
        this.sortedResults = insertSorted(this.sortedResults, item, this.sortKey, this.sortDirection);
        this.statusMessage = `Received ${this.results.length} result(s)...`;
      });
    };

    eventSource.addEventListener('done', () => {
      this.ngZone.run(() => {
        this.isSearching = false;
        this.statusMessage = `Done. Received ${this.results.length} result(s).`;
        this.closeStream();
      });
    });

    eventSource.onerror = () => {
      this.ngZone.run(() => {
        if (!this.isSearching) {
          return;
        }

        this.isSearching = false;
        this.statusMessage = this.results.length > 0
          ? `Stream closed after ${this.results.length} result(s).`
          : 'Search stream failed.';
        this.closeStream();
      });
    };
  }

  stopSearch(updateStatus = true) {
    if (updateStatus && this.isSearching) {
      this.statusMessage = `Stopped after ${this.results.length} result(s).`;
    }

    this.isSearching = false;
    this.closeStream();
  }

  /** First click sorts, the second reverses, the third goes back to relevance. */
  sortBy(key: Exclude<SortKey, 'relevance'>) {
    const firstDirection: SortDirection = key === 'title' ? 'asc' : 'desc';

    if (this.sortKey !== key) {
      this.sortKey = key;
      this.sortDirection = firstDirection;
    } else if (this.sortDirection === firstDirection) {
      this.sortDirection = firstDirection === 'asc' ? 'desc' : 'asc';
    } else {
      this.sortKey = 'relevance';
    }

    this.applySort();
  }

  sortMark(key: SortKey): string {
    if (this.sortKey !== key) {
      return '';
    }

    return this.sortDirection === 'asc' ? '\u25B2' : '\u25BC';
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

  trackById(_: number, result: SearchResultItem): string {
    return result.id;
  }

  ngOnDestroy(): void {
    this.bottomBar.clear(this.bottomBarContent);
    this.closeStream();
  }

  formatDuration(seconds?: number): string {
    if (!seconds || seconds <= 0) {
      return '-';
    }

    const hours = Math.floor(seconds / 3600);
    const minutes = Math.floor((seconds % 3600) / 60);
    const remainingSeconds = seconds % 60;

    if (hours > 0) {
      return `${hours}:${minutes.toString().padStart(2, '0')}:${remainingSeconds.toString().padStart(2, '0')}`;
    }

    return `${minutes}:${remainingSeconds.toString().padStart(2, '0')}`;
  }

  formatViews(viewCount?: number): string {
    if (!viewCount || viewCount <= 0) {
      return '-';
    }

    return viewCount.toLocaleString();
  }

  formatDate(result: SearchResultItem): string {
    if (!result.uploadDate) {
      return '-';
    }

    return result.dateIsApproximate ? `~${result.uploadDate}` : result.uploadDate;
  }

  liveBadge(status?: SearchResultItem['liveStatus']): string {
    switch (status) {
      case 'live': return 'LIVE';
      case 'upcoming': return 'UPCOMING';
      case 'was_live': return 'WAS LIVE';
      default: return '';
    }
  }

  private selectedFeatures(): string[] {
    return this.features.filter((feature) => feature.selected).map((feature) => feature.value);
  }

  private applySort() {
    this.sortedResults = sortResults(this.results, this.sortKey, this.sortDirection);
  }

  private toSeconds(minutes: number | null): number | undefined {
    return minutes === null ? undefined : Math.round(minutes * 60);
  }

  private closeStream() {
    this.eventSource?.close();
    this.eventSource = undefined;
  }
}
