# UDownload MVP

Self-hosted YouTube helper for a homelab: search, pick formats, download, browse and play from your own server.
Experimental / educational use only.

**Current priority: bring as much of `yt-dlp`'s search capability as possible into our search (backend + frontend).**

## 1. What exists today

| # | Capability | Backend | Frontend |
|---|---|---|---|
| F1 | Live search | `GET /api/Search/stream?q&count` (SSE), `GET /api/Search?q&count` | `/search` |
| F2 | Format picker | `GET /api/Search/fetchmanifest/{videoId}` | `/manifest/:videoId` |
| F3 | Download video and/or audio, merge | `POST /api/StreamStorage/Import`, background queue | `/manifest/:videoId` |
| F4 | Library | `GET /api/StreamStorage/files` | `/downloads` |
| F5 | Player with seeking | `GET /api/StreamStorage/stream?path` | `/video-display` |
| F6 | YouTube cookies | `YtDlp` options, `cookies/youtube.txt` | - |

### Search as it is now

- Command: `yt-dlp --js-runtime node [--cookies ...] --flat-playlist --lazy-playlist --extractor-args youtubetab:approximate_date --dump-json "ytsearch{count}:{query}"` (`SearchCommand.Build`). With a source filter or order, the last argument becomes `--playlist-end {count}` and `https://www.youtube.com/results?search_query=...&sp=...`.
- Inputs: phrase, result count (at most 10000) and local filters: duration range, minimum views, title (text or `/regex/`). A filtered search can show fewer than asked. YouTube-side filters: upload period, length, features, order by views (`SourceFilter`).
- Sorting in the browser by views, date, duration or title; relevance is the arrival order.
- Videos only, each listed once. Details of one video are extracted when it is opened.
- Result columns: thumbnail, title with live badge and description, channel with verified mark, duration, views, approximate date, id.

## 2. What yt-dlp search can really do

Verified on 2026-12-07 in the backend image, `yt-dlp 2026.12.06`, without cookies.
YouTube changes often: re-check when something stops working.

### Works

| Capability | How | Notes |
|---|---|---|
| Fast result list | `--flat-playlist` | about 1.5 s for 5-20 results; no cookies needed in the test (full extraction was refused without them) |
| Results as they arrive | `--flat-playlist --lazy-playlist` | 200 results: first after 1.4 s, all after 7.4 s, in batches of 20-40 (one YouTube page each). Without `--lazy-playlist` all 200 came at once after 6.2 s. Measured 2026-12-07. |
| Fields in flat mode | `--dump-json` | id, title, duration, view_count, channel, channel_url, channel_is_verified, description, live_status, thumbnails |
| Approximate upload date | `--extractor-args youtubetab:approximate_date` | rounded ("2 years ago"); missing for some entries |
| Filter by duration, views, title | `--match-filters` | regex with `~=` |
| Paging / slicing | `ytsearch{N}:` with `-I from:to` | |
| Uploaded this week / this year | search URL with `sp=` | YouTube-side filter |
| Duration under 4 min / over 20 min | `sp=` | |
| Live now, 4K | `sp=` | live entries have no duration or views |
| Result type: channel, playlist | `sp=` | entries have `ie_key=YoutubeTab` |
| Sort by view count | `sp=CAM%3D` | roughly sorted, not strict |
| Sort and filter combined | `sp=CAMSAggF` (views + this year) | |
| Search inside a channel | `https://www.youtube.com/@name/search?query=...` | may include playlists |
| YouTube Music search | `https://music.youtube.com/search?q=...` | mixed videos, artists, playlists; the latter two came back without titles |

### Does not work

| Capability | Result of the test | Consequence |
|---|---|---|
| `ytsearchdate:` | `Unsupported url scheme` | do not use |
| `--dateafter`, `--datebefore`, `--match-filters upload_date` in flat mode | old videos still pass | filter dates in our backend, or use the `sp=` upload filter |
| Sort by upload date (`sp=CAI%3D`) | results not in date order | sort in our app on the approximate date |
| Sort by rating (`sp=CAE%3D`) | no visible rating order, no rating field in flat mode | drop |

### Not verified yet

`sp=` value of the movie type; `like_count` filters (needs full extraction); search with cookies in flat mode.

## 3. Search MVP: requirements

### Must have

