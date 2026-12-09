# auth-mode: run in `none` mode as the Owner

Status: done
Roadmap: AUTH-1

## Goal

The user picks the auth mode with `AUTH_MODE` in `.env` (default `none`) and, in `none` mode, uses the app exactly as today while the API sees every request as the Owner (admin) and the top bar shows "Owner".

## Out of scope

- Sign-in, sign-out, users, logins, Identity, cookies: AUTH-2 (`local`) and AUTH-3 (`oidc`). `local` and `oidc` only stop the API with a clear message.
- Any database or table: INFRA-3. The Owner has no row anywhere.
- Profiles and the profile dropdown: USER-3.
- Changing the mode from inside the app (`docs/IDEAS.md`).
- Persisting data protection keys and redirecting HTTP to HTTPS: nothing uses a cookie yet.
- Moving the existing code into modules (INFRA-2); only the new Accounts code starts in `Modules/Accounts/` (decision 006).
- Setting the mode in the config folder's `appsettings.json`: compose always passes `Auth__Mode` (like `Cors__FrontOrigin`), so only `.env` and the VS launch profiles pick it.
- Admin-only delete and empty-folder cleaning: FILE-10 `admin-only-files`. In `none` mode the Owner is admin, so nothing would change today.

## Domain

- **Auth mode** (new word): `none`, `local` or `oidc`, from `AUTH_MODE` in `.env` (`Auth:Mode` in the API); missing or blank means `none`; case and surrounding spaces do not matter.
- **Current user** (new word): who a request is, as the code sees it: our user id (`app_user_id` claim) and whether they are admin; the same code in every mode (`ICurrentUser`). Not the login key, not the profile.
- **Owner** (exists): in `none` mode only in code, fixed id `OwnerUser.Id`, name `Owner`, role `admin`.
- **R40** (new): The API starts only with a known auth mode it supports: `none` today; `local` and `oidc` stop it with a message naming the slice that brings them, anything else with a message listing the three modes.
- **R41** (new): Every endpoint requires a signed-in user (fallback policy); a request without one gets 401, never a redirect. In `none` mode every request is signed in as the Owner.
- Also holds: R24 (`.env` wins), R29 (`AUTH_MODE` explained in `.env.example`).

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | `Auth:Mode` missing, empty, `none`, ` None ` | read the mode | `none` | `AuthModeTests.None_IsTheDefault` | [x] |
| 2 | `Auth:Mode` = `local` / `oidc` | the API starts | it stops: "Auth mode 'local' is not available yet (AUTH-2); use none" / "... (AUTH-3) ..." | `AuthModeTests.LocalAndOidc_AreNotAvailableYet`, `AuthModeStartupTests.Local_StopsTheApi` | [x] |
| 3 | `Auth:Mode` = `nonee` | the API starts | it stops: "Unknown auth mode 'nonee'; use none, local or oidc" | `AuthModeTests.UnknownMode_IsRefused` | [x] |
| 4 | a principal with `app_user_id` = X and role `admin`; one with role `user` | `ICurrentUser` reads it | `UserId` = X, `IsAdmin` true; second `IsAdmin` false | `CurrentUserTests` | [x] |
| 5 | `none` mode, a request with no cookie or header | `GET /api/Account/me` | `200 { id: OwnerUser.Id, name: "Owner", admin: true, mode: "none" }` | `AccountEndpointTests.None_AnswersTheOwner` | [x] |
| 6 | `none` mode | `GET /api/StreamStorage/files`, `/swagger/v1/swagger.json` in Development | `200` as today (`/api/Values` by hand: it runs `ffmpeg` and `yt-dlp`) | `ProductionStartupTests` (unchanged), `AccountEndpointTests.None_KeepsEndpointsOpen` | [x] |
| 7 | the `none` scheme replaced by one that signs in nobody | `GET` files, search stream, `Account/me` | `401`, no `Location` header | `FallbackPolicyTests.Anonymous_Gets401NotARedirect` | [x] |
| 8 | `docker-compose.yml` passes `Auth__Mode=${AUTH_MODE:-none}` | `EnvExampleTests` runs | `AUTH_MODE` has an explained line in `.env.example` (and `.env`, same text) | `EnvExampleTests.ListsEveryComposeVariable` (exists, goes red first) | [x] |
| 9 | `me` answers the Owner; `me` fails | the app opens | the top bar shows "Owner" (title "Owner, admin; no sign-in in none mode"), no sign-in or sign-out; on failure nothing is shown and the page works | `app.component.spec.ts` | [x] |

## Approach

