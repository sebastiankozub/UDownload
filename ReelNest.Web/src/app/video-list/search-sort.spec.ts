import { insertSorted, SortKey, sortResults } from './search-sort';

describe('sortResults', () => {
  // The API sends null for unknown values.
  const results = [
    { title: 'beta', duration: 100, viewCount: 5, uploadDate: '2025-01-01' },
    { title: 'live', duration: null, viewCount: null, uploadDate: null },
    { title: 'Alpha', duration: 300, viewCount: 50, uploadDate: '2024-06-01' },
    { title: 'gamma', duration: 200, viewCount: 0, uploadDate: '2026-03-01' },
  ];

  const cases: [SortKey, string[], string[]][] = [
    ['views', ['gamma', 'beta', 'Alpha', 'live'], ['Alpha', 'beta', 'gamma', 'live']],
    ['date', ['Alpha', 'beta', 'gamma', 'live'], ['gamma', 'beta', 'Alpha', 'live']],
    ['duration', ['beta', 'gamma', 'Alpha', 'live'], ['Alpha', 'gamma', 'beta', 'live']],
    ['title', ['Alpha', 'beta', 'gamma', 'live'], ['live', 'gamma', 'beta', 'Alpha']],
  ];

  for (const [key, ascending, descending] of cases) {
    it(`sorts by ${key} with unknown values last in both directions`, () => {
      expect(sortResults(results, key, 'asc').map(r => r.title)).toEqual(ascending);
      expect(sortResults(results, key, 'desc').map(r => r.title)).toEqual(descending);
    });
  }

  it('keeps arrival order for relevance and leaves the input alone', () => {
    sortResults(results, 'views', 'desc');

    expect(sortResults(results, 'relevance', 'asc').map(r => r.title)).toEqual(['beta', 'live', 'Alpha', 'gamma']);
  });
});

describe('insertSorted', () => {
  const arriving = [
    { title: 'a', viewCount: 5 },
    { title: 'b', viewCount: null },
    { title: 'c', viewCount: 50 },
    { title: 'd', viewCount: 5 },
    { title: 'e', viewCount: 0 },
    { title: 'f', viewCount: null },
    { title: 'g', viewCount: 500 },
  ];

  it('keeps the sort: same order as sorting everything again, unknown values last', () => {
    let shown: typeof arriving = [];
    for (const result of arriving) {
      shown = insertSorted(shown, result, 'views', 'desc');
    }

    expect(shown.map(r => r.title)).toEqual(sortResults(arriving, 'views', 'desc').map(r => r.title));
  });

  it('appends for relevance', () => {
    const shown = [arriving[0], arriving[1]];

    expect(insertSorted(shown, arriving[6], 'relevance', 'asc').map(r => r.title)).toEqual(['a', 'b', 'g']);
  });
});
