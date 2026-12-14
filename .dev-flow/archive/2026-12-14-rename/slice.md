# infra-4: rename

Status: done (2026-12-14, closed with example 10 and the manual checks open)
Roadmap: INFRA-4 `rename` (M9); the code's names follow in INFRA-5 `rename-code`

## Goal

The user finds the app called ReelNest in the browser, the docs and Docker. An existing install updated by following `docs/user/update.md` keeps its users, profiles, picked profile and browser settings.

## Out of scope

- Solution, projects, folders, namespaces, assembly (`UtubeRest.dll`), Dockerfiles, container paths (`/etc/udownload`, `40-udownload.sh`), `UtubeApiService`, the OpenAPI title, VS files, `CLAUDE.md`, skills: INFRA-5.
- Keeping `local`-mode users signed in across the update. Session keys are not kept on disk, so every update that recreates the container already signs them out. The old `udownload_session` is just ignored.
- Renaming the GitHub repo: the owner does that by hand on GitHub. The docs only say how to point an old clone at it.
- A logo, an icon or a domain.
- Archived slices and decisions keep the old name: they are history.

## Domain

- **App name** (new word): ReelNest, `reelnest` in lower case; UDownload before this slice.
- **App database**: now `reelnest.db`; R87 moves the old file.
- **Profile cookie**: now `reelnest_profile`; R88 moves the old one.
- Browser settings (`theme`, `colourTheme`, `colourThemeColours` in local storage) have no app prefix and the address doesn't change, so they stay with no work.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | an empty data folder | the API starts | it creates `reelnest.db`, no `udownload.db` | `AppDatabaseStartupTests.EmptyFolder_CreatesTheDatabase` (changed) | [x] |
| 2 | a data folder with only `udownload.db` holding a profile, plus its `-wal` / `-shm` files | the API starts | `reelnest.db` holds the profile; no `udownload.db*` file is left (R87) | `AppDatabaseStartupTests.OldDatabase_IsMovedWithItsData` | [x] |
| 3 | both `udownload.db` and `reelnest.db` (e.g. after a downgrade and an update again) | the API starts | `reelnest.db` is used, `udownload.db` is untouched, a warning names both files | `AppDatabaseStartupTests.BothDatabases_UsesTheNewOne` | [x] |
| 4 | only `udownload.db`, and the rename fails (file in use, read-only folder) | the API starts | it stops with a message naming both files; `udownload.db` is untouched | `AppDatabaseStartupTests.FailedMove_StopsTheApi` | [x] |
| 5 | a browser with only `udownload_profile=<id of the user's second profile>` | it asks for its profiles | that profile is current; the response sets `reelnest_profile=<id>` and deletes `udownload_profile` (R88) | `ProfilesEndpointTests.OldProfileCookie_IsCurrentAndMoved` | [x] |
| 6 | a browser with `udownload_profile=A` and `reelnest_profile=B` | it asks for its profiles | B is current; `udownload_profile` is deleted | `ProfilesEndpointTests.BothProfileCookies_NewOneWins` | [x] |
| 7 | an old `udownload_profile` naming another user's profile | it asks for its profiles | the user's own default is current, as with a foreign new cookie (R47, R50) | `ProfilesEndpointTests.OldProfileCookie_OfAnotherUser_IsIgnored` | [x] |
| 8 | `local` mode | the user signs in | the session cookie is `reelnest_session`; switching profile sets `reelnest_profile` | `SignInEndpointTests.RightPassword_SetsTheSessionCookie_AndMeIsTheOwner`, `ProfilesEndpointTests.Switch_SetsTheCookie_AndTheListFollowsIt` (cookie names changed) | [x] |
| 9 | the app opens | — | the browser tab, the top bar and the home page say ReelNest; no UDownload or UtubeFront | `app.component.spec.ts` "shows the page between a top bar and a bottom bar" and the sign-in page test, `home.component.spec.ts` "shows the app name" (new); the tab title (`index.html`) by hand | [x] |
| 10 | an install updated as `docs/user/update.md` says: `docker compose down`, `git pull`, `docker compose up -d --build` | it starts | containers `reelnest-api-1`, `reelnest-web-1` (project `reelnest`) are running and no old `udownload-*` ones; users, profiles, the picked profile, theme and downloads are there; `local` mode asks for sign-in once | by hand | [ ] |

## Approach