1. `UtubeRest/Modules/Accounts/` (namespace `UtubeRest.Accounts`, new folder): `AuthMode.cs` (parse and check, R40), `OwnerUser.cs` (`Id` constant Guid, `Name`), `ICurrentUser.cs` + `CurrentUser.cs` (from `IHttpContextAccessor`), `NoneAuthHandler.cs` (`AuthenticationHandler`, claims `app_user_id`, name, role `admin`), `AccountsSetup.cs` (`AddAccounts(configuration)`: mode, scheme, fallback policy, `ICurrentUser`), `AccountController.cs` (`GET api/Account/me`). `AccountController` and what its constructor and answer use (`AuthSettings`, `Me`) must be public too; `CurrentUser` and `NoneAuthHandler` are internal.
2. `UtubeRest/Program.cs`: `AddAccounts`, `UseAuthentication` / `UseAuthorization` after `UseCors`.
3. `UtubeRest/appsettings.json`: `"Auth": { "Mode": "none" }`.
4. `docker-compose.yml`: `Auth__Mode=${AUTH_MODE:-none}` under `utuberest.environment`; `.env.example` and `.env`: `AUTH_MODE` section; `UtubeRest/Properties/launchSettings.json` `Container (Dockerfile)`: `"Auth__Mode": "none"`. The VS `Docker Compose` profile reads `.env` through compose.
5. Tests in `UtubeRest.Tests/Accounts/` (`AuthModeTests`, `CurrentUserTests`, `AccountEndpointTests`, `FallbackPolicyTests`, `AuthModeStartupTests`), with a small test scheme that signs in nobody.
6. `UtubeFront/src/app/service/utube.service.ts`: `getMe()`; `app.component.ts/.html/.css`: the user in the top bar left of the disk space (the disk space stays next to the theme switch, as an existing spec requires); `app.component.spec.ts`.
7. Docs: `docs/reference.md` (`Account/me`, auth mode), `README.md` / `docs/INSTALL.md` (`AUTH_MODE`, `none` = LAN only), `domain.md` rules R40-R41.

## Manual check

- [x] `GET /api/Values` in the dev container answers as before (smoke test).
- [x] `docker compose -f docker-compose.yml build`, then plain `docker compose up -d`: the app at `http://localhost:64200` searches, downloads, plays, deletes as before; the top bar shows "Owner".
- [x] `AUTH_MODE=local` in `.env`, `docker compose up -d`: `docker compose logs utuberest` shows the "not available yet" message and the API does not serve; back to `none` works again.
- [x] Dev compose (`--env-file .env.dev`) with `npm start`: Swagger lists `Account/me`, the frontend at `http://localhost:64100` shows "Owner", the search stream and the player work.
- [x] Visual Studio: `Docker Compose` and `Container (Dockerfile)` profiles both start in `none` mode (`GET /api/Account/me` answers the Owner).
- [x] Phone width: the Owner label does not push the theme switch off the top bar.

## Notes

- Branch `feat/auth-mode` from `master`.
- No `yt-dlp` behaviour is involved. `.env` reaching compose by interpolation is already relied on (`FRONT_PORT`, `FRONT_ORIGIN`); the VS `Docker Compose` profile runs compose in the repo root, so it reads `.env` too: confirmed in the manual check, not before.
- A start-up failure with `restart: unless-stopped` makes the production container restart in a loop; the message repeats in the logs. Accepted: the user sees it in `docker compose logs` / `ps` and fixes `.env`.
- `me` already carries `mode` so AUTH-2 can show sign-in and sign-out without changing the contract.
- The decision-003 risk "the `none` scheme is registered in `local`/`oidc`" cannot be tested until those modes start (AUTH-2); example 2 guarantees they do not start with it.
- Plain `docker run --env-file .env` (README, INSTALL "Without Compose") passes `AUTH_MODE` as is, not as `Auth__Mode`, so there it does nothing and the API stays in `none`. Harmless while `none` is the only mode; AUTH-2 must map it (or document `Auth__Mode`) before `local` works there.
- Example 6 passed at once (behaviour already there); it guards Swagger and the open endpoints under the fallback policy of example 7.
- The stream case of example 7 uses an invalid playlist id, refused before `yt-dlp` runs (R15), so even the red run never called YouTube.
- Manual check confirmed by the user on 2026-12-09.
- Review at close (nits, nothing blocking): the `none` scheme is registered without a mode check (safe only because `local`/`oidc` stop the API; carried to AUTH-2); plain `docker run` ignores `AUTH_MODE` (carried to AUTH-2); `ICurrentUser` throws outside a request (pass the user id into background jobs when they need it); `me` reads the name from `User.Identity` instead of `ICurrentUser`; the unknown-mode message keeps the value's surrounding spaces.
