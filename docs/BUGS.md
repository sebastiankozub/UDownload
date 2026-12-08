# Known bugs

Defects found in code and not fixed yet. Remove an entry once it is fixed. Missing features and ideas are in [IDEAS.md](IDEAS.md).

From the code review of 2026-12-08 (`feat/paste-channel-forms`). Line numbers are as of that day.

| # | Problem | Where | How to reproduce | Fix |
|---|---|---|---|---|
| 1 | A search phrase with `%00` fails as "yt-dlp stopped with exit code 2" instead of being rejected. The NUL cuts the shell command short; nothing extra runs. Older than the review's changes. | `UtubeRest/Service/SearchCommand.cs:22` | `GET /api/Search?q=a%00b`, or paste `youtube.com/results?search_query=a%00b` | Reject control characters in the phrase at both entry points. |
| 2 | Videos listed from a channel tab show `-` in the Channel column: those lines carry `playlist_channel`, not `channel`. Accepted for the channel panel (its header names the channel), not for Paste URL. | `UtubeRest/Service/SearchResultParser.cs:40` | Paste `youtube.com/@lofigirl` | For channel tabs only, fall back to `playlist_channel`. Not for playlists, where it is the playlist's owner. |
| 3 | Paste URL rejects an embed link that the Formats page accepts. | `UtubeRest/Service/PastedUrl.cs`, the switch in `Parse` | Paste `youtube.com/embed/dQw4w9WgXcQ` | Add `embed` beside `shorts` and `live`, with a test and the docs. |
| 4 | A handle link written with `%40` instead of `@` is rejected as not supported. Only tools that re-encode links write it so. | `UtubeRest/Service/PastedUrl.cs`, the switch in `Parse` | Paste `youtube.com/%40lofigirl` | Turn a leading `%40` of the first segment into `@`; do not decode whole segments. |
| 5 | Possible: handles with letters outside the Basic Multilingual Plane, or with `〇`, are refused although R19 says any script. No live channel with such a handle was confirmed. | `UtubeRest/Service/PastedUrl.cs`, `ChannelName` | Paste `youtube.com/@𠮷野家` | Confirm a real handle first, then check the name rune by rune. |
| 6 | The `Values` download commands quote the URL by hand instead of `YtService.ShellQuote` (rule in `CLAUDE.md`). Safe today, because the URL is rebuilt from a checked id. | `UtubeRest/Controllers/ValuesController.cs:83-107` | Read the code | Use `YtService.ShellQuote(url)`. |

From the code review of 2026-12-08 (`feat/config-folder`, slice D2).

| # | Problem | Where | How to reproduce | Fix |
|---|---|---|---|---|
| 7 | A shorter `Cors:AllowedOrigins` list in `config/appsettings.json` does not replace the shipped one: .NET merges arrays by index, so the shipped entries past its length stay allowed. The template's "uncomment to change" suggests a replacement. | `UtubeRest/Service/ConfigFolder.cs:18` (template), `UtubeRest/appsettings.json` | Uncomment the two-entry list in `config/appsettings.json`, restart, call the API with `Origin: http://localhost:4200`: still allowed | Say in the template (and `docs/reference.md`) that the list overrides by position, or list all shipped entries there. |
| 8 | `Storage:DownloadsPath` set to `/` trims to an empty string: the file list throws and the download template becomes relative. | `UtubeRest/Options/StorageOptions.cs:12` | Set `"Storage": { "DownloadsPath": "/" }` in `config/appsettings.json`, `GET /api/StreamStorage/files`: 500 | Fall back to the default (or keep `/`) when trimming leaves nothing. |

From the code review of 2026-12-08 (`feat/one-command-deploy`, slice D3).

| # | Problem | Where | How to reproduce | Fix |
|---|---|---|---|---|
| 9 | `BASE_PATH` accepts `.` and `..` segments: the site is copied outside the web root and every page fails. | `UtubeFront/docker/40-udownload.sh:9` | `BASE_PATH=..` in `.env`, `docker compose up -d` | Reject segments equal to `.` or `..`. |
