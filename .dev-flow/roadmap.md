# Roadmap

The MVP (M1) is done. One slice at a time: `ui-responsive` and `more-themes`, then M6, then M3 and M4, then `theme-admin` and `user-theme`, then M5, then M7. M8 slices may go between any two slices.

Slice ids are the area and a number (`UI-4`, `AUTH-1`); numbers are never reused.

Finished milestones and slices: `archive/roadmap-done.md`.

Not yet confirmed by hand from the MVP (`deploy-docs`, examples 3-8): following `docs/INSTALL.md` on Windows and Linux, and updating.

## M2: UI updates

Angular Material with switchable dark and light themes, then more themes managed by the admin and chosen by each user, see `decisions/002-ui-look.md`. UI-6 and UI-7 need the admin role and users (M3).

| Id | Slice id | The user can ... | Status |
|---|---|---|---|
| UI-4 | ui-responsive | use every page comfortably in a tablet and a phone browser | in progress |
| UI-5 | more-themes | pick one of several colour themes (each with a dark and a light variant) from the top bar | todo |
| UI-6 | theme-admin | as admin, enable and disable themes, set the default theme for everyone, and add an own theme from a few colours | todo |
| UI-7 | user-theme | choose their own theme among the enabled ones, remembered in their account (per browser in `none` mode) | todo |

## M3: authentication

Who gets in: the three auth modes and signing in.

See `decisions/003-accounts.md`. Three auth modes, picked in `.env` when running `docker compose`:

- `none`: personal use, no sign-in (today's behaviour); the single user is the admin.
- `local`: simple user profiles with passwords for a family; an admin manages the members.
- `oidc`: an external provider (Keycloak or any OIDC one) configured in `.env`; for a homelab without one, a Keycloak service can be started from the same compose file.

| Id | Slice id | The user can ... | Status |
|---|---|---|---|
| AUTH-1 | auth-mode | (foundation) choose the auth mode in `.env`; `none` keeps everything open and treats the single user as admin - no login | todo |
| AUTH-2 | local-sign-in | in `local` mode, sign in and out with a e-mail and password; the first admin comes from `.env` on first start | todo |
| AUTH-3 | oidc-sign-in | in `oidc` mode, sign in through the provider set in `.env` (authority, client id, secret); `admin` comes from a provider role | todo |
| AUTH-4 | bundled-keycloak | start a ready Keycloak (realm import, admin user from `.env`) with the app through a compose profile, when the homelab has no provider | todo |

## M4: user profile

What a signed-in user can do, whatever the mode. Needs M3 (`family-admin` needs `local-sign-in`). Two kinds of user (`decisions/003-accounts.md`):

- **admin**: everything a member can, plus managing members (`local` mode; in `oidc` the provider does it), themes (UI-6) and files (M5). Cannot see other users' search history.
- **member**: searches, downloads and plays the shared files, and has an own search history, theme (UI-7) and folders (M7).

| Id | Slice id | The user can ... | Status |
|---|---|---|---|
| USER-1 | family-admin | in `local` mode, as admin, create, disable and reset the passwords of family members | todo |
| USER-2 | search-history | see and repeat their own past searches | todo |

## M5: files (admin) and download

Admin-only access to everything in the download volume. Needs the admin role (M3, AUTH-1 at least; in `none` mode the single user is admin).

| Id | Slice id | The user can ... | Status |
|---|---|---|---|
| FILE-1 | delete-files | as admin, delete files and folders from disk (huge or unwanted ones), after a confirmation (for now files only, open to everyone) | done |
| FILE-2 | disk-usage | as admin, see used and free space of the download volume (for now in the top bar, open to everyone) | done |
| FILE-3 | download-dir | download files to folder named exactly like yt videoId, rest of the structure the same (audio, video, merge). Title, description to md file, whole media manifest data in other file in main media (videoId) folder | done |
| FILE-4 | files-sort-filter | sorting, filtering by time, size, type | todo |
| FILE-5 | clean-empty-folders | as admin, remove the folders left empty in the download volume; a video with no media left keeps only its top `<videoId>` folder with `description.md` and `manifest.json` | todo |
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

See `decisions/004-personal-folders.md`. Every user sees all downloaded files and sorts and collects them in their own way. Personal folders need accounts (M3).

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

Parked ideas: `../docs/IDEAS.md`.
