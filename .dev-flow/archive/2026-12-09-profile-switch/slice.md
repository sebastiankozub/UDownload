# USER-5: profile-switch

Status: done
Roadmap: M4, USER-5 `profile-switch`

## Goal

The user can pick another of their profiles from the top-right dropdown, and the browser remembers the choice, so reloading or coming back later still shows that profile as current.

## Out of scope

- Anything that changes with the profile: theme (UI-7), defaults (USER-6), search history (USER-2), media library and folders (M7). Switching only changes which profile is marked current.
- A shared `ICurrentProfile` for other modules: the first slice that needs the current profile in its own endpoint adds it, reading the same cookie through `ProfileCookie`.
- Switching from the `/profiles` page (it keeps showing the current profile with its "Current" mark; the dropdown is where you switch).
- Credentials on `EventSource` streams and `<video>` requests: search and playback do not depend on the profile yet. The slice that does makes them send the cookie (`new EventSource(url, { withCredentials: true })`).
- Handing a profile to another user (USER-4); signing in (`local` mode, AUTH-2).

## Domain

From `domain.md`: **Profile**, **Current profile**, **Profile dropdown**, **Current user**, R44-R47, R49.

Changed and new in `domain.md`:

- **Profile cookie** (new word): `udownload_profile`, set by the API, holds one profile id and nothing else, HttpOnly, kept a year, per browser. It is a hint, never a permission: it is checked against the current user's profiles on every request.
- R47 (revised): the current profile is the one the profile cookie names when it is one of the current user's profiles; otherwise (no cookie, garbage, a deleted profile, another user's profile) the user's oldest profile. Deleting the current profile therefore makes the oldest current.
- R50 (new): the profile cookie is set only when switching to one of the user's own profiles (R46); a profile of another user, or an unknown one, answers 404 and sets nothing.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | profiles `Default` (oldest), `Kids`, `Music` | asking for the current one with preferred id `Kids`; then with `Music` deleted and the preferred id still `Music`; then with a random id and with none | `Kids`; then `Default` (R47); `Default`; `Default` | `UserProfilesTests.Current_*` | [x] |
| 2 | the Owner with `Default`, `Kids` (http) | `PUT /api/Profiles/current {id: Kids}`, then `GET /api/Profiles` on the same client | `204` with `Set-Cookie: udownload_profile=<Kids id>; path=/; max-age=31536000; samesite=lax; httponly`; the list marks `Kids` current (R47, R50) | `ProfilesEndpointTests.Switch_SetsTheCookie_AndTheListFollowsIt` | [x] |
| 3 | the same, over https (the Visual Studio and dev setups) | the same `PUT` | the cookie also carries `secure` and `samesite=none`, for a frontend on another origin (`API_URL`); the dev frontend reaches the API through the `ng serve` proxy instead | `ProfilesEndpointTests.Switch_OverHttps_IsSecureAndCrossSite` | [x] |
| 4 | a cookie naming a profile that was deleted; garbage (`abc`); an empty value; another user's profile id | `GET /api/Profiles`, and `POST`, `PUT`, `DELETE` that answer a list or a profile | `200`, the oldest marked current, no error, no new `Set-Cookie`; the same marks in every answer (R47, R49) | `ProfilesEndpointTests.StaleCookie_FallsBackToTheOldest` (theory) | [x] |
| 5 | the Owner with `Default`; a second user's profile id | `PUT /current` with an unknown id, the second user's profile id, an empty JSON body, `{id: "x"}`, `{}` | `404`, `404` (R46), `400`, `400`, `400`; no `Set-Cookie` in any (R50) | `ProfilesEndpointTests.Switch_Refusals` | [x] |
| 6 | the allowed front origin and another origin | a request with `Origin` and a preflight `OPTIONS` | the allowed origin gets `Access-Control-Allow-Credentials: true` with its own origin echoed; another origin gets neither | `CorsCredentialsTests` | [x] |
| 7 | the frontend with an API address (`https://localhost:7101/api`) | any call to the API; a call to another address; the `config.json` read | the API call has `withCredentials`; the other and `config.json` do not | `credentials.interceptor.spec.ts` | [x] |
| 8 | profiles `Default` (current), `Kids`, `Music`; the dropdown open | clicking `Kids`; then `Kids` again | the menu lists all three in API order, `Default` ticked; the click sends `PUT /Profiles/current` `{id}`, then the list is read again (R49) and the button reads `Kids`, `Kids` ticked; the second click sends nothing; the menu still ends with "Manage profiles" | `app.component.spec.ts` "switches profile from the menu" | [x] |
| 9 | the same, the `PUT` answers 404 (the profile was deleted in another tab), then 500 | clicking `Music` | the list is read again either way (R49) and shows what the API says; the menu closes; no page error | `app.component.spec.ts` "reads the list again when a switch fails" | [x] |
| 10 | the dev backend, `ng serve` on another port (cross-origin), and the compose build on `64200` (same-origin) | switch, reload, switch in a second browser, delete the current profile | see Manual check | by hand | [x] |

