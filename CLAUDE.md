# CLAUDE.md

Project instructions for UDownload: purpose, conventions, paths, endpoints, screens, build and run. Keep this file current when endpoints or screens change; it is the single place for project instructions.

## Project purpose

UDownload is a YouTube helper application (experimental / educational use only):

- **`UtubeRest`**: ASP.NET Core 8 backend API, runs in a Linux container (needs `yt-dlp`, `ffmpeg`, Node.js for the JS challenge).
- **`UtubeFront`**: Angular 19 frontend (NgModule-based, not standalone).
- **`UtubeFunctionApp`** and **`NewFunctionAppCsproj`**: experimental / legacy Azure Functions projects, not the main product path. Don't change them unless asked.

The intended MVP is:

1. Search YouTube videos.
2. Inspect downloadable media options (formats).
3. Download chosen video and/or audio (or merge them) with `yt-dlp`.
4. Store downloaded files in the mounted download volume.
5. List downloaded files from that volume.
6. Play video or audio from the backend through the frontend.

For a quick project-aware status summary before coding, use the `project-status` skill (`.claude/skills/project-status/SKILL.md`).

## Technical direction

- **Use `yt-dlp` for YouTube integration.** `YoutubeExplode` is legacy: don't add new flows on it (only `ViewModel/AvManifest.cs` still references it).
- Put new `yt-dlp` functionality in `YtService` (`UtubeRest/Service/YtService.cs`), not as shell commands in controllers. Shell execution goes through `OsService`.
- `yt-dlp` reference material in `docs/`:
  - `docs/yt-dlp-commands.md`: tried-out commands and notes on search, filtering, sorting and downloads,
  - `docs/yt-dlp-help.txt`: `yt-dlp --help` output,
  - `docs/yt-dlp-README.md`: copy of the upstream README (large, search it, don't read it whole).
- Work follows `.dev-flow/README.md` (slices, TDD, light DDD). Read `.dev-flow/roadmap.md`, `domain.md` and `lessons.md` before changing code; the MVP and current priority (advanced search) are in `.dev-flow/mvp/mvp.md`.
- Other known gaps and ideas are in `docs/IDEAS.md`; read both before proposing new features.
- `yt-dlp` options (cookies, user agent, rate limit, retries) come from the `YtDlp` section of `appsettings.json` (`YtDlpOptions`).
- `yt-dlp` needs a JS runtime (Node.js, installed in the Dockerfile) to solve YouTube's JS challenge; downloads fail without it.
- `yt-dlp` must be recent: when searches return nothing and logs show "Signature solving failed" / "n challenge solving failed" / "Only images are available", rebuild the image (the Dockerfile reinstalls `yt-dlp` whenever a new release is out). "Sign in to confirm you're not a bot" means the cookies expired instead.

## Paths (container vs host)

The backend assumes Linux container paths, hardcoded in `YtService`, `StreamStorageController` and `ValuesController`:

| Container path | Host path (repo root) | Purpose |
|---|---|---|
| `/home/app/downloads` | `download\` | downloaded media (must be mounted **read-write**) |
| `/home/app/cookies/youtube.txt` | `cookies\youtube.txt` | browser-exported cookies (Netscape format); must be mounted **read-write**, `yt-dlp` saves refreshed cookies back and fails on a read-only mount |

Downloads through the selected-stream flow land in:
`download\<title> [<videoId>]\<merge|video|audio>\<quality label>\<title>.[<id>].<ext>`.
The older `Values` endpoints write flat files to `download\` directly.

Both `download/*` and `cookies/*.txt` are gitignored. Never commit media or cookies.

Docker volume notes for Visual Studio: `docs/DOCKER_VOLUME_PATHS.md`, `docs/TROUBLESHOOTING_VOLUME_MOUNT.md`, `docs/VISUAL_STUDIO_DOCKER_SETUP.md`.

## Authentication / YouTube access

Export cookies from a browser logged into YouTube, in Netscape cookies.txt format, to `cookies\youtube.txt`. `YtService` adds `--cookies <path>` when `YtDlp:UseCookies` is true and the file exists. See `docs/COOKIES_SETUP.md`.

## Backend endpoints

### Product flow (used by the frontend)

- `GET /api/Search?q=...&count=...`: flat `yt-dlp` search, returns videos (`id`, `title`, channel, duration, views, thumbnail, approximate `uploadDate`, `liveStatus`, description; see `ViewModel/SearchResult.cs`), at most 10000.
- `GET /api/Search/stream?q=...&count=...`: same search as Server-Sent Events (one `data:` per result, then `event: done`). A search that ends early sends `event: failed` with `{ kind, message }` instead of `done` (kinds `cookies`, `outdated`, `timeout`, `failed`, and `rejected` for a missing `q` or a bad filter, which the stream sends instead of 400 because `EventSource` can't read an error body; `Service/SearchFailure.cs`). Plain `GET /api/Search` answers 502 with the message instead. A search runs at most `YtDlp:SearchTimeoutSeconds` (default 600).
  Both take optional local filters `minDuration`, `maxDuration` (seconds), `minViews`, `title` (text, or `/regex/`); an invalid one gives 400 (a `rejected` failure on the stream; `Service/SearchFilter.cs`).
  Both take `type` (`video`, the default, `playlist` or `channel`). A playlist search returns playlists (`id`, `title`, channel, thumbnail; `ViewModel/PlaylistResult.cs`), a channel search channels (`id`, `title` = name, `handle`, `followers`, `verified`, description, avatar `thumbnail`; `ViewModel/ChannelResult.cs`); both take only `q`, `count` and `title` (matched against the name); any other filter, or an unknown type, is rejected (`Service/SearchKind.cs`).
  Both also take source filters applied by YouTube: `uploaded` (`hour|today|week|month|year`), `length` (`short|medium|long`), `features` (comma list of `live,hd,subtitles,4k`) and `order` (`relevance|views`); an unknown value, or `live` with a length, `minDuration` or `maxDuration`, is rejected the same way (`Service/SourceFilter.cs`).
- `GET /api/Search/playlist/stream?id=...&count=...`: the videos of one playlist as Server-Sent Events, same shape and failures as `Search/stream`; `done` carries `{ playlistCount }`. Only a playlist id is taken (letters, digits, `-`, `_`), never a URL (`Service/PlaylistCommand.cs`).
- `GET /api/Search/channel/stream?id=...&count=...&q=...`: the videos tab of one channel (no Shorts, live or playlists) as Server-Sent Events, same shape and failures as `Search/stream`; `done` carries `complete` (YouTube gives no total). With a non-blank `q` it lists YouTube's search inside that channel instead (may include live streams; playlist hits are dropped). Only a channel id is taken (`UC` and 22 letters, digits, `-`, `_`), never a URL or `@handle` (`Service/ChannelCommand.cs`). A "- Topic" channel often has no videos tab: that ends as a `failed` event.
- `GET /api/Search/url/stream?url=...&count=...`: the videos of a pasted YouTube link as Server-Sent Events, same shape and failures as `Search/stream`. First a `link` event says what the link is (`kind` `search|playlist|channel|video`, with `query` and `sp`, `id`, or `id` and `phrase`); `done` carries `{ playlistCount }`. `Service/PastedUrl.cs` takes the link apart and `yt-dlp` only gets a URL rebuilt from the checked parts (R19): hosts `youtube.com`, `www.`, `m.` and, for video links, `youtu.be`; search links (`/results?search_query=`, keeping YouTube's `sp=`), `/playlist?list=`, channel links (`/channel/UC...`, `/@handle`, `/c/`, `/user/`; bare, `/videos`, `/featured`, `/shorts`, `/streams`, `/search?query=`; the `link` event has the channel as pasted in `id` and `tab` `shorts` or `streams`) and video links (`watch?v=`, also with `&list=`, `youtu.be/`, `/shorts/`, `/live/`), which list nothing: `done` follows `link` without running `yt-dlp`. Other channel tabs (`/playlists`, `/releases`, ...), vanity links without a prefix, mixes (`RD...`), search links filtered to playlists, channels or Shorts, and YouTube Music are rejected as not supported yet. A search link with a length filter lists no video without a duration.
- `GET /api/Search/fetchmanifest/{videoId}`: `yt-dlp` format manifest (only downloadable audio/video streams). `fetchmanifest`, `Import` and the `Values` downloads take only a video id or a YouTube video link (`watch?v=`, `youtu.be/`, `/shorts/`, `/live/`, `/embed/`); anything else gives 400 (`Service/VideoLink.cs`).
- `POST /api/StreamStorage/Import`: body `{ videoId, audioFormatIds[], videoFormatIds[] }` (max one of each). Queues the job (`StreamDownloadQueue`), returns `202` with `jobId`; `StreamDownloadBackgroundService` runs `YtService.DownloadSelectedStreamsAsync` (merge when both are selected).
- `GET /api/StreamStorage/files`: recursive list of files in the download volume.
- `GET /api/StreamStorage/stream?path=...`: streams a file from the download volume with HTTP range support (relative path, path traversal guarded).

### Diagnostic / older

- `GET /api/Values`: smoke test (checks `ffmpeg`, `yt-dlp`, sample manifest).
- `POST /api/Values/download`, `POST /api/Values/download/video`: download by URL/ID into the volume root.
- `/api/AvManifestEndpoint`: minimal API placeholder with dummy data.
- Template leftovers (`WeatherForecast`, generic `Values` CRUD): not part of the product.

## Frontend (`UtubeFront`)

API base URL is `https://localhost:7101/api` (hardcoded in `service/utube.service.ts`, also in `environments/environment.ts`). Dev server: `http://localhost:64100`.

Look: Angular Material 19 (decision `.dev-flow/decisions/002-ui-look.md`). `AppComponent` is the frame: top bar (menu, dark/light switch), the page, bottom bar. The theme is one `mat.theme` in `styles.scss`, switched by `color-scheme` on `<html>`; the choice is kept in `localStorage` (`theme.ts`). A page puts its status and buttons in the bottom bar with an `<ng-template cdkPortal>` handed to `BottomBar` (see `VideoSearchComponent`). Shared plain formatters (duration, views, file size) are in `formatting.ts`. Restart `ng serve` after adding packages or changing `angular.json`.

Routes:

- `/video-search` (menu "Video search"; `/search` redirects here): `VideoSearchComponent`, live search via `Search/stream`. Material search row; YouTube and local filters in a folded panel whose header sums up what is set (`filter-summary.ts`); results go to `<app-video-list>`. The query, the stream, the status and the `VideoList` live in `VideoSearchSession` (root service, `video-search-session.ts`), so leaving the page neither stops nor clears a search; a reload does. The stream opens through the `EVENT_SOURCE` token, which specs replace with a fake.
- `/playlist-search` (menu "Playlist search"): `PlaylistSearchComponent`, playlist search via `Search/stream?type=playlist` with phrase, count and title. Playlists on the left; clicking one streams its videos (`Search/playlist/stream`) into the panel on the right, a `<app-video-list>` with its own count, Load, Stop and status. State lives in `PlaylistSearchSession` (root service) as on the video page.
- `/channel-search` (menu "Channel search"): `ChannelSearchComponent`, channel search via `Search/stream?type=channel` with phrase, count and name filter. Channels (avatar, name, verified mark, handle, subscribers) on the left; clicking one streams its videos tab (`Search/channel/stream`) into the panel on the right, as on the playlist page. The panel's "Search in channel" field searches inside the opened channel (`q`); empty lists the videos tab, opening another channel clears it. State lives in `ChannelSearchSession` (root service). Layout CSS shared with the playlist page is in `search-panel-page.css`.
- `/paste-url` (menu "Paste URL"): `PasteUrlComponent`, paste a YouTube link and list its videos via `Search/url/stream` into an `<app-video-list>`; the bottom bar names what the link is (`link` event), with status and Stop. A video link opens `/manifest/:videoId` instead, unless the page was left before the answer. State lives in `PasteUrlSession` (root service).
- The search sessions run their streams through `SearchStream` (`search-stream.ts`: status line, received count, done / failed / stopped, other named events such as `link`; also `clampCount`); specs use `testing/fake-stream.ts` in place of `EventSource`.
- `VideoListComponent` (`video-list/`, no route): draws a `VideoList` (`video-list.ts`, plain class, input `[list]`) as a sortable table, meant to be reused by the playlist and channel pages. The owner of the search calls `add(video)` per arriving result and `clear()` before a search; the `VideoList` holds the sort order and the scroll offset. CDK virtual scroll list (only visible rows are drawn, fixed row height `rowHeight` matching the CSS) under a header with sortable columns (`search-sort.ts`). An arriving result is placed with `insertSorted`, not by sorting the whole list again.
- `/manifest/:videoId` (menu "Formats" opens `/file-quality-picker`, the same page with an id field): `FileQualityPickerComponent`, shows formats from `fetchmanifest` in two Material tables; clicking a row selects it, clicking again clears it (`format-selection.ts`, at most one audio and one video). Selection and Queue download sit in the bottom bar; posts to `StreamStorage/Import`.
- `/downloads` (menu "Downloaded files"): `DownloadsListComponent`, Material table of `StreamStorage/files` with Play buttons; file count and Refresh in the bottom bar.
- `/video-display?path=...` (menu "Player"): `VideoDisplayComponent`, plays video or audio via `StreamStorage/stream`; without a path it points to Downloaded files.
- `/`: `HomeComponent`, one card per page.

## Guidance for changes

- Prefer surgical changes inside `UtubeRest` and `UtubeFront`.
- Reuse existing service patterns before adding new helpers.
- Keep new product work aligned to the MVP above.
- For metadata/manifest work, use or extend the `yt-dlp` models (`AvYtManifest`, `AvYtFormatManifest`), not `YoutubeExplode`.
- Quote shell arguments built from user input (`YtService.ShellQuote`): commands run through a shell inside the container.
- Parsing of `yt-dlp` output lives in plain classes without `Process` (e.g. `Service/SearchResultParser.cs`) and is tested in `UtubeRest.Tests` against saved output in `UtubeRest.Tests/Fixtures/` (`dotnet test UtubeRest.Tests`). Tests never call YouTube.

## Build and run

The backend only works inside its Linux container (it calls `yt-dlp`/`ffmpeg` and uses `/home/app/...` paths), so run it with Docker, not `dotnet run`.

```powershell
# backend in Docker: https://localhost:7101/swagger, http://localhost:5101
docker compose up --build

# frontend: http://localhost:64100
cd UtubeFront; npm install; npm start
```

- HTTPS in the container uses the Visual Studio dev certificate (`%APPDATA%\ASP.NET\Https\UtubeRest.pfx` plus its password in user secrets), mounted by `docker-compose.override.yml`. If it's missing: `dotnet dev-certs https -ep "$env:APPDATA\ASP.NET\Https\UtubeRest.pfx" -p <password>` and `dotnet user-secrets set "Kestrel:Certificates:Development:Password" <password> --project UtubeRest`.
- Visual Studio alternatives: the `Docker Compose` launch profile, or the `Container (Dockerfile)` profile of `UtubeRest` (same ports 7101/5101, same volumes).
- Smoke test once it runs: `GET https://localhost:7101/api/Values` (checks `ffmpeg` and `yt-dlp` in the container).

## Checking changes

- Backend compiles: `dotnet build UtubeRest/UtubeRest.csproj` (works on Windows; running doesn't).
- Frontend compiles: `cd UtubeFront; npx ng build --configuration development`.
- Backend tests: `dotnet test UtubeRest.Tests` (runs on Windows). Give the path, not a bare `dotnet test`, which would build the whole solution including the Function App projects and `docker-compose.dcproj`.
- Frontend has Karma specs (`npm test`), mostly scaffold.
- `UtubeRest/UtubeRest.http` has sample requests.

## Working rules

- Don't commit anything from `download/` or `cookies/` (media and personal cookies).
- Don't touch `UtubeFunctionApp` / `NewFunctionAppCsproj` unless asked.
- Don't run `yt-dlp` against YouTube on the host to "test" changes: it runs in the container, with the user's cookies.
- Commit messages: Conventional Commits, see "Commit messages" below.

## Commit messages

Use [Conventional Commits](https://www.conventionalcommits.org/): `<type>(<optional scope>): <short summary>`, lowercase, imperative, no trailing period.

- Types: `feat` (new feature), `fix` (bug fix), `chore` (tooling, config, docs housekeeping, dependencies), `docs` (documentation only), `refactor`, `test`, `perf`, `build`, `ci`.
- Scopes, when useful: `rest`, `front`, `docker`, `yt-dlp`.
- Examples: `feat(rest): add download job status endpoint`, `fix(docker): mount download volume read-write`, `chore: merge yt-dlp notes into one file`.
- Older history before this rule used free-form messages; don't rewrite it.
