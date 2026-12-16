import { describeJob, formatDuration, formatFileSize, initial, formatViews } from './formatting';
import { DownloadJob } from './service/reelnest-api.service';

describe('describeJob', () => {
  const job = (changes: Partial<DownloadJob>): DownloadJob => ({
    id: 'j1', videoId: 'abc', videoFormatId: '160', audioFormatId: '140', state: 'running',
    file: 1, percent: 16.3, size: '190.70KiB', speed: '1.86MiB/s', eta: '00:00', error: null, ...changes,
  });

  it('describes a running download job', () => {
    expect(describeJob(job({}))).toBe('file 1 of 2 · 16.3% of 190.70KiB at 1.86MiB/s · 00:00 left');
    expect(describeJob(job({ file: 2 }))).toBe('file 2 of 2 · 16.3% of 190.70KiB at 1.86MiB/s · 00:00 left');
    expect(describeJob(job({ videoFormatId: '18', audioFormatId: null, percent: 42, speed: null, eta: null })))
      .toBe('42% of 190.70KiB');
    expect(describeJob(job({ file: 0, percent: null, size: null, speed: null, eta: null }))).toBe('starting');
  });

  it('describes a waiting, finished or failed download job', () => {
    const ended = { file: 0, percent: null, size: null, speed: null, eta: null };
    expect(describeJob(job({ ...ended, state: 'queued' }))).toBe('waiting');
    expect(describeJob(job({ ...ended, state: 'finished' }))).toBe('finished');
    expect(describeJob(job({ ...ended, state: 'failed', error: 'ERROR: video unavailable\nWARNING: more' })))
      .toBe('failed: ERROR: video unavailable');
  });
});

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

describe('initial', () => {
  it('is the first character, upper-cased', () => {
    expect(initial('  kids')).toBe('K');
    expect(initial('2nd room')).toBe('2');
    expect(initial('')).toBe('');
  });

  it('is one character even when upper-casing lengthens it, and a whole emoji', () => {
    expect(initial('ßtest')).toBe('S');
    expect(initial('\u{1F3B5} music')).toBe('\u{1F3B5}');
  });
});
