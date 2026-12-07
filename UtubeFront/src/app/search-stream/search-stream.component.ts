import { Component, NgZone, OnDestroy } from '@angular/core';
import { UtubeApiService } from '../service/utube.service';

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
  standalone: false
})
export class SearchStreamComponent implements OnDestroy {
  query = `can't touch this`;
  count = 20;
  results: SearchResultItem[] = [];
  statusMessage = 'Ready to search.';
  isSearching = false;

  private eventSource?: EventSource;

  constructor(
    private utubeService: UtubeApiService,
    private ngZone: NgZone) {}

  startSearch() {
    const trimmedQuery = this.query.trim();
    if (!trimmedQuery) {
      this.statusMessage = 'Enter a search phrase first.';
      return;
    }

    // An emptied number input gives null.
    this.count ||= 20;

    this.stopSearch(false);
    this.results = [];
    this.isSearching = true;
    this.statusMessage = 'Searching...';

    const streamUrl = this.utubeService.getSearchStreamUrl(trimmedQuery, this.count);
    const eventSource = new EventSource(streamUrl);
    this.eventSource = eventSource;

    eventSource.onmessage = (event) => {
      this.ngZone.run(() => {
        const item = JSON.parse(event.data) as SearchResultItem;
        this.results = [...this.results, item];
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

  ngOnDestroy(): void {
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

  private closeStream() {
    this.eventSource?.close();
    this.eventSource = undefined;
  }
}
