# AUTH-11: sign-in-page

Status: done (2026-12-10)
Roadmap: AUTH-11 `sign-in-page` (M3), branch `feat/sign-in-page`

## Goal

In `local` mode the user signs in on a sign-in page, lands back on the page they wanted, sees their name and Sign out in the top bar, and is sent to the sign-in page whenever the API answers 401; in `none` mode none of it shows.

## Out of scope

- Sign-up, "forgot password", "remember me" (AUTH-10; no e-mail is ever sent). The session already lasts 14 days, renewed while used.
- `oidc` sign-in (AUTH-3): the page and redirect are for `local` only; a 401 in `oidc` mode would also land here, which AUTH-3 changes.
- The Users page (USER-8).
- Telling a disabled or locked account apart from a wrong password: the API gives one 401 for all (R53), and so does the page.
- Catching a 401 inside a search stream or the player: `EventSource` and `<video>` cannot see the status. A session that ends mid-search shows the stream's usual error; the next API call goes to the sign-in page.
- Timing leak of unknown e-mails (known gaps) and HTTP to HTTPS redirect (IDEAS).

## Domain

- **Auth mode**, **Session cookie**, **Current user**, **Disabled user**: as in `domain.md`; R41 (401, never a redirect, from the API), R53 (one 401 for every failed sign-in, lockout), R55 (sign out).
- New term **Sign-in page**: `/sign-in`, the frontend page with e-mail and password; offered only in `local` mode; carries the **return address** (`returnUrl`), the app page to open after signing in.
- New rule **R62**: an API call answered 401 (except the sign-in call itself, and while on the sign-in page) sends the browser to the sign-in page with the page it was on as the return address.
- New rule **R63**: the return address is only ever a path inside the app (starts with one `/`, not `//`, not the sign-in page); anything else returns to Home.
- New rule **R64**: signing in or out loads the app afresh (full page load), so nothing of the previous user (search results, profiles, name) stays on screen.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | return address `/downloads?sort=name`, missing, empty, `//evil.example`, `https://evil.example`, `/sign-in?returnUrl=/x` | it is checked (R63) | kept as is; the others give `/` | `sign-in-return.spec.ts` | [x] |
| 2 | the user is on `/downloads` | an API call answers 401 | the router goes to `/sign-in?returnUrl=%2Fdownloads`; the caller still gets the error (R62) | `unauthorized.interceptor.spec.ts` | [x] |
| 3 | a 401 from `Account/signin`, a 401 while on `/sign-in`, a 401 from a non-API URL (`config.json`), a 403 or 500 from the API | it arrives | no navigation | `unauthorized.interceptor.spec.ts` | [x] |
| 4 | the sign-in page, e-mail or password empty | the user looks at the form | Sign in is disabled, nothing is sent | `sign-in.component.spec.ts` | [x] |
| 5 | `/sign-in?returnUrl=%2Fdownloads`, right e-mail and password | Sign in | `POST Account/signin { email, password }`; on 204, once `Account/me` confirms the browser kept the session, a full page load of `/downloads` under the base path (R64); if it did not, "Signed in, but this browser kept no session..." and no load | `sign-in.component.spec.ts` | [x] |
| 6 | wrong password (also: locked, disabled; the API cannot tell them apart) | Sign in | 401: "Wrong e-mail or password" shown, e-mail kept, password cleared, still on the page; the button is disabled while the call runs | `sign-in.component.spec.ts` | [x] |
| 7 | the API is down or answers 500 | Sign in | "Cannot sign in now. Try again later.", the form stays filled | `sign-in.component.spec.ts` | [x] |
| 8 | `/sign-in?returnUrl=%2Fdownloads` opened while `Account/me` answers (`none` mode, or already signed in) | the page opens | it goes straight to `/downloads` without showing the form | `sign-in.component.spec.ts` | [x] |
| 9 | `local` mode, signed in as Ann | the top bar shows | "Ann" and a Sign out button; in `none` mode the name ("Owner") and no Sign out; on `/sign-in` no page menu, profile dropdown, disk space or Sign out (theme switch stays) | `app.component.spec.ts` | [x] |
| 10 | `local` mode, signed in | Sign out | `POST Account/signout {}`, then a full page load of `/sign-in` (R64); if the call fails, the same (the next call would 401 anyway) | `app.component.spec.ts` | [x] |

