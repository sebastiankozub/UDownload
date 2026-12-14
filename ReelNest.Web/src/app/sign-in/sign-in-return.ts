/** The sign-in page's route, also the page a 401 sends the browser to (R62). */
export const signInPath = '/sign-in';

/** Whether an app URL is the sign-in page, also as the router spells it with a trailing slash, a query or a fragment. */
export function isSignInPath(url: string): boolean {
  return url.split(/[?#]/)[0].replace(/\/+$/, '') === signInPath;
}

/**
 * The return address after signing in, only ever a path inside the app (R63): one leading `/`, not `//` or `/\`
 * (both mean another site to a browser), not the sign-in page. Anything else returns to Home.
 */
export function safeReturnUrl(value: string | null | undefined): string {
  if (!value || !value.startsWith('/') || value.startsWith('//') || value.startsWith('/\\'))
    return '/';
  return isSignInPath(value) ? '/' : value;
}
