import { FilterValues, summarizeFilters } from './filter-summary';

describe('summarizeFilters', () => {
  const none: FilterValues = {
    uploaded: '',
    length: '',
    features: [],
    order: '',
    minMinutes: null,
    maxMinutes: null,
    minViews: null,
    title: '',
  };

  it('is empty when no filter is set', () => {
    expect(summarizeFilters(none)).toEqual([]);
  });

  it('puts the YouTube filters in words', () => {
    const filters: FilterValues = { ...none, uploaded: 'week', length: 'long', features: ['hd', '4k'], order: 'views' };

    expect(summarizeFilters(filters)).toEqual(['this week', 'over 20 min', 'HD', '4K', 'most viewed']);
  });

  it('puts the local filters in words', () => {
    const filters: FilterValues = { ...none, minMinutes: 10, maxMinutes: 60, minViews: 1000, title: '/remix/' };

    expect(summarizeFilters(filters)).toEqual(['10–60 min', '≥ 1,000 views', 'title /remix/']);
    expect(summarizeFilters({ ...none, minMinutes: 10 })).toEqual(['≥ 10 min']);
    expect(summarizeFilters({ ...none, maxMinutes: 60 })).toEqual(['≤ 60 min']);
  });
});
