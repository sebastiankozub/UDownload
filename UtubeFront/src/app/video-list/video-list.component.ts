import { Component, Input, OnDestroy, ViewChild } from '@angular/core';
import { CdkVirtualScrollViewport } from '@angular/cdk/scrolling';
import { Subscription } from 'rxjs';
import { VideoResult } from '../service/utube.service';
import { formatDuration, formatViews } from '../formatting';
import { SortKey } from './search-sort';
import { VideoList } from './video-list';

/** Draws a `VideoList` as a sortable table; the list holds the videos and the sort order. */
@Component({
  selector: 'app-video-list',
  templateUrl: './video-list.component.html',
  styleUrl: './video-list.component.css',
  standalone: false
})
export class VideoListComponent implements OnDestroy {
  /** Pixels; the row height in the CSS must match. */
  readonly rowHeight = 76;

  /** The videos to draw; the page that owns the search owns the list. */
  @Input({ required: true }) list!: VideoList;

  private scrolling?: Subscription;

  /** The viewport exists only while the list has videos; each new one lands on the list's saved offset. */
  @ViewChild(CdkVirtualScrollViewport) private set viewport(viewport: CdkVirtualScrollViewport | undefined) {
    this.scrolling?.unsubscribe();
    if (!viewport) {
      return;
    }

    const offset = this.list.scrollOffset;
    // Once the page is laid out: a viewport made together with its page measures itself
    // as 0 px high and then draws only its buffer rows; scrolling earlier is clamped to the top.
    requestAnimationFrame(() => {
      viewport.checkViewportSize();
      viewport.scrollToOffset(offset);
    });
    this.scrolling = viewport.elementScrolled().subscribe(() => {
      this.list.scrollOffset = viewport.measureScrollOffset('top');
    });
  }

  ngOnDestroy(): void {
    this.scrolling?.unsubscribe();
  }

  sortBy(key: Exclude<SortKey, 'relevance'>) {
    this.list.sortBy(key);
  }

  sortMark(key: SortKey): string {
    if (this.list.sortKey !== key) {
      return '';
    }

    return this.list.sortDirection === 'asc' ? '▲' : '▼';
  }

  trackById(_: number, video: VideoResult): string {
    return video.id;
  }

  readonly formatDuration = formatDuration;
  readonly formatViews = formatViews;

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
