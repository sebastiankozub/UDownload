import { formatDuration, formatFileSize, formatViews } from './formatting';

describe('formatDuration', () => {
  const cases: [number | null | undefined, string][] = [
    [0, '-'],
    [undefined, '-'],
    [null, '-'],
    [59, '0:59'],
    [3599, '59:59'],
    [3600, '1:00:00'],
  ];

  for (const [seconds, expected] of cases) {
    it(`shows ${seconds} seconds as ${expected}`, () => {
      expect(formatDuration(seconds)).toBe(expected);
    });
  }
});

describe('formatViews', () => {
  it('shows unknown and zero views as -', () => {
    expect(formatViews(undefined)).toBe('-');
    expect(formatViews(null)).toBe('-');
    expect(formatViews(0)).toBe('-');
  });

  it('groups digits in the given locale', () => {
    expect(formatViews(1234567, 'en-US')).toBe('1,234,567');
  });
});

describe('formatFileSize', () => {
  const cases: [number | null | undefined, string][] = [
    [undefined, '-'],
    [0, '-'],
    [512, '512 B'],
    [1536, '1.5 KB'],
    [15 * 1024 * 1024, '15 MB'],
  ];

  for (const [bytes, expected] of cases) {
    it(`shows ${bytes} bytes as ${expected}`, () => {
      expect(formatFileSize(bytes)).toBe(expected);
    });
  }
});
