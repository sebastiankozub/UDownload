# Roadmap

Five milestones are open (M2 reopened for U4). One slice at a time, in this order:
`video-search-page`, `ui-foundation`, `ui-video-search`, `search-errors`, `keep-results`, the rest of M1 top to bottom, then `ui-other-pages`, then `ui-responsive`, then M5, then M3, then M4 (`files-page` may go any time).

## M1: advanced search

See `mvp/mvp.md`, section 3.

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
| 8b | paste-channel-forms | paste a channel as `@handle`, `/c/` or `/user/` (resolved safely to a channel id, R17), or any channel tab | S10 | in progress |
| 8c | paste-mix-music | paste a mix (`RD...`) or a YouTube Music link and list it (check in the container first) | S10 | todo |

## M2: better look

Angular Material with switchable dark and light themes, see `decisions/002-ui-look.md`.

| # | Slice id | The user can ... | Status |
|---|---|---|---|
| U1 | ui-foundation | use the app with a top bar (menu, dark/light switch), a bottom bar and a right side box, in Material style | done |
| U2 | ui-video-search | read video search easily: tidy filters, nicer results | done |
| U3 | ui-other-pages | get the same look on format picker, downloads, player, and the playlist and channel pages where needed | done |
| U4 | ui-responsive | use every page comfortably in a tablet and a phone browser | todo |

## M3: accounts and history

See `decisions/003-accounts.md`. Saving history needs accounts first.

| # | Slice id | The user can ... | Status |
|---|---|---|---|
| A1 | sign-in | sign in and out; nothing works without signing in | todo |
| A2 | user-admin | as admin, create, disable and reset user accounts | todo |
| A3 | search-history | see and repeat their own past searches | todo |

## M4: files

See `decisions/004-personal-folders.md`. Personal folders need accounts (M3).

| # | Slice id | The user can ... | Status |
|---|---|---|---|
| F-1 | files-page | find "Downloaded Files" under the name "Files" | todo |
| F-2 | personal-folders | create, rename and delete their own folders in a tree | todo |
| F-3 | sort-files | move files into their folders, browse them there and give them their own names | todo |

## M5: monitoring

Logs first to the container console, later to a monitoring container beside the app (Prometheus or similar).

| # | Slice id | The user can ... | Status |
|---|---|---|---|
| L1 | add-logs | (foundation) have the backend log searches, downloads and `yt-dlp` failures through `ILogger` | todo |
| L2 | logs-to-console | read those logs in the Docker / terminal console | todo |
| L3 | logs-to-external | read logs and metrics in a separate monitoring container (Prometheus or other) | todo |

Parked ideas: `../docs/IDEAS.md`.
