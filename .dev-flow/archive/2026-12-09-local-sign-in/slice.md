# AUTH-2: local-sign-in

Status: done
Roadmap: M3, AUTH-2 `local-sign-in` (split on 2026-12-09: the API here, the sign-in page, top bar and dev proxy in AUTH-11 `sign-in-page`)

## Goal

The owner can start the API with `AUTH_MODE=local`, sign in and out through `/api/Account` (Swagger today, the page in AUTH-11) with `ADMIN_EMAIL` / `ADMIN_PASSWORD` from `.env`, and finds the profiles they made in `none` mode; nobody without a session gets anything but 401.

## Out of scope

- Any screen: the sign-in page, the user's name and Sign out in the top bar, and sending the browser to sign-in on a 401 are AUTH-11 `sign-in-page`. Until then `local` mode is usable only from Swagger; the frontend shows 401 errors.
- Users other than the owner: creating, disabling, resetting passwords (USER-1), sign-up (AUTH-10). Only the owner can sign in here.
- Changing your own password in the app; e-mail of any kind (decision 003).
- `oidc` (AUTH-3), PostgreSQL (AUTH-9).
- Anything per profile. The profile cookie (USER-5) stays as it is at sign-in and sign-out: it is a hint checked against the signed-in user (R47).

## Domain

Words: User, Login, Owner, Auth mode, Current user (`domain.md`). New:

- **Session cookie**: the `HttpOnly` cookie the API sets at sign-in in `local` mode, `SameSite=None; Secure` over https (the dev frontend on its own origin, as the profile cookie), `SameSite=Lax` over http (behind the proxy, same origin), like the profile cookie (USER-5); it carries `app_user_id` and the role, fixed when issued (decision 003).
- **Account** (already a word in User): the Identity account in `local` mode, found by its e-mail; its login `(local, <Identity id>)` points to the user.