By hand only: sign-in through the `ng serve` proxy and through production nginx (http and https), search streams and the player after sign-in, a session ended by an admin (see Manual check).

## Approach

1. `UtubeFront/src/app/sign-in/sign-in-return.ts` (+ spec): `safeReturnUrl(value)` (R63).
2. `UtubeFront/src/app/service/utube.service.ts`: `signIn(email, password)`, `signOut()`.
3. `UtubeFront/src/app/unauthorized.interceptor.ts` (+ spec), next to `credentials.interceptor.ts`, registered after it in `app.module.ts` (`withInterceptors`).
4. A `PAGE_LOAD` injection token (`(url) => location.assign(url)`) so specs see the full loads; the URL through `Location.prepareExternalUrl` for the base path (R28).
5. `UtubeFront/src/app/sign-in/sign-in.component.{ts,html,css,spec.ts}`: Material form field, NgModule-declared; route `sign-in` in `app-routing.module.ts` (+ its spec).
6. `app.component.{ts,html,css,spec.ts}`: Sign out button when `mode === 'local'`; hide page menu, profile dropdown, disk space and current user on `/sign-in`; skip the profile and disk-space reads there.
7. Docs: `docs/reference.md` (frontend routes, top bar), `domain.md` (term, R62-R64), `docs/known gaps & bugs.md` (remove "No sign-in page yet"), README sign-in note.

## Manual check

Backend in `local` mode (`AUTH_MODE=local`, `ADMIN_EMAIL`, `ADMIN_PASSWORD`), a private window (lesson: http/https cookies).

- [x] Dev (`ng serve`, `http://localhost:64100`): open `/downloads` → sign-in page; wrong password → message; right one → back on `/downloads`, name and Sign out in the top bar, profiles and disk space shown.
- [x] A video search streams results; the player plays a downloaded file; Formats loads a manifest.
- [x] Sign out → sign-in page; Back button and `/video-search` both land on the sign-in page; no previous results visible.
- [x] As the owner, disable a second user (Swagger `PUT /api/Users/{id}/enabled`) while they are signed in elsewhere: their next click lands on the sign-in page.
- [x] Production (`docker compose up -d --build`) on `http://localhost:64200` and `https://localhost:64243`: the same sign-in, search stream and player.
- [x] `none` mode: no sign-in page ever, no Sign out, `/sign-in` goes to Home.
- [x] Phone width: the sign-in form fits.

## Notes

- 2026-12-10: no container check needed for `yt-dlp`. The cookie question in decision 003's first risk is settled by the same-origin setup since `profile-switch`: `config.json` says `/api`, `ng serve` forwards it to `http://127.0.0.1:5101`, production nginx forwards `/api/` to the API, so the session cookie (`SameSite=Lax` over http) goes with `EventSource` and `<video>` requests without `withCredentials`. Confirmed only by the manual check.
- `Account/me` answers 401 in `local` mode without a session, so the frontend cannot learn the mode before signing in; a 401 is the signal (in `none` mode no call is ever 401).
- The page offers Sign out only when `me.mode === 'local'`.
- Found while implementing example 2: the app's first API calls (`Account/me`, profiles) go out before the first navigation, while `router.url` is still `/`, so a 401 then would have returned to Home. The interceptor uses the browser's address (`Location.path()`) until the router has navigated; two more tests in `unauthorized.interceptor.spec.ts`.
- The profiles are read once on the first page that is not `/sign-in` (was: in `AppComponent`'s constructor), and disk space is not asked on `/sign-in`, so the sign-in page sends only `Account/me`.
- The backend is unchanged: no `UtubeRest` file in this slice.
- Manual checks confirmed by the user on 2026-12-10.
- Review (`/code-review`, 6 findings, all fixed): `.current-user` gets a max width with an ellipsis so Sign out stays on a phone's top bar (not seen with a long name in the pane: needs a signed-in backend); after a 204 the page asks `Account/me` and says so when the browser kept no session, instead of a silent loop back to the form; the e-mail field gets the cursor (`cdkFocusInitial` only works in focus traps; focusing during change detection threw NG0100, so it focuses after); `isSignInPath` also knows `/sign-in/`, used by the interceptor, `safeReturnUrl` and the top bar; the top bar knows the sign-in page before the first navigation (no flash of page links).
