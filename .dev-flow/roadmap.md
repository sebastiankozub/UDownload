# Roadmap

The MVP (M1) is done. One slice at a time: `ui-responsive` and `more-themes`, then M6, then INFRA-2 `modules` (before AUTH-5, decision 006), then M3 and M4, then `theme-admin` and `user-theme`, then M5, then M7. M8 and M9 slices may go between any two slices.

Slice ids are the area and a number (`UI-4`, `AUTH-1`); numbers are never reused.

Finished milestones and slices: `archive/roadmap-done.md`.

Not yet confirmed by hand from the MVP (`deploy-docs`, examples 3-8): following `docs/INSTALL.md` on Windows and Linux, and updating.

## M2: UI updates

Angular Material with switchable dark and light themes, then more themes managed by the admin and chosen per profile, see `decisions/002-ui-look.md`. UI-6 needs the admin role (M3), UI-7 needs profiles (USER-3).

| Id | Slice id | The user can ... | Status |
|---|---|---|---|
| UI-4 | ui-responsive | use every page comfortably in a tablet and a phone browser | done |
| UI-5 | more-themes | pick one of several colour themes (each with a dark and a light variant) from the top bar | next |
| UI-6 | theme-admin | as admin, enable and disable themes, set the default theme for everyone, and add an own theme from a few colours | todo |
| UI-7 | user-theme | choose a theme per profile among the enabled ones (decision 005) | todo |

## M3: authentication

Who gets in: the three auth modes and signing in. Data is owned by a user (`app_user`), never by a sign-in: each mode only adds a login (`none`/`local`/`oidc` + key) to a user, so changing the mode keeps every user's profiles and data. AUTH-5 comes first.

See `decisions/003-accounts.md`. Three auth modes, picked in `.env` when running `docker compose`:

