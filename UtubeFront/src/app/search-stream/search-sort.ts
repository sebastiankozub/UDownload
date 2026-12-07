export type SortKey = 'relevance' | 'views' | 'date' | 'duration' | 'title';
export type SortDirection = 'asc' | 'desc';

export interface SortableResult {
  title: string;
  duration?: number | null;
  viewCount?: number | null;
  uploadDate?: string | null;
}

const values: Record<Exclude<SortKey, 'relevance'>, (result: SortableResult) => string | number | null | undefined> = {
  views: result => result.viewCount,
  date: result => result.uploadDate,
  duration: result => result.duration,
  title: result => result.title,
};

/** Returns a sorted copy. Unknown values go last in both directions; relevance is arrival order. */
export function sortResults<T extends SortableResult>(results: readonly T[], key: SortKey, direction: SortDirection): T[] {
  if (key === 'relevance') {
    return [...results];
  }

  const value = values[key];
  const sign = direction === 'asc' ? 1 : -1;

  return [...results].sort((a, b) => {
    const left = value(a);
    const right = value(b);

    if (left == null || right == null) {
      return Number(left == null) - Number(right == null);
    }

    return sign * (typeof left === 'number'
      ? left - (right as number)
      : left.localeCompare(right as string));
  });
}
