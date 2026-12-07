# Domain

## Contexts

| Context | Responsibility | Code today |
|---|---|---|
| **Discovery** (current focus) | find videos on YouTube and inspect what can be downloaded | `SearchController`, search and manifest parts of `YtService` |
| **Acquisition** | turn a chosen format selection into files | `StreamStorageController.Import`, download queue and background service |
| **Library** | list and play what we have | `StreamStorageController` files / stream |

`yt-dlp` and `ffmpeg` are external systems behind all three.

## Language

| Word | Meaning | Not |
|---|---|---|
| Search query | phrase plus filters and order that we ask for | the `yt-dlp` command line |
| Search result | one hit: video, playlist or channel | a manifest |
| Source filter | filter YouTube applies (`sp=`): upload period, length, feature, type | |
| Local filter | filter we apply to received results: duration range, minimum views, title (text, or `/regex/`) | |
| Sort order | order of the received results in the browser: relevance, views, date, duration, title | the `sp=` order YouTube applies |
| Approximate date | upload date derived from "2 years ago" | an exact upload date |
| Live status | live now, upcoming, was live, or none | |
| Manifest | all details and formats of one video | |
| Format | one downloadable audio or video stream | |
| Selection | at most one video and one audio format of one video | |
| Download job | a queued selection with a state | |
| Library item | a downloaded file in the download volume | |

## Rules

| id | Rule | Enforced in | Tested |
|---|---|---|---|
| R1 | A selection has at least one format, at most one audio and one video | `StreamStorageController.Import` | no |
| R2 | A library path never leaves the download root | `StreamStorageController.Stream` (weak: plain prefix check, a sibling like `downloads-x` passes) | no |
| R3 | Only formats that can really be downloaded are offered | `ManifestCommand.Build` (JS runtime), `ManifestMapper.Map` | yes (`ManifestCommandTests`, `ManifestMapperTests`) |
| R4 | User text reaches the shell only quoted | `YtService.ShellQuote` | partly (`SearchCommandTests`: search phrase) |
| R5 | An approximate date is always marked as approximate | `SearchResultParser.Parse`, `~` in `SearchStreamComponent` | yes (`SearchResultParserTests`) |
| R6 | A search result always has an id and a title; a `yt-dlp` line without them is dropped | `SearchResultParser.Parse` | yes (`SearchResultParserTests`) |
| R7 | One search lists a video once | `SearchResults.Accept` | yes (`SearchResultsTests`) |
| R8 | An unknown duration or view count never passes a local filter on that value | `SearchFilter.Matches` | yes (`SearchFilterTests`) |
