/** The sign-in page's route, also the page a 401 sends the browser to (R62). */
export const signInPath = '/sign-in';

/**
 * The return address after signing in, only ever a path inside the app (R63): one leading `/`, not `//` or `/\`
 * (both mean another site to a browser), not the sign-in page. Anything else returns to Home.
 */
export function safeReturnUrl(value: string | null | undefined): string {
  if (!value || !value.startsWith('/') || value.startsWith('//') || value.startsWith('/\\'))
    return '/';
  const path = value.split(/[?#]/)[0];
  return path === signInPath ? '/' : value;
}