## Approach

1. `UtubeRest/Modules/Profiles/UserProfiles.cs`: a preferred id on construction; `Current` is that profile when it is in the list, else the oldest (example 1). Callers pass it: `ProfileStore` methods take `Guid? preferredId` and build `UserProfiles` with it.
2. `UtubeRest/Modules/Profiles/ProfileCookie.cs` (new): name, read a profile id from a request (garbage and empty give null), write it with the attributes of examples 2 and 3 (`secure` and `samesite=none` only when `Request.IsHttps`; plain `lax` otherwise).
3. `ProfilesController.cs`: read the cookie for every answer (example 4); `PUT current` (examples 2, 3, 5), a body record with a nullable `Guid`.
4. `UtubeRest/Program.cs`: `AllowCredentials()` on the CORS policy (example 6); `CorsOrigins` already lists explicit origins, never `*`.
5. `UtubeFront/src/app/service/utube.service.ts`: `switchProfile(id)`. `credentials.interceptor.ts` (new), registered in `app.module.ts` with `provideHttpClient(withInterceptors(...))` (example 7).
6. `profiles/profile-list.ts`: `switchTo(id)`: the `PUT`, then `reload()` either way (examples 8, 9). `app.component.html/.ts`: the menu lists `profiles.profiles()`, ticks the current one, clicking another calls `switchTo`.
7. Specs: `UtubeRest.Tests/Profiles/`, `UtubeRest.Tests/CorsCredentialsTests.cs` (new), the frontend specs named above.
8. Docs: `docs/reference.md` (the `PUT` endpoint, the cookie, the dropdown), `README.md`, `domain.md`, `roadmap.md`.

## Manual check

- [x] One backend only (lessons), then `docker compose -f docker-compose.yml -f docker-compose.dev.yml up --build utuberest` and `cd UtubeFront; npm start`, `http://localhost:64100`.
- [x] On `/profiles` add `Kids` and `Music`. Dropdown: three profiles, the oldest ticked. Pick `Kids`: the button reads `Kids`; `/profiles` marks `Kids` "Current". Reload: still `Kids` (the cross-origin cookie works).
- [x] Open `http://localhost:64100` in another browser (or a private window): the oldest is current there (per browser).
- [x] Delete `Kids` while it is current: the oldest becomes current, the top bar follows.
- [x] The production build: `docker compose up -d --build`, `http://localhost:64200`: switch, reload, still the same. `docker compose down` afterwards.
- [x] Phone width (a reload after resizing): the dropdown's menu fits and the initial changes after a switch.
- [x] Afterwards stop every container and server so ports 5101, 7101, 64100 and 64200 are free.

## Notes

