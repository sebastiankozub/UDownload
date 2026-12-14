import { VideoResult } from '../service/reelnest-api.service';
import { firstDirection, insertSorted, SortDirection, SortKey, sortResults } from './search-sort';

/** The videos of one search, in arrival order and in the sort order the user picked. */
export class VideoList {
  /** What the table shows; `results` keeps arrival (relevance) order. */
  sorted: VideoResult[] = [];
  sortKey: SortKey = 'relevance';
  sortDirection: SortDirection = 'asc';
  /** Pixels scrolled down the table, so a page drawn again lands on the same rows. */
  scrollOffset = 0;

  private results: VideoResult[] = [];

  /** Only the new video is placed; the list is not sorted again. */
  add(video: VideoResult) {
    this.results.push(video);
    this.sorted = insertSorted(this.sorted, video, this.sortKey, this.sortDirection);
  }

  /** Empties the list; the sort order stays. */
  clear() {
    this.results = [];
    this.sorted = [];
  }

  /**
   * Sorts by `key` in `direction`, as a profile's search defaults ask (R86); a header click goes on from there.
   * Another order starts the table at the top again; the same order changes nothing.
   */
  sortTo(key: SortKey, direction: SortDirection) {
    if (key === this.sortKey && direction === this.sortDirection) {
      return;
    }

    this.scrollOffset = 0;
    this.sortKey = key;
    this.sortDirection = direction;
    this.sorted = sortResults(this.results, key, direction);
  }

  /** First call sorts, the second reverses, the third goes back to relevance. */
  sortBy(key: Exclude<SortKey, 'relevance'>) {
    const first = firstDirection(key);

    if (this.sortKey !== key) {
      this.sortKey = key;
      this.sortDirection = first;
    } else if (this.sortDirection === first) {
      this.sortDirection = first === 'asc' ? 'desc' : 'asc';
    } else {
      this.sortKey = 'relevance';
    }

    this.sorted = sortResults(this.results, this.sortKey, this.sortDirection);
  }
}