- `none`: personal use, no sign-in (today's behaviour); the Owner is the admin and may have several profiles.
- `local`: simple accounts with passwords for a family; an admin manages the members.
- `oidc`: an external provider (Keycloak or any OIDC one) configured in `.env`; for a homelab without one, a Keycloak service can be started from the same compose file.

| Id | Slice id | The user can ... | Status |
|---|---|---|---|
| AUTH-1 | auth-mode | (foundation) choose the auth mode in `.env`; `none` keeps everything open with the Owner (AUTH-5) as admin - no sign-in: a `none` authentication scheme makes every request the Owner, so the rest of the code is the same in every mode (decision 003) | todo |
| AUTH-2 | local-sign-in | in `local` mode, sign in and out with a e-mail and password; the first admin comes from `.env` on first start | todo |
| AUTH-3 | oidc-sign-in | in `oidc` mode, sign in through the provider set in `.env` (authority, client id, secret); `admin` comes from a provider role | todo |
| AUTH-4 | bundled-keycloak | start a ready Keycloak (realm import, admin user from `.env`) with the app through the `keycloak` compose profile, on the app's PostgreSQL server in its own database, when the homelab has no provider | todo |
| AUTH-5 | user-store | (foundation) pick SQLite (default) or PostgreSQL in `.env` (`DB_PROVIDER`, `COMPOSE_PROFILES=postgres`) and get a database with users and their logins; the API refuses a mismatch; in `none` mode an implicit admin user "Owner" with the login `(none, owner)` is created on first start | todo |
| AUTH-6 | none-to-local | switch from `none` to `local` in `.env` and sign in as the admin from `.env`, who is the former Owner with all their profiles and data | todo |
| AUTH-7 | none-to-oidc | switch from `none` to `oidc`; the first sign-in matching `ADMIN_EMAIL` (or the admin role) takes over the Owner with all their profiles and data | todo |
| AUTH-8 | local-to-oidc | move from `local` to `oidc` keeping every member, their profiles and data: first copy a SQLite database to PostgreSQL (`oidc` needs it); then a one-time `migrate-to-keycloak` command copies the Identity users (email, enabled, roles, PBKDF2 password hashes) into Keycloak through its admin API and adds an `(oidc, id)` login to each user; a member whose hash cannot be moved sets a new password once. Other providers: link by verified email. Spike first: Keycloak accepts the Identity hashes | todo |

## M4: user profile

What a user can do, whatever the mode. Needs M3 (`profiles` needs `user-store`, `family-admin` needs `local-sign-in`). A user has one or more profiles (`decisions/005-users-profiles.md`); theme (UI-7), media library (M7) and search history belong to a profile. USER-3 comes first. Two kinds of user (`decisions/003-accounts.md`):

- **admin**: everything a member can, plus managing members (`local` mode; in `oidc` the provider does it), themes (UI-6) and files (M5). Cannot see other users' search history.
- **member**: searches, downloads and plays the shared files, and has their own profiles, each with a search history, theme (UI-7) and folders (M7).

| Id | Slice id | The user can ... | Status |
|---|---|---|---|
| USER-1 | family-admin | in `local` mode, as admin, create, disable and reset the passwords of family members | todo |
| USER-2 | search-history | see and repeat the past searches of the current profile | todo |
| USER-3 | profiles | (foundation) create, rename and delete profiles and pick one in a profile picker, also in `none` mode (no password: separated for convenience, not protected); the current profile is remembered per browser | todo |
| USER-4 | profile-handover | as admin, move one of their profiles to a member (e.g. after `none-to-local`), with its theme, library and history | todo |

## M5: files (admin) and download

Admin-only access to everything in the download volume. Needs the admin role (M3, AUTH-1 at least; in `none` mode the Owner is admin).

| Id | Slice id | The user can ... | Status |
|---|---|---|---|
| FILE-1 | delete-files | as admin, delete files and folders from disk (huge or unwanted ones), after a confirmation (for now files only, open to everyone) | done |
| FILE-2 | disk-usage | as admin, see used and free space of the download volume (for now in the top bar, open to everyone) | done |
| FILE-3 | download-dir | download files to folder named exactly like yt videoId, rest of the structure the same (audio, video, merge). Title, description to md file, whole media manifest data in other file in main media (videoId) folder | done |
| FILE-4 | files-sort-filter | sorting, filtering by time, size, type | done |
| FILE-5 | clean-empty-folders | as admin, remove the folders left empty in the download volume; a video with no media left keeps only its top `<videoId>` folder with `description.md` and `manifest.json` | done |
| FILE-6 | download-timeout | download long videos to the end: today a download is killed after 10 minutes (about 1.2 GB at 2M), which can also damage the cookie file | todo |
| FILE-7 | parallel-downloads | have a few downloads (default 2, configurable) run at once; first settle the shared cookie file, the same job queued twice, info files written together and the rate limit per process | todo |
| FILE-8 | clear-download-queue | clear the download queue with a button next to the disk space in the top bar: waiting downloads are dropped, only the one already downloading is left to finish | todo |
| FILE-9 | files-by-video | as admin, switch on grouping of the file list by video id (off by default: the list as it is today), with the size of the whole `<videoId>` folder (for now on "Downloaded files", open to everyone) | todo |

## M6: monitoring, telemetry

Logs first to the container console, later to a monitoring container beside the app (Prometheus or similar).

| Id | Slice id | The user can ... | Status |
|---|---|---|---|
| LOG-1 | add-logs | (foundation) have the backend log searches, downloads and `yt-dlp` failures through `ILogger` | todo |
| LOG-2 | logs-to-console | read those logs in the Docker / terminal console | todo |
| LOG-3 | logs-to-external | read logs and metrics in a separate monitoring container (Prometheus or other) | todo |

## M7: media library

See `decisions/004-personal-folders.md`. Every user sees all downloaded files and sorts and collects them in their own way. Personal folders belong to a profile and need profiles (USER-3).

Later discussion asks for two pages (Downloaded files, and Libraries with users' folders and playlists). Settle the open questions in decision 004 before LIB-1; the rows below are unchanged until then.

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
| INFRA-2 | modules | (foundation, no change for the user) find the backend split into modules by context (Discovery, Acquisition, Library) with shared `YtDlp` and `Host` parts, `YtService` and `StreamStorageController` split along them with unchanged routes, and architecture tests guarding the boundaries; `CLAUDE.md` and the context map in `domain.md` updated (decision 006). Before AUTH-5 | todo |

Parked ideas: `../docs/IDEAS.md`.
