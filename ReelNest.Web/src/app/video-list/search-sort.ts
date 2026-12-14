export type SortKey = 'relevance' | 'views' | 'date' | 'duration' | 'title';
export type SortDirection = 'asc' | 'desc';

/** The direction a first click on a header sorts in: title A to Z, the others highest first. */
export function firstDirection(key: Exclude<SortKey, 'relevance'>): SortDirection {
  return key === 'title' ? 'asc' : 'desc';
}

/** The mark a sortable header shows: ▲ or ▼ on the column sorted by, nothing on the others. */
export function sortMark(sorted: boolean, direction: SortDirection): string {
  return sorted ? (direction === 'asc' ? '▲' : '▼') : '';
}

export interface SortableResult {
  title: string;
  duration?: number | null;
  viewCount?: number | null;
  uploadDate?: string | null;
}

type Compare = (a: SortableResult, b: SortableResult) => number;

const values: Record<Exclude<SortKey, 'relevance'>, (result: SortableResult) => string | number | null | undefined> = {
  views: result => result.viewCount,
  date: result => result.uploadDate,
  duration: result => result.duration,
  title: result => result.title,
};

/** Unknown values go last in both directions. */
function comparer(key: Exclude<SortKey, 'relevance'>, direction: SortDirection): Compare {
  const value = values[key];
  const sign = direction === 'asc' ? 1 : -1;

  return (a, b) => {
    const left = value(a);
    const right = value(b);

    if (left == null || right == null) {
      return Number(left == null) - Number(right == null);
    }

    return sign * (typeof left === 'number'
      ? left - (right as number)
      : left.localeCompare(right as string));
  };
}

/** Returns a sorted copy. Unknown values go last in both directions; relevance is arrival order. */
export function sortResults<T extends SortableResult>(results: readonly T[], key: SortKey, direction: SortDirection): T[] {
  if (key === 'relevance') {
    return [...results];
  }

  return [...results].sort(comparer(key, direction));
}

/** Returns a copy with `result` put where `sortResults` would put it, without sorting everything again. */
export function insertSorted<T extends SortableResult>(sorted: readonly T[], result: T, key: SortKey, direction: SortDirection): T[] {
  if (key === 'relevance') {
    return [...sorted, result];
  }

  const compare = comparer(key, direction);

  // After every equal result, as the stable sort keeps arrival order.
  let low = 0;
  let high = sorted.length;
  while (low < high) {
    const middle = (low + high) >>> 1;
    if (compare(sorted[middle], result) <= 0) {
      low = middle + 1;
    } else {
      high = middle;
    }
  }

  const copy = [...sorted];
  copy.splice(low, 0, result);
  return copy;
}
