import { Component } from '@angular/core';
import { VideoResult } from '../service/utube.service';
import { insertSorted, SortDirection, SortKey, sortResults } from './search-sort';

/** The sortable table of videos. It owns the sort order; videos are added one by one as they arrive. */
@Component({
  selector: 'app-video-list',
  templateUrl: './video-list.component.html',
  styleUrl: './video-list.component.css',
  standalone: false
})
export class VideoListComponent {
  /** Pixels; the row height in the CSS must match. */
  readonly rowHeight = 76;
  /** What the table shows; `results` keeps arrival (relevance) order. */
  sortedResults: VideoResult[] = [];
  sortKey: SortKey = 'relevance';
  sortDirection: SortDirection = 'asc';

  private results: VideoResult[] = [];

  /** Only the new video is placed; the list is not sorted again. */
  add(video: VideoResult) {
    this.results.push(video);
    this.sortedResults = insertSorted(this.sortedResults, video, this.sortKey, this.sortDirection);
  }

  /** Empties the list; the sort order stays. */
  clear() {
    this.results = [];
    this.sortedResults = [];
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

    this.sortedResults = sortResults(this.results, this.sortKey, this.sortDirection);
  }

  sortMark(key: SortKey): string {
    if (this.sortKey !== key) {
      return '';
    }

    return this.sortDirection === 'asc' ? '▲' : '▼';
  }

  trackById(_: number, video: VideoResult): string {
    return video.id;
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

  formatDate(video: VideoResult): string {
    if (!video.uploadDate) {
      return '-';
    }

    return video.dateIsApproximate ? `~${video.uploadDate}` : video.uploadDate;
  }

  liveBadge(status?: VideoResult['liveStatus']): string {
    switch (status) {
      case 'live': return 'LIVE';
      case 'upcoming': return 'UPCOMING';
      case 'was_live': return 'WAS LIVE';
      default: return '';
    }
  }
}
