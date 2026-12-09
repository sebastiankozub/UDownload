import { safeReturnUrl } from './sign-in-return';

describe('safeReturnUrl (R63)', () => {
  it('keeps a path inside the app, with its query', () => {
    expect(safeReturnUrl('/downloads?sort=name')).toBe('/downloads?sort=name');
    expect(safeReturnUrl('/')).toBe('/');
  });

  it('returns to Home when there is none', () => {
    expect(safeReturnUrl(null)).toBe('/');
    expect(safeReturnUrl(undefined)).toBe('/');
    expect(safeReturnUrl('')).toBe('/');
  });

  it('returns to Home for an address outside the app', () => {
    expect(safeReturnUrl('//evil.example')).toBe('/');
    expect(safeReturnUrl('/\\evil.example')).toBe('/');
    expect(safeReturnUrl('https://evil.example')).toBe('/');
    expect(safeReturnUrl('downloads')).toBe('/');
  });

  it('returns to Home for the sign-in page itself', () => {
    expect(safeReturnUrl('/sign-in?returnUrl=/x')).toBe('/');
    expect(safeReturnUrl('/sign-in')).toBe('/');
  });
});
