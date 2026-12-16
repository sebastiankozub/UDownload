# Roadmap

The MVP (M1) is done. One slice at a time. Next, the three auth modes step by step (decision 003): `none` mode with profiles and their settings in SQLite, then `local` mode with sign-in, admins and sign-up.

`none` (the Owner only in code; the database holds profiles and their settings, the current profile is kept in a cookie):

1. AUTH-1 `auth-mode`: the mode from `.env` and the VS launch profiles, the Owner in code
2. INFRA-3 `app-database`: SQLite, migrations, a `DbContext` per module
3. USER-3 `profiles`: profiles in the database and their API, then USER-7 `profiles-page`: the profile dropdown and the Profiles page
4. USER-5 `profile-switch` (done)
5. UI-5 `themes` (with UI-6 `theme-admin`, done), then UI-7 `user-theme` (done)
6. USER-6 `profile-defaults` (done), then USER-10 `search-defaults` (done; manual checks wait in `docs/dev/manual-checks.md`)

`local` (the owner from `.env` in the database with the Owner's fixed id, so `none`-mode profiles stay theirs):

7. AUTH-2 `local-sign-in` (the API; includes switching from `none` to `local`, done), then AUTH-11 `sign-in-page` (done)
8. USER-1 `family-admin` (the API, done), then USER-8 `users-page` (done)
9. AUTH-10 `local-sign-up` (done; manual checks wait in `docs/dev/manual-checks.md`), then USER-9 `sign-up-approval` (done)

Steps 5-6 do not block sign-in and may move after step 9; on 2026-12-09 they were skipped for now and AUTH-2 started. Then AUTH-9 `postgres` (needed by `oidc` and the bundled Keycloak, not by `none` or `local`), M6, the rest of M3 and M4, M5, M7. INFRA-2 `modules` may go anywhere: the new modules (Accounts, Profiles) follow decision 006 from the start. M8 and M9 slices may go between any two slices.

Slice ids are the area and a number (`UI-4`, `AUTH-1`); numbers are never reused.

Finished milestones and slices: `archive/roadmap-done.md`.

Not yet confirmed by hand from the MVP (`deploy-docs`, examples 3-8): following `docs/user/install.md` on Windows and Linux, and updating.

## M2: UI updates

Angular Material with switchable dark and light themes, then more themes managed by the admin and chosen per profile, see `decisions/002-ui-look.md`. UI-6 needs the admin role (M3), UI-7 needs profiles (USER-3).

| Id | Slice id | The user can ... | Status |
|---|---|---|---|
| UI-4 | ui-responsive | use every page comfortably in a tablet and a phone browser | done |
| UI-5 | themes | pick one of several colour themes (each with a dark and a light variant) from the top bar; as admin, enable and disable themes, set the default theme for everyone, and add an own theme from two colours (UI-6 merged in on 2026-12-14) | done |
| UI-6 | theme-admin | merged into UI-5 `themes` on 2026-12-14 | merged |
| UI-7 | user-theme | set a theme per profile on `/profiles` among the enabled ones (decision 005), applied when switching profiles and before the first render; the dark/light switch stays per browser | done |

## M3: authentication

Who gets in: the three auth modes and signing in. Data is owned by a user (`app_user`), never by a sign-in: `local` and `oidc` add a login (`local`/`oidc` + key) to a user, and the owner has the same fixed id in every mode, so changing the mode keeps every user's profiles and data. AUTH-1 comes first.

See `decisions/003-accounts.md`. Three auth modes, picked in `.env` when running `docker compose`:

- `none`: personal use, no sign-in (today's behaviour); the Owner exists only in code (fixed id, admin), the database holds only profiles and their settings.
- `local`: simple accounts with passwords for a family: the owner (first admin) from `.env`; admins create users and other admins; people can sign up with an e-mail when `LOCAL_SIGNUP` allows it (default: an admin approves).
- `oidc`: an external provider (Keycloak or any OIDC one) configured in `.env`; for a homelab without one, a Keycloak service can be started from the same compose file.

| Id | Slice id | The user can ... | Status |
|---|---|---|---|
| AUTH-1 | auth-mode | (foundation) run in `none` mode as the Owner, who exists only in code: a `none` authentication scheme (`NoneAuthHandler`) makes every request the Owner with a fixed id (`OwnerUser.Id`) and the role `admin`, so the rest of the code is the same in every mode (decision 003); `ICurrentUser`, the fallback policy and `GET /api/Account/me` are in place, the top bar shows the Owner. `AUTH_MODE` comes from `.env` (compose and the VS `Docker Compose` profile) and from `Auth__Mode` in the VS `Container (Dockerfile)` launch profile, default `none`; `local` and `oidc` stop the API with a clear message until AUTH-2 and AUTH-3. No database yet | done |
| AUTH-2 | local-sign-in | in `local` mode, sign in and out through `/api/Account` with an e-mail and password (Swagger until AUTH-11). The Accounts module gets its tables (`accounts_user`, `accounts_login`) and the Identity tables; `app_user_id` is added to the cookie at sign-in. Every start makes sure the owner from `ADMIN_EMAIL` / `ADMIN_PASSWORD` exists with the Owner's fixed id and the role `admin` (`.env` wins), so switching from `none` to `local` keeps every profile with nothing copied (was AUTH-6). Register the `none` scheme only in `none` mode, and read `AUTH_MODE` when `Auth:Mode` is unset (plain `docker run`). The page is AUTH-11 (split on 2026-12-09) | done |
| AUTH-3 | oidc-sign-in | in `oidc` mode, sign in through the provider set in `.env` (authority, client id, secret); `admin` comes from a provider role | todo |
| AUTH-4 | bundled-keycloak | start a ready Keycloak (realm import, admin user from `.env`) with the app through the `keycloak` compose profile, on the app's PostgreSQL server in its own database, when the homelab has no provider | todo |
| AUTH-5 | user-store | split: the SQLite database is INFRA-3 `app-database`, users and logins come with AUTH-2 `local-sign-in`; PostgreSQL is AUTH-9 | dropped |
| AUTH-6 | none-to-local | switch from `none` to `local` in `.env` and sign in as the admin from `.env`, who is the former Owner with all their profiles and data | merged into AUTH-2 |
| AUTH-7 | none-to-oidc | switch from `none` to `oidc`; the first sign-in matching `ADMIN_EMAIL` (or the admin role) becomes the owner: a user with the Owner's fixed id, keeping all the profiles and data of `none` mode | todo |
| AUTH-8 | local-to-oidc | move from `local` to `oidc` keeping every member, their profiles and data: first copy a SQLite database to PostgreSQL (`oidc` needs it); then a one-time `migrate-to-keycloak` command copies the Identity users (email, enabled, roles, PBKDF2 password hashes) into Keycloak through its admin API and adds an `(oidc, id)` login to each user; a member whose hash cannot be moved sets a new password once. Other providers: link by verified email. Spike first: Keycloak accepts the Identity hashes | todo |
| AUTH-9 | postgres | pick PostgreSQL instead of SQLite in `.env` (`DB_PROVIDER=postgres`; `COMPOSE_PROFILES=postgres` starts the `postgres` service); one migration set per provider, the repository tests run on both (also the concurrent profile writes, which SQLite serializes with `BEGIN IMMEDIATE`); the API refuses a mismatch between `DB_PROVIDER` and the running services (decision 005). After the `local` slices: `oidc` and AUTH-4 need it | next |
| AUTH-10 | local-sign-up | in `local` mode, sign up with an e-mail and password on the sign-in page as set by `LOCAL_SIGNUP` in `.env`: `off`, `approval` (default: the new user sees "waiting for access" until an admin enables them) or `open`; no e-mail is sent (no confirmation link, no reset by mail) | done |
| AUTH-11 | sign-in-page | in `local` mode, sign in on a sign-in page and see their name and Sign out in the top bar; a 401 sends the browser to the sign-in page and back after sign-in; in `none` mode none of it shows. Check sign-in through the dev frontend's `ng serve` proxy (same origin) and the production proxy (decision 003, risks); search streams and the player work after sign-in. Until it is done, `local` mode works only after signing in through Swagger. Split from AUTH-2 on 2026-12-09 | done |

## M4: user profile

What a user can do, whatever the mode. `profiles` needs `app-database` (INFRA-3), `family-admin` needs `local-sign-in` (AUTH-2). A user has one or more profiles (`decisions/005-users-profiles.md`); theme (UI-7), media library (M7) and search history belong to a profile. USER-3 comes first. Two kinds of user (`decisions/003-accounts.md`):

- **admin**: everything a member can, plus managing users and admins (`local` mode; the owner from `.env` cannot be deleted, disabled or lose admin; in `oidc` the provider does it), themes (UI-6) and files (M5). Cannot see other users' search history.
- **member**: searches, downloads and plays the shared files, and has their own profiles, each with a search history, theme (UI-7) and folders (M7).

| Id | Slice id | The user can ... | Status |
|---|---|---|---|
| USER-1 | family-admin | in `local` mode, as admin, through `/api/Users` (Swagger until USER-8) list users, create users and admins, disable and enable them (also approving sign-ups), reset their passwords, and make or unmake admins, each taking effect on the user's next request; the owner cannot be disabled, lose admin or get a password from the app, so there is always an admin. The page is USER-8 (split on 2026-12-09) | done |
| USER-8 | users-page | in `local` mode, as admin, do what USER-1 offers on a Users page (in the menu for admins only): the list with role and enabled, create, disable and enable, reset password, make or unmake admin; no buttons that would change the owner. After AUTH-11 | done |
| USER-9 | sign-up-approval | in `local` mode, as admin, tell sign-ups waiting under `LOCAL_SIGNUP=approval` from users an admin disabled: a waiting state (enabling ends it, disabling never starts it, R69), "Waiting for approval" with Approve on the Users page, and a sign-in that says waiting rather than disabled. Also: the owner's start takes over an `ADMIN_EMAIL` held by a waiting sign-up (today anyone can sign up with an e-mail the owner later wants, and `OwnerSeed` then refuses to start; from the AUTH-10 review, 2026-12-12). Split from AUTH-10 on 2026-12-11 | done |
| USER-2 | search-history | see and repeat the past searches of the current profile | todo |
| USER-3 | profiles | (foundation) list, create, rename and delete their profiles through `/api/Profiles`, also in `none` mode (no password: separated for convenience, not protected). A user without profiles gets a first one ("Default") when their profiles are first read; the last profile cannot be deleted; the current profile is the oldest until USER-5. Table `profiles_profile`, the user by id only (decision 006). The screens are USER-7 | done |
| USER-7 | profiles-page | see the current profile in a dropdown in the top-right corner (left of the theme switch; on a phone the profile's initial) with a "Manage profiles" link, and on `/profiles` create, rename and delete profiles with the rules of USER-3 (split from USER-3 on 2026-12-09) | done |
| USER-5 | profile-switch | pick another profile from the top-right dropdown (all the user's profiles, the current one ticked); the current profile is remembered per browser in a cookie and checked on every request: a missing profile or one of another user falls back to the user's first profile | done |
| USER-6 | profile-defaults | set on `/profiles` the download kind (audio, video, merge), maximum height and preferred container of a profile; the format picker preselects a video and an audio format from them, still changeable. Named fields only, never free `yt-dlp` arguments (R4); cookies, rate limit, sleeps, retries, user agent, extractor args and timeouts stay install-wide (`.env`). The search pages' defaults are USER-10 (split on 2026-12-14) | done |
| USER-10 | search-defaults | set on `/profiles` what the search pages start with for this profile: video search's order and source filters, and the video list's sort (the playlist and channel pages have no source filters, R16). Split from USER-6 on 2026-12-14 | done |
| USER-4 | profile-handover | as admin, move one of their profiles to a member (e.g. after switching from `none` to `local`), with its theme, library and history | todo |

## M5: files (admin) and download

Admin-only access to everything in the download volume. Needs the admin role (M3, AUTH-1 at least; in `none` mode the Owner is admin). Night order, decided before the night run (2026-12-16): FILE-10, FILE-9, FILE-11, FILE-12, FILE-13, FILE-8; FILE-7 later.

| Id | Slice id | The user can ... | Status |
|---|---|---|---|
| FILE-1 | delete-files | as admin, delete files and folders from disk (huge or unwanted ones), after a confirmation (for now files only, open to everyone) | done |
| FILE-2 | disk-usage | as admin, see used and free space of the download volume (for now in the top bar, open to everyone) | done |
| FILE-3 | download-dir | download files to folder named exactly like yt videoId, rest of the structure the same (audio, video, merge). Title, description to md file, whole media manifest data in other file in main media (videoId) folder | done |
| FILE-4 | files-sort-filter | sorting, filtering by time, size, type | done |
| FILE-5 | clean-empty-folders | as admin, remove the folders left empty in the download volume; a video with no media left keeps only its top `<videoId>` folder with `description.md` and `manifest.json` | done |
| FILE-6 | download-timeout | download long videos to the end: today a download is killed after 10 minutes (about 1.2 GB at 2M), which can also damage the cookie file | done |
| FILE-7 | parallel-downloads | have a few downloads (default 2, configurable) run at once; first settle the shared cookie file, the same job queued twice, info files written together and the rate limit per process. Decided before the night run (2026-12-16): left out of the M5 night run (status `later`): the shared cookie file is still the owner's to settle. Already settled: the same selection (video and formats) queued again while it is still queued or running is refused with 409 "This download is already queued or running.", which the page shows; a finished one may be queued again | later |
| FILE-10 | admin-only-files | as admin only, delete files and remove empty folders: a user with the role `user` gets 403 and "Downloaded files" hides both buttons (needs AUTH-1; nothing changes in `none` mode, where the Owner is admin) | done |
| FILE-9 | files-by-video | as admin, switch on grouping of the file list by video id (off by default: the list as it is today), with the size of the whole `<videoId>` folder (for now on "Downloaded files", open to everyone). Decided before the night run (2026-12-16): the switch is saved per profile, off by default, and open to everyone: each user sets it on their own current profile (R46), like the profile defaults (USER-6: a Profiles migration), through `PUT api/Profiles/{id}/library-grouping` with `{ "byVideo": true }`, and reads it with the profile. The older `Title-[id]` folders are being removed by the owner: no special case for them; a group is a top-level folder under the downloads folder, files directly in the downloads folder go in an "Other files" group | done |
| FILE-11 | download-log-lines | (fix) follow a download in `docker compose logs -f api` line by line as `yt-dlp` prints it (progress, merge, warnings, errors), with the command logged when it starts. Today `DownloadService` passes `OsService.RunUnixCommandStreamingAsync` a callback that only appends each line to a `StringBuilder` and logs it all once, on success; stderr is never logged on success and stdout never on a failure. The download has never logged line by line: until 2026-12-12 (`3fdfa03`, FILE-6's fix) it used the buffered `RunUnixCommandWithResultAsync`. Log each line as it comes (`--newline`, progress lines thinned out), tagged with the job id; LOG-1 covers the rest of the logging. Before FILE-12, which reads the same lines. Decided before the night run (2026-12-16): progress lines are thinned to one per 10 percent of each file (the line that crosses the next 10%, and the 100% line); every other line (destination, merge, warnings, errors) is always logged. If `docker ps` shows the api container running (`reelnest-api`, or Visual Studio's `dockercompose...-api-1`), slice-new of FILE-11 or FILE-12 may run ONE short download there with `docker exec` (the owner allowed it for M5): a video under 2 minutes, its lowest formats, the arguments `DownloadService` builds plus `--newline`, output under `/tmp` in the container (never the downloads folder), left to end by itself (R21); save its stdout and stderr in `ReelNest.Api.Tests/Fixtures/download-output.txt` and `download-stderr.txt`. Without a running container, the examples follow `yt-dlp`'s documented `[download]` lines and an open manual check compares them with a real log | in progress |
| FILE-12 | download-progress | see each queued, running, finished or failed download on "Downloaded files", its progress (percent, speed, time left) updating live, and the file list refreshing when one finishes. Acquisition keeps the download jobs (state, progress, error) in memory, parsed from `yt-dlp`'s progress lines by a plain class tested on saved output, and serves them as `GET api/Downloads` and a server-sent `GET api/Downloads/stream` (the jobs, then each change, then `done` once nothing is queued or running); the page reads the stream through `SearchStream` from its `DownloadsListSession`, with the status in the bottom bar. Closes known gap "Download job status". Shape first: whose jobs a `local`-mode user sees. After FILE-11; FILE-7 and FILE-8 build on it. Decided before the night run (2026-12-16): every signed-in user sees every job, in every mode (files are shared, decision 003); a job carries no user. Finished and failed jobs stay in memory, the 50 most recent, until the API restarts. Split: this slice is the API only (jobs, progress parser, `GET api/Downloads`, `GET api/Downloads/stream`); the page part is FILE-13. If `docker ps` shows the api container running (`reelnest-api`, or Visual Studio's `dockercompose...-api-1`), slice-new of FILE-11 or FILE-12 may run ONE short download there with `docker exec` (the owner allowed it for M5): a video under 2 minutes, its lowest formats, the arguments `DownloadService` builds plus `--newline`, output under `/tmp` in the container (never the downloads folder), left to end by itself (R21); save its stdout and stderr in `ReelNest.Api.Tests/Fixtures/download-output.txt` and `download-stderr.txt`. Without a running container, the examples follow `yt-dlp`'s documented `[download]` lines and an open manual check compares them with a real log | todo |
| FILE-13 | download-progress-page | see each queued, running, finished or failed download on "Downloaded files" with its progress (percent, speed, time left) updating live, and the file list refreshing when one finishes: the page reads `GET api/Downloads/stream` (FILE-12) through `SearchStream` from its `DownloadsListSession`, with the status in the bottom bar. Closes known gap "Download job status" with FILE-12. Split from FILE-12 before the night run (2026-12-16); every user sees every job. After FILE-12 | todo |
| FILE-8 | clear-download-queue | clear the download queue with a button next to the disk space in the top bar: waiting downloads are dropped, only the one already downloading is left to finish. Decided before the night run (2026-12-16): admin only: `DELETE api/Downloads/queued` with `[Authorize(Roles = "admin")]`; a `user` gets 403 and sees no button. The button is disabled when nothing is waiting; a click asks "Drop N waiting downloads? The one downloading now finishes." (Drop / Cancel). Dropped jobs leave the job list, not shown as failed. After FILE-12 and FILE-13 | todo |

## M6: monitoring, telemetry

Logs first to the container console, later to a monitoring container beside the app (Prometheus or similar).

| Id | Slice id | The user can ... | Status |
|---|---|---|---|
| LOG-1 | add-logs | (foundation) have the backend log searches, downloads and `yt-dlp` failures through `ILogger` | todo |
| LOG-2 | logs-to-console | read those logs in the Docker / terminal console | todo |
| LOG-3 | logs-to-external | read logs and metrics in a separate monitoring container (Prometheus or other) | todo |

## M7: media library

See `decisions/004-personal-folders.md`. Every user sees all downloaded files and sorts and collects them in their own way. Personal folders belong to a profile and need profiles (USER-3).

Later discussion asks for two pages (Downloaded files, and Libraries with users' folders and playlists). Since INFRA-2 (2026-12-14) the stored files are the Storage module; a user's own library is another domain and goes to Profiles or Accounts (access rights), decided with these slices. Settle the open questions in decision 004 before LIB-1; the rows below are unchanged until then.

| Id | Slice id | The user can ... | Status |
|---|---|---|---|
| LIB-1 | library-page | find "Downloaded Files" under the name "Library", open to every user | todo |
| LIB-2 | personal-folders | create, rename and delete their own folders in a tree | todo |
| LIB-3 | sort-files | move files into their folders, browse them there and give them their own names | todo |

## M8: app functionalities

Features beyond the MVP, taken when they are worth it.

| Id | Slice id | The user can ... | MVP | Status |
|---|---|---|---|---|
| APP-1 | paste-mix-music | paste a mix (`RD...`) or a YouTube Music link and list it (check in the container first) | S10 | todo |

## M9: infrastructure and app setup

How the app is configured, built and run: compose files, `.env`, API settings. No new features for the user, fewer moving parts for whoever runs it. Also the code's structure (decision 006).

| Id | Slice id | The user can ... | Status |
|---|---|---|---|
| INFRA-1 | cors-from-env | set the API's allowed browser origins only through `appsettings.Development.json` (dev servers) and numbered `Cors__AllowedOrigins__N` lines in `.env`; production behind the proxy ships none. Drops `CorsOrigins`, `Cors:FrontOrigin` and `FRONT_ORIGIN`, and closes known gap 7 | todo |
| INFRA-2 | modules | (foundation, no change for the user) find the backend split into modules by context (Discovery, Acquisition, Storage) with shared `YtDlp` and `Host` parts, `YtService` and `StreamStorageController` split along them with unchanged routes, and architecture tests guarding the boundaries; `CLAUDE.md` and the context map in `domain.md` updated (decision 006). Any time: the new modules (Accounts, Profiles) follow decision 006 from the start | done |
| INFRA-3 | app-database | (foundation, no change for the user) have a SQLite database (a file in the `data` folder) with EF Core migrations applied on start: one `DbContext` per module with its table prefix (decision 006), a test setup on SQLite; `.env` can move the file with `DATA_DIR` as today | done |
| INFRA-4 | rename | find the app under its new name, ReelNest, in what they see and run: page title, top bar, home page, the user and dev docs, the database file (`reelnest.db`), the sign-in and profile cookies (`reelnest_session`, `reelnest_profile`), the compose project, services and images. An install keeps working through the update: its database is moved, the picked profile is kept, browser settings stay, and `docs/user/update.md` says what changes (a `local`-mode user signs in again). The new name is **ReelNest** (`reelnest` in lower case), chosen on 2026-12-14 instead of HomeReel, which other self-hosted video apps use; the GitHub repo is renamed by hand | done (manual checks wait in `docs/dev/manual-checks.md`) |
| INFRA-5 | rename-code | (no change for the user) find the code under the new name: the solution, projects, folders, namespaces and assembly now called `UDownload` / `UtubeRest` / `UtubeFront` / `UtubeRest.Tests`, the Dockerfiles and the container's paths (`/etc/udownload`, `40-udownload.sh`), the frontend's `UtubeApiService`, the OpenAPI title, Visual Studio files, `CLAUDE.md`, skills and live `.dev-flow` docs (archived slices keep the old names). After INFRA-4 | done |

Parked ideas: `../docs/dev/ideas.md`.