| id | Requirement |
|---|---|
| S1 | Search uses flat mode; full extraction happens only when a video is opened (F2 already does that). |
| S12 | Results keep appearing while the search runs (SSE stream, `--lazy-playlist`), up to 10000 per search. Full extraction needed about 3 s per result, so 200 results never finished within the 240 s limit. |
| S2 | Results show thumbnail, title, channel (with verified mark), duration, views, approximate date, live badge, short description. |
| S3 | Filters: upload period, duration range, minimum views, title contains / regex. |
| S4 | Sorting: relevance (YouTube order), views, date, duration, title. Column sorting happens in the browser on received results. |
| S6 | Non-video entries (Mix, playlist, channel) are hidden unless that type was asked for. |

### Should have

| id | Requirement |
|---|---|
| S7 | Separate search pages for videos, playlists and channels; clicking a playlist or channel lists its videos on the right side of the screen ([decision 001](../decisions/001-search-pages.md)). |
| S8 | Search inside a channel. |
| S9 | Features: live, 4K (HD, subtitles after verification). |
| S10 | A page of its own ("Paste URL" in the menu): paste any YouTube link and list what it points to: search results, playlist, mix, channel (`/channel/`, `@handle`, `/c/`, `/user/`, any tab), single video, Short, live, `youtu.be`, YouTube Music. Mixes and YouTube Music moved out of the MVP (roadmap M7, `paste-mix-music`). |

### Later

YouTube Music search, saved searches, hiding already downloaded videos.

## 3a. Deployment MVP: requirements (added 2026-12-08)

The app is installed on a homelab server or a local machine with one command, without editing code.

| id | Requirement |
|---|---|
| D1 | The frontend runs in its own container; the API address comes from configuration, not from code. |
| D2 | Everything configurable is set in a `.env` file: ports, host folders for downloads, cookies, configuration and data, `yt-dlp` options (and later the auth mode, M3). Missing folders and default configuration files are created on first start. |
| D3 | `docker compose up -d` starts the whole app; frontend and API share one origin behind a reverse proxy; HTTP or HTTPS. |
| D4 | Instructions: `.env.example` with every setting explained, where cookies go, how to update `yt-dlp`. |

## 4. Design

### API

Extend the existing endpoints, keeping `q` and `count` working:

```
GET /api/Search/stream?q=&count=
    &type=video|playlist|channel
    &uploaded=hour|today|week|month|year
    &length=short|medium|long
    &features=live,hd,subtitles,4k
    &order=relevance|views
    &minDuration=&maxDuration=&minViews=&title=
    &channel=
```

- `type`, `uploaded`, `length`, `features`, `order` are applied by YouTube: the backend turns them into the `sp=` value of a results URL. With none of them set, keep `ytsearch{N}:`.
- `minDuration`, `maxDuration`, `minViews`, `title` are applied by the backend on the parsed results (one place, testable, no user text inside a yt-dlp filter expression). With filters active a search can return fewer than `count` hits.

`SearchResult` gains: `thumbnail` (picked from `thumbnails`, flat mode has no `thumbnail` field), `uploadDate`, `dateIsApproximate`, `liveStatus`, `channelUrl`, `channelVerified`, `description`, `type`.

### Rules

- All of it lives in `YtService`; controllers only validate.
- Accept only known enum values; quote everything else with `YtService.ShellQuote`.
- Pasted URLs: allow only `youtube.com` / `music.youtube.com` over https, otherwise yt-dlp becomes a fetch-anything proxy.
- `count` is capped at 10000 (`SearchCommand.MaxCount`).
- Keep the streaming endpoint (`Search/stream`) as the main one, and run `yt-dlp` with `--flat-playlist --lazy-playlist` so lines reach the stream as YouTube pages arrive.

## 5. Delivery

Slices and their order: [roadmap.md](../roadmap.md). How we work: [dev-flow](../README.md).

### Done when

- 20 results arrive in a few seconds; with 10000 requested, the first ones show up within about 2 s and the rest keep coming.
- Each filter visibly changes the result set and combinations work.
- A fresh clone plus a filled-in `.env` runs with `docker compose up -d` on a machine with only Docker installed.
- Unit tests cover the `sp=` builder, result parsing from saved flat-mode JSON, and local filters (the repo has no backend tests yet: slice `test-harness` adds the test project).

## 6. Out of scope for this MVP

Authentication (roadmap M3), download job status, file administration and media library (M4, M6): see [roadmap.md](../roadmap.md) and [IDEAS.md](../../docs/IDEAS.md). Homelab deployment moved into the MVP (section 3a).
