/** One choice of a filter: the value sent to the API and the words shown. */
export interface FilterChoice {
  value: string;
  label: string;
}

/** The YouTube filters and order of video search, shared with the search defaults on `/profiles` (R85); "" is any. */
export const uploadedChoices: readonly FilterChoice[] = [
  { value: '', label: 'any time' },
  { value: 'hour', label: 'last hour' },
  { value: 'today', label: 'today' },
  { value: 'week', label: 'this week' },
  { value: 'month', label: 'this month' },
  { value: 'year', label: 'this year' },
];

export const lengthChoices: readonly FilterChoice[] = [
  { value: '', label: 'any' },
  { value: 'short', label: 'short (under 4 min)' },
  { value: 'medium', label: 'medium (4–20 min)' },
  { value: 'long', label: 'long (over 20 min)' },
];

export const orderChoices: readonly FilterChoice[] = [
  { value: '', label: 'relevance' },
  { value: 'views', label: 'most viewed (rough)' },
];

export const featureChoices: readonly FilterChoice[] = [
  { value: 'live', label: 'Live' },
  { value: 'hd', label: 'HD' },
  { value: 'subtitles', label: 'Subtitles' },
  { value: '4k', label: '4K' },
];
