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
| Search page | a page that searches one kind of search result: video search (`/video-search`), later playlist and channel search ([decision 001](decisions/001-search-pages.md)) | |
| Video list | the sortable list of videos (`VideoList`, drawn by `VideoListComponent`), shared by video search and the playlist and channel panel; owns the sort order, results are added one by one | the results of one search |
| Search session | the state of the last search on one search page: search query, video list, received count, status, running or not; kept while the app is open, replaced by a new search, dropped by a reload | search history |
| Source filter | filter YouTube applies (`sp=`): upload period, length (short, medium, long), feature, type | |
| Source order | order YouTube applies: relevance or view count (rough) | Sort order |
| Local filter | filter we apply to received results: duration range, minimum views, title (text, or `/regex/`) | |
| Sort order | order of the received results in the browser: relevance, views, date, duration, title | the `sp=` order YouTube applies |
| Filter summary | short words for each source and local filter that is set, shown on the folded filters panel (`filter-summary.ts`) | the query string |
| Approximate date | upload date derived from "2 years ago" | an exact upload date |
| Live status | live now, upcoming, was live, or none | |
| Search failure | why a search ended before `yt-dlp` finished normally: kind (`cookies`, `outdated`, `timeout`, `rejected`, `failed`) and a message for the user | a search with no results; a search the user stopped |
| Manifest | all details and formats of one video | |
| Format | one downloadable audio or video stream | |
| Selection | at most one video and one audio format of one video; on the format picker a format is picked by clicking its row, picking it again clears it | |
| Download job | a queued selection with a state | |
| Library item | a downloaded file in the download volume | |

## Rules

| id | Rule | Enforced in | Tested |
|---|---|---|---|
| R1 | A selection has at least one format, at most one audio and one video | `StreamStorageController.Import`; in the browser `FormatSelection` | client only (`format-selection.spec.ts`) |
| R2 | A library path never leaves the download root | `StreamStorageController.Stream` (weak: plain prefix check, a sibling like `downloads-x` passes) | no |
| R3 | Only formats that can really be downloaded are offered | `ManifestCommand.Build` (JS runtime), `ManifestMapper.Map` | yes (`ManifestCommandTests`, `ManifestMapperTests`) |
| R4 | User text reaches the shell only quoted | `YtService.ShellQuote` | partly (`SearchCommandTests`: search phrase) |
| R5 | An approximate date is always marked as approximate | `SearchResultParser.Parse`, `~` in `VideoListComponent` | yes (`SearchResultParserTests`) |
| R6 | A search result always has an id and a title; a `yt-dlp` line without them is dropped | `SearchResultParser.Parse` | yes (`SearchResultParserTests`) |
| R7 | One search lists a video once | `SearchResults.Accept` | yes (`SearchResultsTests`) |
| R8 | An unknown duration or view count never passes a local filter on that value | `SearchFilter.Matches` | yes (`SearchFilterTests`) |
| R9 | A source filter or order always asks for videos only | `SourceFilter.Create` | yes (`SourceFilterTests`) |
| R10 | A length filter never lists a result with unknown duration | `SearchResults.Accept` | yes (`SearchResultsTests`) |
| R11 | Live is not combined with a length or a local duration filter | `SourceFilter.Create`, `SourceFilter.CheckAgainst`, `VideoSearchComponent` | server only (`SourceFilterTests`) |
| R12 | A search that did not end normally never ends as done: it ends with a search failure; results received before it stay | `SearchFailure.From`, `SearchController.Stream`, `VideoSearchComponent` | yes (`SearchFailureTests`); stream and UI by hand |
| R13 | A search stopped by the user is not a search failure | `OsService.RunUnixCommandStreamingAsync` (a cancel by the caller is thrown, not a timeout) | by hand |
| R14 | Leaving a search page neither stops nor clears its search session; only Stop, a new search or a reload ends it | `VideoSearchSession` (root service; `VideoSearchComponent` no longer closes the stream) | yes (`video-search.component.spec.ts`) |
