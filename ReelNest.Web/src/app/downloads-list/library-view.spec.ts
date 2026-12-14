import { DownloadedFileItem } from '../service/reelnest-api.service';
import { fileType, LibrarySortKey, LibraryView, SizeBand, typeChoices } from './library-view';

const item = (overrides: Partial<DownloadedFileItem>): DownloadedFileItem => ({
  name: 'a.mp4', path: 'a.mp4', sizeBytes: 1, modifiedAtUtc: '2026-12-01T10:00:00Z',
  contentType: 'video/mp4', isPlayable: true, folderKind: '', ...overrides,
});

describe('fileType', () => {
  it('is the folder kind and the MIME type, or only the MIME type outside a kind folder', () => {
    expect(fileType(item({ folderKind: 'audio', contentType: 'video/webm' }))).toBe('audio video/webm');
    expect(fileType(item({ folderKind: '', contentType: 'video/mp4' }))).toBe('video/mp4');
  });
});

const at = (year: number, month: number, day: number, hour = 12, minute = 0) =>
  new Date(year, month - 1, day, hour, minute).toISOString();

describe('LibraryView', () => {
  const names = (files: DownloadedFileItem[]) => files.map(file => file.name);

  it('lists the newest modified first when no sort is picked', () => {
    const files = [
      item({ name: 'old', modifiedAtUtc: at(2026, 12, 1) }),
      item({ name: 'new', modifiedAtUtc: at(2026, 12, 3) }),
      item({ name: 'mid', modifiedAtUtc: at(2026, 12, 2) }),
    ];

    expect(names(new LibraryView().apply(files))).toEqual(['new', 'mid', 'old']);
  });

  describe('sort', () => {
    const files = [
      item({ name: 'b', folderKind: 'merge', contentType: 'video/mp4', sizeBytes: 30, modifiedAtUtc: at(2026, 12, 1) }),
      item({ name: 'C', folderKind: '', contentType: 'video/webm', sizeBytes: 10, modifiedAtUtc: at(2026, 12, 3) }),
      item({ name: 'a', folderKind: 'audio', contentType: 'audio/mp4', sizeBytes: 20, modifiedAtUtc: at(2026, 12, 2) }),
    ];
    const newestFirst = ['C', 'a', 'b'];

    it('cycles a column: first order, reversed, then newest first again', () => {
      const view = new LibraryView();

      view.sortBy('name');
      expect(names(view.apply(files))).toEqual(['a', 'b', 'C']);
      view.sortBy('name');
      expect(names(view.apply(files))).toEqual(['C', 'b', 'a']);
      view.sortBy('name');
      expect(names(view.apply(files))).toEqual(newestFirst);
    });

    const firstClick: [LibrarySortKey, string[]][] = [
      ['size', ['b', 'a', 'C']],
      ['modified', newestFirst],
      // audio audio/mp4, merge video/mp4, video/webm
      ['type', ['a', 'b', 'C']],
    ];
    for (const [key, expected] of firstClick) {
      it(`sorts by ${key} on the first click`, () => {
        const view = new LibraryView();
        view.sortBy(key);
        expect(names(view.apply(files))).toEqual(expected);
      });
    }

    it('keeps the newest first among equal values', () => {
      const same = [
        item({ name: 'old', sizeBytes: 5, modifiedAtUtc: at(2026, 12, 1) }),
        item({ name: 'new', sizeBytes: 5, modifiedAtUtc: at(2026, 12, 3) }),
        item({ name: 'big', sizeBytes: 9, modifiedAtUtc: at(2026, 12, 2) }),
      ];
      const view = new LibraryView();

      view.sortBy('size');
      expect(names(view.apply(same))).toEqual(['big', 'new', 'old']);
      view.sortBy('size');
      expect(names(view.apply(same))).toEqual(['new', 'old', 'big']);
    });
  });

  describe('type filter', () => {
    const files = [
      item({ name: 'm1', folderKind: 'merge', contentType: 'video/mp4' }),
      item({ name: 'old', folderKind: '', contentType: 'video/webm' }),
      item({ name: 'a1', folderKind: 'audio', contentType: 'video/webm' }),
      item({ name: 'm2', folderKind: 'merge', contentType: 'video/mp4' }),
    ];

    it('offers the file types present, sorted, each once', () => {
      expect(typeChoices(files)).toEqual(['audio video/webm', 'merge video/mp4', 'video/webm']);
    });

    it('lists only files of the picked type; no type lists all', () => {
      const view = new LibraryView();
      expect(view.apply(files).length).toBe(4);

      view.type = 'merge video/mp4';
      expect(names(view.apply(files)).sort()).toEqual(['m1', 'm2']);
    });
  });

  describe('size bands', () => {
    const MB = 1024 * 1024;
    const files = [
      item({ name: '99.9 MB', sizeBytes: Math.round(99.9 * MB) }),
      item({ name: '100 MB', sizeBytes: 100 * MB }),
      item({ name: '1 GB', sizeBytes: 1024 * MB }),
      item({ name: '1.1 GB', sizeBytes: Math.round(1.1 * 1024 * MB) }),
    ];
    const bands: [SizeBand, string[]][] = [
      ['', ['99.9 MB', '100 MB', '1 GB', '1.1 GB']],
      ['under-100-mb', ['99.9 MB']],
      ['100-mb-to-1-gb', ['100 MB', '1 GB']],
      ['over-1-gb', ['1.1 GB']],
    ];

    for (const [band, expected] of bands) {
      it(`lists ${expected.join(', ')} for the band '${band}'`, () => {
        const view = new LibraryView();
        view.size = band;
        expect(names(view.apply(files)).sort()).toEqual([...expected].sort());
      });
    }
  });

  describe('dates (local time, whole days, both ends included)', () => {
    const files = [
      item({ name: '30 Nov 23:59', modifiedAtUtc: at(2026, 11, 30, 23, 59) }),
      item({ name: '1 Dec 00:00', modifiedAtUtc: at(2026, 12, 1, 0, 0) }),
      item({ name: '9 Dec 23:59', modifiedAtUtc: at(2026, 12, 9, 23, 59) }),
      item({ name: '10 Dec 00:00', modifiedAtUtc: at(2026, 12, 10, 0, 0) }),
    ];
    const listed = (from: string, to: string) => {
      const view = new LibraryView();
      view.from = from;
      view.to = to;
      return { names: names(view.apply(files)).reverse(), reversed: view.datesReversed };
    };

    it('keeps the days from From to To', () => {
      expect(listed('2026-12-01', '2026-12-09')).toEqual({ names: ['1 Dec 00:00', '9 Dec 23:59'], reversed: false });
    });

    it('takes From or To alone', () => {
      expect(listed('2026-12-01', '').names).toEqual(['1 Dec 00:00', '9 Dec 23:59', '10 Dec 00:00']);
      expect(listed('', '2026-12-09').names).toEqual(['30 Nov 23:59', '1 Dec 00:00', '9 Dec 23:59']);
    });

    it('lists nothing and says so when From is after To', () => {
      expect(listed('2026-12-09', '2026-12-01')).toEqual({ names: [], reversed: true });
    });

    it('compares the days, not their text, when a year has more than four digits', () => {
      // A browser date field accepts years up to six digits; as text '10000-…' sorts before '2026-…'.
      expect(listed('10000-01-01', '2026-12-01')).toEqual({ names: [], reversed: true });
      expect(listed('2026-12-01', '10000-01-01').reversed).toBeFalse();
    });

    it('takes a year under 100 as it is, not as 19xx', () => {
      // A browser date field sends such years while a year is being typed (`0002-…`, `0020-…`).
      const modifiedIn1950 = item({ name: '1950', modifiedAtUtc: at(1950, 6, 1) });
      const view = new LibraryView();
      view.from = '0050-01-01';
      view.to = '0050-12-31';

      expect(names(view.apply([modifiedIn1950]))).toEqual([]);
    });
  });
});
