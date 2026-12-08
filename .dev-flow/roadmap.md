# Roadmap

Seven milestones are open (M2 reopened for U4). One slice at a time, in this order:
`video-search-page`, `ui-foundation`, `ui-video-search`, `search-errors`, `keep-results`, the rest of M1 top to bottom (deployment D1-D4 next), then `ui-responsive`, `more-themes`, then M5, then M3, then `theme-admin` and `user-theme`, then M4, then M6. M7 slices may go between any two slices.

## M1: MVP (advanced search, one-command deployment)

See `mvp/mvp.md`, sections 3 and 3a.

| # | Slice id | The user can ... | MVP | Status |
|---|---|---|---|---|
| 0 | test-harness | (foundation) run `dotnet test` with a first test on saved `yt-dlp` JSON | - | done |
| 1 | flat-search | get results in seconds, up to 600 appearing as they arrive, with date, live badge and description | S1, S2, S6, S12 | done |
| 2 | local-filters | filter by duration, views, title and sort the results | S3, S4 | done |
| 2a | fix-manifest-formats | (bug) pick and download formats again: the manifest page lists no audio or video streams | F2, F3 | done |
| 3 | source-filters | filter by upload period, length, features; order by views | S3, S9 | done |
| 4 | video-search-page | use today's search as the "Video search" page (see `decisions/001-search-pages.md`) | - | done |
| 4a | search-errors | see when a search failed, timed out or was rejected, instead of an empty or "Done" list (gaps in `docs/IDEAS.md`) | - | done |
| 4b | keep-results | switch pages or open a video and come back without losing results; moves the video list into a plain class the playlist and channel panels reuse | - | done |
| 5 | playlist-search | search playlists and see a playlist's videos beside the results | S7 | done |
| 6 | channel-search | search channels and see a channel's videos beside the results | S7 | done |
| 7 | search-in-channel | search inside the opened channel | S8 | done |
| 8 | paste-url | on a page of its own ("Paste URL"), paste a YouTube search, playlist or `/channel/UC...` link and list its videos | S10 | done |
| 8a | paste-video | paste a video, Short, live or `youtu.be` link and open that video (details, formats) | S10 | done |
| 8b | paste-channel-forms | paste a channel as `@handle`, `/c/` or `/user/` (resolved safely to a channel id, R17), or any channel tab | S10 | done |
| D1 | front-container | open the frontend from its own container (nginx serving the Angular build), with the API address taken from configuration instead of hardcoded | D1 | done |
| D2 | config-folder | keep every setting in a `.env` file (ports, host folders for downloads, cookies, config and data, `yt-dlp` options); missing folders and default config files are created on first start | D2 | in progress |
| D3 | one-command-deploy | start the whole app on a homelab server or a local machine with one `docker compose up -d`, frontend and API under one origin behind a small reverse proxy, HTTP or HTTPS | D3 | todo |
| D4 | deploy-docs | follow step-by-step instructions: copy `.env.example`, what each setting does, where to put cookies, how to update `yt-dlp` | D4 | todo |

## M2: better look

Angular Material with switchable dark and light themes, then more themes managed by the admin and chosen by each user, see `decisions/002-ui-look.md`. U6 and U7 need the admin role and users (M3).

| # | Slice id | The user can ... | Status |
|---|---|---|---|
| U1 | ui-foundation | use the app with a top bar (menu, dark/light switch), a bottom bar and a right side box, in Material style | done |
| U2 | ui-video-search | read video search easily: tidy filters, nicer results | done |
| U3 | ui-other-pages | get the same look on format picker, downloads, player, and the playlist and channel pages where needed | done |
| U4 | ui-responsive | use every page comfortably in a tablet and a phone browser | todo |
| U5 | more-themes | pick one of several colour themes (each with a dark and a light variant) from the top bar | todo |
| U6 | theme-admin | as admin, enable and disable themes, set the default theme for everyone, and add an own theme from a few colours | todo |
| U7 | user-theme | choose their own theme among the enabled ones, remembered in their account (per browser in `none` mode) | todo |

## M3: accounts and history

See `decisions/003-accounts.md`. Three auth modes, picked in `.env` when running `docker compose`:

- `none`: personal use, no sign-in (today's behaviour); the single user is the admin.
- `local`: simple user profiles with passwords for a family; an admin manages the members.
- `oidc`: an external provider (Keycloak or any OIDC one) configured in `.env`; for a homelab without one, a Keycloak service can be started from the same compose file.

| # | Slice id | The user can ... | Status |
|---|---|---|---|
| A1 | auth-mode | (foundation) choose the auth mode in `.env`; `none` keeps everything open and treats the user as admin | todo |
| A2 | local-sign-in | in `local` mode, sign in and out with a user name and password; the first admin comes from `.env` on first start | todo |
| A3 | family-admin | in `local` mode, as admin, create, disable and reset the passwords of family members | todo |
| A4 | oidc-sign-in | in `oidc` mode, sign in through the provider set in `.env` (authority, client id, secret); `admin` comes from a provider role | todo |
| A5 | bundled-keycloak | start a ready Keycloak (realm import, admin user from `.env`) with the app through a compose profile, when the homelab has no provider | todo |
| A6 | search-history | see and repeat their own past searches | todo |

## M4: files (admin)

Admin-only access to everything in the download volume. Needs the admin role (M3, A1 at least; in `none` mode the single user is admin).

| # | Slice id | The user can ... | Status |
|---|---|---|---|
| FA1 | volume-browser | as admin, browse the whole download volume as a tree, with sizes, sorted by size | todo |
| FA2 | delete-files | as admin, delete files and folders from disk (huge or unwanted ones), after a confirmation | todo |
| FA3 | disk-usage | as admin, see used and free space of the download volume | todo |

## M5: monitoring

Logs first to the container console, later to a monitoring container beside the app (Prometheus or similar).

| # | Slice id | The user can ... | Status |
|---|---|---|---|
| L1 | add-logs | (foundation) have the backend log searches, downloads and `yt-dlp` failures through `ILogger` | todo |
| L2 | logs-to-console | read those logs in the Docker / terminal console | todo |
| L3 | logs-to-external | read logs and metrics in a separate monitoring container (Prometheus or other) | todo |

## M6: media library

See `decisions/004-personal-folders.md`. Every user sees all downloaded files and sorts and collects them in their own way. Personal folders need accounts (M3).

| # | Slice id | The user can ... | Status |
|---|---|---|---|
| ML1 | library-page | find "Downloaded Files" under the name "Library", open to every user | todo |
| ML2 | personal-folders | create, rename and delete their own folders in a tree | todo |
| ML3 | sort-files | move files into their folders, browse them there and give them their own names | todo |

## M7: app functionalities

Features beyond the MVP, taken when they are worth it.

| # | Slice id | The user can ... | MVP | Status |
|---|---|---|---|---|
| 8c | paste-mix-music | paste a mix (`RD...`) or a YouTube Music link and list it (check in the container first) | S10 | todo |

Parked ideas: `../docs/IDEAS.md`.
