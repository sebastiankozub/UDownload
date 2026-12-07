/** The search filters as the page holds them; empty or null means not set. */
export interface FilterValues {
  uploaded: string;
  length: string;
  features: string[];
  order: string;
  minMinutes: number | null;
  maxMinutes: number | null;
  minViews: number | null;
  title: string;
}

const uploadedWords: Record<string, string> = {
  hour: 'last hour',
  today: 'today',
  week: 'this week',
  month: 'this month',
  year: 'this year',
};

const lengthWords: Record<string, string> = {
  short: 'under 4 min',
  medium: '4–20 min',
  long: 'over 20 min',
};

const featureWords: Record<string, string> = {
  live: 'Live',
  hd: 'HD',
  subtitles: 'Subtitles',
  '4k': '4K',
};

const orderWords: Record<string, string> = {
  views: 'most viewed',
};

/** Short words for each filter that is set, for the folded filters panel. */
export function summarizeFilters(filters: FilterValues): string[] {
  return [
    uploadedWords[filters.uploaded],
    lengthWords[filters.length],
    ...filters.features.map(feature => featureWords[feature]),
    orderWords[filters.order],
    durationWords(filters.minMinutes, filters.maxMinutes),
    filters.minViews !== null ? `≥ ${filters.minViews.toLocaleString('en-US')} views` : '',
    filters.title.trim() ? `title ${filters.title.trim()}` : '',
  ].filter((words): words is string => !!words);
}

function durationWords(min: number | null, max: number | null): string {
  if (min !== null && max !== null) {
    return `${min}–${max} min`;
  }
  if (min !== null) {
    return `≥ ${min} min`;
  }
  return max !== null ? `≤ ${max} min` : '';
}
