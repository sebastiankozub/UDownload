import { isSignInPath, safeReturnUrl } from './sign-in-return';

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
    expect(safeReturnUrl('/sign-in/?returnUrl=/x')).toBe('/');
  });
});

describe('isSignInPath', () => {
  it('knows the sign-in page with or without a trailing slash, query or fragment', () => {
    for (const url of ['/sign-in', '/sign-in/', '/sign-in?returnUrl=%2Fx', '/sign-in/?returnUrl=%2Fx', '/sign-in#top'])
      expect(isSignInPath(url)).withContext(url).toBeTrue();
  });

  it('knows other pages are not it', () => {
    for (const url of ['/', '/downloads', '/sign-in-help', '/x/sign-in', ''])
      expect(isSignInPath(url)).withContext(url).toBeFalse();
  });
});
