# flat-search: fast streaming search with richer results

Status: done
Roadmap: 1   MVP refs: S1, S2, S6, S12

## Goal

The user can search and see up to 600 videos appear within seconds, each with thumbnail, channel (verified mark), duration, views, approximate date, live badge and short description.

## Out of scope

- Filters, sorting, paging, result types (slices 2-5).
- Showing "YouTube refused the search" or a timeout in the UI: a failed search still ends as an empty list.
- Topping up after duplicates are dropped: asking for 600 can show fewer, also because YouTube may end a search earlier.
- Changes to the manifest page, including what it does for a live stream.
- Frontend tests.

## Domain

- **Search result**: in this slice always a video.
- **Approximate date** (R5): always marked as approximate.
- R6: a result has an id and a title.
- R4: the phrase reaches the shell only quoted.
- New, add to `domain.md` when implemented: **Live status** (live now, was live, upcoming, or none) and rule R7: one search lists a video once.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | phrase `can't touch this`, count 20 | the search command is built | it has `--flat-playlist`, `--lazy-playlist`, `--extractor-args youtubetab:approximate_date`, `--dump-json` and the quoted `ytsearch20:` argument | `SearchCommandTests.Search_is_flat_lazy_with_approximate_date` | [x] |
| 2 | count 10000, 600, 0, -1 | the command is built | `ytsearch600:` for all four | `SearchCommandTests.Count_is_capped_at_600` | [x] |
| 3 | a saved video line with date and verified channel | parsed | upload date set and `dateIsApproximate` true, thumbnail is the smallest of `thumbnails`, channel url, verified true, description | `SearchResultParserTests.Parses_flat_mode_details` | [x] |
| 4 | a saved live-now line | parsed | live status "live", no date, `dateIsApproximate` false, no duration or views | `SearchResultParserTests.Live_entry_is_marked_live_and_undated` | [x] |
| 5 | `{"id":"abc","title":"t"}` | parsed | result kept: no thumbnail, date or live status, verified false | `SearchResultParserTests.Missing_details_stay_empty` | [x] |
| 6 | a line with `ie_key` `YoutubeTab` (playlist or channel) | parsed | no result | `SearchResultParserTests.Non_video_entry_is_dropped` | [x] |
| 7 | a line with `duration` 212.0 and `view_count` 1500.0 | parsed | result kept with 212 and 1500 | `SearchResultParserTests.Fractional_numbers_do_not_drop_the_result` | [x] |
| 8 | the same video id on two lines of one search | streamed | emitted once, first occurrence, order kept | `SearchResultsTests.Repeated_video_is_listed_once` | [x] |
| 9 | the running app, count 600 | search | first rows within about 2 s, more keep arriving, ends with "Done" | by hand | [x] |
| 10 | the running app | search `lofi hip hop` | rows show S2 fields, dates read as approximate (`~`), live rows have a badge | by hand | [x] |

## Approach

1. `UtubeRest/Service/SearchCommand.cs` (new, no `Process`): builds the command and caps the count; `ShellQuote` becomes internal. `YtService.BuildSearchCommand` uses it.
2. `UtubeRest.Tests/Fixtures/`: add lines captured with `approximate_date`.
3. `UtubeRest/Service/SearchResultParser.cs`: parse into a private `yt-dlp` shape and map to `SearchResult`.
4. `UtubeRest/ViewModel/SearchResult.cs`: add `uploadDate`, `dateIsApproximate`, `liveStatus`, `channelUrl`, `channelVerified`, `description`; camelCase names (`viewCount`, `webpageUrl`) so `yt-dlp` names stop leaking.
5. `UtubeRest/Service/YtService.cs`: `SearchStreamAsync` skips ids already emitted.
6. `UtubeRest/Controllers/SearchController.cs`: default and cap for `count`.
7. `UtubeFront/src/app/search-stream/search-stream.component.ts` and `.html`: new fields, input `max="600"`, drop the PascalCase / snake_case fallbacks.
8. Docs: `mvp.md` "Search as it is now", `domain.md`, `copilot-instructions.md` if endpoint text changes.

## Manual check

- [x] `dotnet test UtubeRest.Tests` green, `npx ng build --configuration development` clean.
- [x] `docker compose up --build`, `/search`, count 600: rows start quickly and keep coming (example 9).
- [x] Columns and badges as in example 10.
- [x] Stop during a long search: rows stop arriving.
- [x] Open a result: the format picker still works.

## Notes

Checked in the running backend container, `yt-dlp 2026.12.06`, flat + lazy + `approximate_date`:

- `ytsearch200:lofi hip hop`, no cookies: 200 lines, 9 of them repeated ids.
- All entries were `ie_key=Youtube`, also for `ytsearch40:taylor swift playlist`. Example 6 is a safeguard with a hand-written line.
- `upload_date` (`yyyyMMdd`) and `timestamp` present except on the 11 live-now entries; `was_live` entries are dated.
- `live_status` is null for ordinary videos.
- Two thumbnails per entry: 360x202 and 720x404. The list shows them 120 wide.
- `description` is already short (at most about 150 characters).
- `duration` and `view_count` were integers every time; example 7 guards the parser anyway.
- With the app's cookies: `ytsearch5` returned 5 lines.
- Implemented. Example 5 passed on its first run: the new parser shape already left missing details empty. The count cap lives only in `SearchCommand`; the controller clamp was removed.
- API check of the built image (temporary container, Development settings, no cookies), `count=10000`: 199 rows, no repeats, first after 1.8 s, all after 7.5 s, then `done`. The UI was not checked: examples 9 and 10 stay open.
- Limit raised from 200 to 600 after approval. `ytsearch1000:lofi hip hop` without cookies ended at 586 rows (about 582 different videos) in 22 s. Example 9 and the manual check now use count 600.
- 2026-12-07: manual checks confirmed by the user, including Stop, the format picker and an emptied count box.