Rules (R50 is USER-5's):

- R40 changes: `local` starts when `ADMIN_EMAIL` and `ADMIN_PASSWORD` are set and the password has at least 8 characters; otherwise the API stops with a message naming the missing or short setting. `oidc` still stops (AUTH-3).
- R41 unchanged, now checked in `local` mode too.
- R51: The auth mode is `Auth:Mode` when set, otherwise the `AUTH_MODE` environment variable (plain `docker run`); same for `ADMIN_EMAIL` / `ADMIN_PASSWORD` (`Auth:AdminEmail` / `Auth:AdminPassword`).
- R52: In `local` mode every start makes sure the owner exists: the user with `OwnerUser.Id` and the role `admin`, an account with `ADMIN_EMAIL` and `ADMIN_PASSWORD`, and the login `(local, <account id>)`. `.env` wins: a changed e-mail or password replaces the stored one (the only way back from a forgotten owner password). Nothing else is created or changed.
- R53: Signing in takes an e-mail (case ignored) and a password; any failure answers 401 with the same message, whether the e-mail is unknown or the password wrong. After 5 failures in a row the account is locked for 5 minutes, also for the right password.
- R54: The `none` scheme exists only in `none` mode; in `local` a request is signed in only by the session cookie.
- R55: Signing out removes the session cookie; signing in and out are the only endpoints open without a session.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | `Auth:Mode` unset, `AUTH_MODE=local` in the environment (plain `docker run`); also `Auth:Mode=none` with `AUTH_MODE=local` | the mode is read | `local`; `Auth:Mode` wins when both are set (R51) | `AuthModeTests` | [x] |
| 2 | `AUTH_MODE=local` and `ADMIN_EMAIL` missing; or `ADMIN_PASSWORD` missing; or a 7-character password | the API starts | it stops with a message naming the setting (R40) | `AuthModeStartupTests` | [x] |
| 3 | `local`, an empty database | the API starts, then starts again | one user `OwnerUser.Id`, name `Owner`, role `admin`; one account with `ADMIN_EMAIL`; one login `(local, <account id>)`; the second start adds nothing (R52) | `OwnerSeedTests` | [x] |
| 4 | the owner exists; `.env` now has another password (then another e-mail) | the API starts | only the new password (e-mail) signs in; still one user, account and login (R52) | `OwnerSeedTests` | [x] |
| 5 | `local`, no cookie | `GET /api/Account/me`, `/api/Profiles`, `/api/StreamStorage/files` | 401, never a redirect; the `none` scheme is not registered (R41, R54) | `LocalModeTests` | [x] |
| 6 | `local`, the owner | `POST /api/Account/signin` with `ADMIN_EMAIL` in other case and the right password, then `GET me` with the cookie | 200 and an `HttpOnly` cookie, `SameSite=None; Secure` over https and `Lax` over http; `me` = `OwnerUser.Id`, `Owner`, admin, mode `local` (R53) | `SignInEndpointTests` | [x] |
| 7 | `local` | sign in with a wrong password; with an unknown e-mail | both 401 with the same body, no cookie (R53) | `SignInEndpointTests` | [x] |
| 8 | 5 wrong passwords in a row | sign in with the right password | 401 while locked (the lockout ends about 5 minutes later); once the lockout end is past, 200 (R53). Identity 8 reads the system clock, so the test moves the lockout end into the past | `SignInEndpointTests` | [x] |
| 9 | signed in | `POST /api/Account/signout` (JSON body `{}`), then `GET me` with what the client now holds | the cookie is cleared; `me` answers 401 (R55) | `SignInEndpointTests` | [x] |
| 10 | profiles made in `none` mode in a data folder | the API restarts there in `local` and the owner signs in | `GET /api/Profiles` lists the same profiles; nothing was copied (decision 005) | `NoneToLocalTests` | [x] |
| 11 | `local`, no cookie | every endpoint the API maps except sign-in and sign-out | 401 (risk "an endpoint is left open", R55) | `LocalModeTests` | [x] |

Example 11 is a loop over the app's endpoint data source, not a new behaviour; it may fold into example 5.

## Approach

1. Packages: `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 8.0.11 in `UtubeRest.csproj`.
2. `Modules/Accounts/AuthMode.cs`: R51 fallback, `local` accepted; `AuthSettings` gains the admin e-mail and password, checked at start (R40).
3. `Modules/Accounts/AccountsDbContext.cs` (new): `IdentityUserContext<IdentityUser<Guid>, Guid>` (no Identity role tables: the role lives on our user), tables `accounts_user` (id, name, role), `accounts_login` (provider, key → user id, unique per provider and key, and per user and provider), Identity tables renamed `accounts_identity_*`. First migration in `Modules/Accounts/Migrations`.
4. `Modules/Accounts/OwnerSeed.cs` (new, hosted service after `AppDatabaseStartup`): R52, in one transaction.
5. `Modules/Accounts/AccountsSetup.cs`: per mode, `none` → `NoneAuthHandler` as today; `local` → `AddIdentityCore` + cookie scheme (`HttpOnly`, SameSite and `Secure` as `ProfileCookie.Write`, 14 days sliding, 401 and 403 instead of redirects), lockout 5 / 5 min, password minimum 8 and no composition rules; a claims principal factory adds `app_user_id` and the role from the login (decision 003).
6. `Modules/Accounts/AccountController.cs`: `POST signin`, `POST signout` (`[AllowAnonymous]`, `local` only; 404 in `none`).
7. `docker-compose.yml` (`ADMIN_EMAIL`, `ADMIN_PASSWORD`), `.env.example` and `.env` (Sign-in section), `UtubeRest/Properties/launchSettings.json` (a `local` example stays commented out / documented).
8. Docs: `docs/reference.md` (Account endpoints, modes), `domain.md` (R40, R51-R55, Session cookie), `roadmap.md`, `README.md` (`local` mode from Swagger until AUTH-11).

Tests: `UtubeRest.Tests/Accounts/` (`OwnerSeedTests`, `LocalModeTests`, `SignInEndpointTests`, `NoneToLocalTests`); a `TestApp` setting helper for `local` with an admin.

## Manual check

- [x] `docker compose --env-file .env.dev up --build utuberest` with `AUTH_MODE=local` and the admin lines: the API starts and creates the owner (user, 2026-12-09). Not tried by hand: without `ADMIN_PASSWORD` it stops (covered by `AuthModeStartupTests`).
- [x] Swagger on `http://localhost:5101`: `POST signin` with the `.env` e-mail and password; the frontend on `http://localhost:64100` then lists the profiles made in `none` mode, which it showed empty (401) before (user, 2026-12-09). Not tried by hand: `me` after sign-out (covered by `SignInEndpointTests`).
- [ ] Change `ADMIN_PASSWORD`, restart: only the new password works. Not tried by hand (covered by `OwnerSeedTests`).
- [ ] Back to `AUTH_MODE=none`, restart: the frontend works as before, same profiles. Not tried by hand (covered by `NoneToLocalTests` and the `none`-mode tests).
- [x] `data/udownload.db` has the `accounts_*` tables and the `accounts_migrations` history; the owner row has the Owner's fixed id and the role `admin`, the three `none`-mode profiles still carry it (read by Claude, 2026-12-09).

## Notes

- Examples 1-11 and the defaults in these notes approved by the user (2026-12-09).
- Decisions (user, 2026-12-09): split by layer, the page and the dev proxy spike in AUTH-11 `sign-in-page`; `.env` wins for the owner's e-mail and password at every start; UI-5, UI-7 and USER-6 are skipped for now, they hardly touch the `none` → `local` switch.
- Worktree `.claude/worktrees/local-sign-in`, branch `feat/local-sign-in` from `master` (now `4d19ed9`). R50 is USER-5's; this slice starts at R51.
- Defaults I chose (say if any should change): sign-in by e-mail; session 14 days sliding, no "remember me"; lockout 5 failures / 5 minutes (Identity's default); password at least 8 characters, no composition rules; the owner's display name `Owner`, as in `none` mode.
- Role source: decision 003 says Identity roles in `local`; here the role is a column on `accounts_user` (decision 005's User), so it does not depend on the sign-in side and `oidc` can fill the same column. No Identity role tables.
- Master moved while shaping (2026-12-09): USER-5 merged (`30d370e`, `4d19ed9`) and the branch was fast-forwarded to it. It brought CORS `AllowCredentials` for the listed origins, `credentialsInterceptor` (`withCredentials` on API calls) and `ProfileCookie` (`SameSite=None; Secure` over https, `Lax` over http), verified in the browser pane from `http://localhost:64100`. So the session cookie copies that pattern instead of `SameSite=Strict` (which a browser would not send from `http://localhost:64100` to `https://localhost:7101`: another scheme is another site), and the dev proxy spike planned for AUTH-11 is most likely not needed; AUTH-11 only checks that sign-in works the same way.
- CSRF: cross-origin requests with credentials are allowed only from the listed origins (`CorsOrigins`); `signin` takes JSON, so another site's form cannot post it (preflight). `signout` with no body could be posted by another site (a forced sign-out, harmless); it requires a JSON body too, so it gets the same preflight.
- USER-5's slice folder is still open on `master` (manual check on port 64200 pending): two slices are open at once, on purpose.
- Security stamp: a copied cookie stays valid after sign-out until it expires (R55 only promises the browser's cookie is removed). Revoking sessions comes with USER-1 (disable a user).
- No external behaviour to verify in the container: no `yt-dlp` involved.
- Implemented 2026-12-09, examples 1-11 test-first (`AuthModeTests`, `AuthModeStartupTests`, `OwnerSeedTests`, `LocalModeTests`, `SignInEndpointTests`, `NoneToLocalTests`). Example 10 passed at once: it follows from the owner's fixed id (examples 3 and 6).
- The Accounts database is registered in every mode, not only `local`: `dotnet ef` builds the context through `Program` in `none` mode, and the tables are ready when `none` becomes `local`. In `none` they stay empty (decision 003 said "no user tables"; nothing reads them there).
- `ProfileCookie`'s https/http choice moved to `Host/BrowserCookie.cs`, shared with the session cookie (`SessionCookieManager`).
- A failed sign-in answers a fixed problem without `traceId`, so the bodies are byte for byte the same (R53).
- `TestApp` takes a `TestDataFolder` to start the API twice on one folder, and `TestApp.Local(...)` starts it in `local` mode.
- `docker-compose.yml` needed only a comment: `env_file` already passes `ADMIN_EMAIL` / `ADMIN_PASSWORD` as they are, and R51 reads them. `launchSettings.json` unchanged: JSON has no comments, and the `Container (Dockerfile)` profile stays `none` (switch `Auth__Mode` there and add `Auth__AdminEmail` / `Auth__AdminPassword` to try `local` from Visual Studio).
- Swagger (Development only) is middleware, not an endpoint, so it stays open without a session in `local` mode; production has no Swagger.
- Closed 2026-12-09 on the user's word with three manual checks not tried by hand (stop without a password, sign-out, password change, back to `none`); each is covered by the tests named in **Manual check**.
- The manual check showed what AUTH-11 must solve: in `local` mode the frontend shows no profiles and no way in, only 401s. Until then sign in through Swagger on the **http** port 5101: cookies are not kept per port, so the `Lax` cookie for `localhost` reaches the dev frontend.
- Superseded note: during the check another session moved the dev frontend behind an `ng serve` proxy to `http://localhost:5101` (`UtubeFront/proxy.conf.json`, uncommitted then), so page and API share an origin in dev too. The cross-origin pattern above still serves `https://localhost:7101` callers.
- Review (2026-12-09, by hand: the branch was already merged): no blocking findings. Every state-changing endpoint takes JSON or is PUT / DELETE, so a cross-site form cannot reach it even where the cookie is `SameSite=None`. Left as a known gap: an unknown e-mail is answered faster than a wrong password (no hash checked), so timing can tell which e-mails exist.