- Examples 1-10 and the decisions below approved by the user (2026-12-09).
- Branch: `feat/profiles-page`, reused for this slice on the user's request (2026-12-09). It was already merged into `master` (`0fdbc1f`) and fast-forwarded to it before this slice started.
- Decisions (me, for the user to veto at approval): the API sets the cookie (HttpOnly, a year) and `PUT /api/Profiles/current` is the switch; the dev frontend on another port is handled with credentials and CORS, not with a dev proxy; `secure` / `samesite=none` only over https, because behind nginx the API sees plain http (no forwarded-headers middleware) and the proxied setup is same-origin anyway.
- **Not yet verified:** that a browser stores and sends an `https://localhost:7101` cookie for `http://localhost:64100` calls (`samesite=none; secure`, credentials on both sides). The first thing to do when implementing is examples 2, 3, 6 and 7, then check it in the browser pane before building the menu; if it fails, the fallback is an Angular dev proxy (same origin) rather than a header.
- No `yt-dlp` behaviour involved.
- `/profiles` and its delete dialog keep working unchanged: its list comes from the same `GET`, so its "Current" mark follows the cookie.
- Implemented 2026-12-09, rows 1-9 test-first: `UserProfilesTests`, `ProfilesEndpointTests`, `CorsCredentialsTests`, `credentials.interceptor.spec.ts`, `app.component.spec.ts`; 427 backend tests and 182 frontend specs pass.
- The cross-origin assumption holds: from `http://localhost:64100` in the browser pane, `PUT /Profiles/current` with credentials answered 204, the next `GET` marked the profile current, and after a reload the app (through the interceptor) showed it; `document.cookie` is empty (HttpOnly). No dev proxy needed.
- Row 5 wording: "no body" became "an empty JSON body". A `PUT` with no body and no content type answers 415 before binding, which is ASP.NET's own answer; a client always sends JSON.
- The USER-7 spec line that the menu lists only the current profile was superseded by row 8 and now lists all three.
- The fallback tests of row 4 (`StaleCookie_*`, `DeletingTheCurrentProfile_*`) passed before the cookie was read, since the API ignored it; row 2 proves the cookie is read now.
- `ProfileStore` methods take the preferred id from the cookie (read per request by `ProfilesController`); `ICurrentProfile` for other modules waits for the first slice that needs it.
- Behind nginx the API sees plain http (no forwarded-headers middleware), so the proxied setup gets `SameSite=Lax` without `Secure`: same-origin, so it should work. Still to check by hand on port 64200.
- The dev backend and `ng serve` were stopped afterwards: ports 5101, 7101, 64100 and 64200 are free. The Visual Studio `UtubeRest` container is still stopped from the USER-7 check.
- The real `data/udownload.db` now holds `Youngsters` and `Kids` (the spike added `Kids`); this browser pane has `Kids` as its current profile.
- Correction 2026-12-09, found by the user in the manual check: in an incognito window (dev) the switch did not stick, or fell back to the oldest on the next page. `http://localhost:64100` and `https://localhost:7101` are different sites (the scheme counts), and incognito blocks third-party cookies; the browser-pane check above ran with them allowed, so it proved nothing for that case. Fix is the planned fallback: `ng serve` proxies `/api` to the dev backend's http port 5101 (`UtubeFront/proxy.conf.json`, `angular.json` `proxyConfig`) and `public/config.json` says `/api`, so dev is same-origin like the compose setup. Checked in the browser pane: config `/api`, every API call on `http://localhost:64100`, a switch survives navigating and a reload, a byte-range stream through the proxy answers 206. Not checked through the proxy: a search stream (it calls YouTube). The credentials interceptor and CORS credentials stay for a frontend configured with an API on another origin (`API_URL`).
- Closed 2026-12-09: every example and manual check confirmed (the manual ones by the user, after the dev proxy fix `b6413d0`, `72481ec`). 452 backend tests and 182 frontend specs pass; both builds succeed.
- Review of the slice diff (inline, not `/code-review`): no bugs. Fixed at close: the comment in `credentials.interceptor.ts` still described the cross-origin dev frontend.