1. `UtubeRest/Host/StorageOptions.cs` (`reelnest.db`, keep the old name as a constant), `UtubeRest/Host/AppDatabase.cs` (`Migrate` moves the old file first): examples 1-4.
2. `UtubeRest/Modules/Profiles/ProfileCookie.cs` (read the old name, move it), plus wherever the profile is resolved per request: examples 5-7.
3. `UtubeRest/Modules/Accounts/LocalSignIn.cs` (`SessionCookieManager.Name`): example 8. Update the cookie names in `UtubeRest.Tests` (`ProfilesEndpointTests` and others).
4. `UtubeFront/src/index.html` (`<title>`), `app.component.html` (`.app-name`), `home/home.component.html`: example 9.
5. `docker-compose.yml`, `docker-compose.dev.yml`: top-level `name: reelnest`, services `utuberest` / `utubefront` → `api` / `web`, images `reelnest-api` / `reelnest-web`; `docker-compose.dcproj` and `launchSettings.json` service names; `.claude/launch.json` names none.
6. `.env`, `.env.dev`, `.env.example` (comments, compose names); `UtubeRest.Tests/Host/EnvExampleTests.cs` if it checks them.
7. Docs: `README.md`, `docs/user/*` (`update.md`: `docker compose down` **before** `git pull`, the sign-in, the repo URL with `git remote set-url`, how to clear old containers if the order was missed, and the downgrade path with `udownload.db`), `docs/dev/*` (app name, compose service names and the `docker compose ... utuberest` commands, the `udownload` docker network). Code paths such as `UtubeRest/...` stay until INFRA-5.
8. `CLAUDE.md` only for compose commands (`up --build api`) and the DB file name.

## Manual check

- [ ] Example 10 on the main checkout: back up `data`, run the old version with a second profile picked and a theme set, then follow `update.md` step by step.
- [ ] The same in `local` mode: one sign-in, then the same profile as before.
- [ ] `docker ps -a` shows no `udownload-*` container; `docker images` shows `reelnest-api`, `reelnest-web`.
- [ ] Production and development compose both start (lesson: they differ); `GET https://localhost:7101/api/Account/me` answers.
- [ ] Visual Studio's Docker mode still starts the API (service `api`).
- [ ] The browser tab says ReelNest.
- [ ] Downgrade as `update.md` says: the old version starts on its `udownload.db`.

## Notes

- 2026-12-14: HomeReel was checked and dropped. The GitHub org `homereel`, the Docker Hub org `homereel`, homereel.com and homereel.app are taken, and 14 GitHub repos (several self-hosted video libraries) use the name. The owner picked **ReelNest** over ReelCellar, knowing that the GitHub org `reelnest` (empty, 2025) and reelnest.com are taken and ~30 repos use the name. Nothing we ship needs those: images are built locally, and the repo stays under the owner's account (`sebastiankozub/ReelNest` is free).
- Size: 882 mentions in 315 files, so the rename was split. This slice does what users see and what an install depends on; INFRA-5 does the code's names.
- Compose: the project name came from the clone's folder (`udownload`). A fixed `name: reelnest` makes containers and the network the same for every clone. But after `git pull` the old containers belong to another project and keep the ports, so `update.md` must stop the app **before** pulling. `--remove-orphans` would not find them.
- The session cookie is encrypted with Data Protection keys kept only inside the container (`/home/app/.aspnet`, not a volume). Every update already signs `local`-mode users out, so renaming it costs nothing extra.
- `data/` holds no `-wal` / `-shm` files when the API is down, but a killed API leaves them (EF Core creates the database in WAL mode).
- Review (`/code-review xhigh` and the engineering review, 2026-12-14), fixed:
  - The first move renamed the main file and then its WAL, so an interrupted start could lose WAL rows, and a stale `reelnest.db-wal` blocked every start. Now the old database is opened once so SQLite folds its WAL back in, stale new-name files are deleted, and a single rename does the move. The plan lives in plain `AppDatabaseMove` (CLAUDE.md: rules in plain classes).
  - `ProfileCookie.Read` wrote the moved cookie at once, so a switch sent two `reelnest_profile` headers. The move now waits for the response to start and skips when a switch wrote the cookie; the choice is plain `ProfileCookie.Choose`.
  - `udownload_session` was never deleted. The session cookie manager now deletes it and its chunks.
  - nginx proxied to the generic name `api`. The API now has the network alias `reelnest-api`.
  - The "pulled first" recovery left the old containers: they are orphans of the new compose file, so the command needs `--remove-orphans`.
  - The fixed project name merges a second clone into the first one. `settings.md` and `.env` now explain `COMPOSE_PROJECT_NAME`.
  - The failed-move test relied on Windows file locks. It now puts a folder where the new file goes.
- Open: the README and install guide clone `sebastiankozub/ReelNest`, which exists only after the owner renames the GitHub repo. Rename it before pushing this.
- Second review (`/code-review high`, 2026-12-14), fixed: `update.md` warns that a second clone needs its own `COMPOSE_PROJECT_NAME`; the both-databases warning says what to do; a test for the old session cookie on sign-out; stale names in `reference.md` and `lessons.md`. Left as is: an old profile cookie naming a deleted profile is still moved (harmless, R47 ignores it).
- Closed 2026-12-14 at the owner's word with example 10 and every manual check unconfirmed; they wait in `docs/dev/manual-checks.md` (section 7 "Update from UDownload", run E). The GitHub repo rename is still open too.
