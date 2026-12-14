import { DownloadedFileItem } from '../service/reelnest-api.service';
import { SortDirection } from '../video-list/search-sort';

const modified = (file: DownloadedFileItem) => Date.parse(file.modifiedAtUtc);
const text = (a: string, b: string) => a.localeCompare(b, undefined, { sensitivity: 'base', numeric: true });

/** The file type: folder kind and MIME type, or only the MIME type outside a kind folder. */
export function fileType(file: DownloadedFileItem): string {
  return file.folderKind ? `${file.folderKind} ${file.contentType}` : file.contentType;
}

/** The file types present in the list, sorted, each once. */
export function typeChoices(files: readonly DownloadedFileItem[]): string[] {
  return [...new Set(files.map(fileType))].sort(text);
}

export type LibrarySortKey = 'name' | 'type' | 'size' | 'modified';

/** Under 100 MB, 100 MB to 1 GB (both included), over 1 GB; empty: any size. 1 MB is 1024 × 1024 bytes. */
export type SizeBand = '' | 'under-100-mb' | '100-mb-to-1-gb' | 'over-1-gb';

const MB = 1024 * 1024;
const GB = 1024 * MB;
const inBand: Record<SizeBand, (bytes: number) => boolean> = {
  '': () => true,
  'under-100-mb': bytes => bytes < 100 * MB,
  '100-mb-to-1-gb': bytes => bytes >= 100 * MB && bytes <= GB,
  'over-1-gb': bytes => bytes > GB,
};

/**
 * Local midnight at the start of a `yyyy-mm-dd` day, `days` later. `new Date('yyyy-mm-dd')` would be UTC,
 * and `new Date(year, …)` would read years 0-99 as 1900-1999.
 */
function startOfDay(day: string, days = 0): number {
  const [year, month, date] = day.split('-').map(Number);
  const start = new Date(0);
  start.setFullYear(year, month - 1, date + days);
  start.setHours(0, 0, 0, 0);
  return start.getTime();
}

type Compare = (a: DownloadedFileItem, b: DownloadedFileItem) => number;

/** Ascending order of each column. */
const ascending: Record<LibrarySortKey, Compare> = {
  name: (a, b) => text(a.name, b.name),
  type: (a, b) => text(fileType(a), fileType(b)),
  size: (a, b) => a.sizeBytes - b.sizeBytes,
  modified: (a, b) => modified(a) - modified(b),
};

/** Text columns start A-Z, numbers and dates start with the largest and newest. */
const firstDirection: Record<LibrarySortKey, SortDirection> = { name: 'asc', type: 'asc', size: 'desc', modified: 'desc' };

const newestFirst: Compare = (a, b) => modified(b) - modified(a);

/** The sort and filters of Downloaded files. */
export class LibraryView {
  /** No key: newest modified first. */
  sortKey: LibrarySortKey | null = null;
  sortDirection: SortDirection = 'desc';
  /** A file type; empty: any type. */
  type = '';
  size: SizeBand = '';
  /** Days as an `<input type="date">` gives them (`yyyy-mm-dd`); empty: no limit. */
  from = '';
  to = '';

  get hasFilters(): boolean {
    return !!(this.type || this.size || this.from || this.to);
  }

  /** Back to newest first. */
  resetSort() {
    this.sortKey = null;
  }

  /** Clears the filters; the sort stays. */
  clearFilters() {
    this.type = '';
    this.size = '';
    this.from = '';
    this.to = '';
  }

  /** From is after To: nothing is listed (R38). */
  get datesReversed(): boolean {
    return !!this.from && !!this.to && startOfDay(this.from) > startOfDay(this.to);
  }

  /** First call sorts, the second reverses, the third goes back to newest first. */
  sortBy(key: LibrarySortKey) {
    if (this.sortKey !== key) {
      this.sortKey = key;
      this.sortDirection = firstDirection[key];
    } else if (this.sortDirection === firstDirection[key]) {
      this.sortDirection = this.sortDirection === 'asc' ? 'desc' : 'asc';
    } else {
      this.sortKey = null;
    }
  }

  /** The files to show, in the order picked; equal values keep the newest first. */
  apply(files: readonly DownloadedFileItem[]): DownloadedFileItem[] {
    const sorted = files.filter(file => this.matches(file)).sort(newestFirst);
    if (!this.sortKey) {
      return sorted;
    }

    const compare = ascending[this.sortKey];
    const sign = this.sortDirection === 'asc' ? 1 : -1;
    return sorted.sort((a, b) => sign * compare(a, b));
  }

  private matches(file: DownloadedFileItem): boolean {
    const time = modified(file);
    return (!this.type || fileType(file) === this.type)
      && inBand[this.size](file.sizeBytes)
      && (!this.from || time >= startOfDay(this.from))
      && (!this.to || time < startOfDay(this.to, 1));
  }
}
