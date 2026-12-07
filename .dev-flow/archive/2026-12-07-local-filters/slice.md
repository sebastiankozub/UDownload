# local-filters: filter and sort search results

Status: done
Roadmap: 2   MVP refs: S3 (duration, views, title), S4

## Goal

The user can narrow a search by duration range, minimum views and title, and sort the received results by relevance, views, date, duration or title.

## Out of scope

- Upload period, length presets, features, YouTube-side ordering (slice 3).
- Topping up after filtering: asking for 600 can show far fewer.
- Re-filtering received results: a changed filter needs a new search. Sorting does not.
- Showing why a search was rejected (e.g. a bad regex): the stream page only says "Search stream failed."
- Keeping filters and sort in the page URL (S11).
- Fixing the two scaffold specs that already fail.

## Domain

- **Local filter**: duration range (seconds, both ends included), minimum views, title.
- **Title filter**: plain text means "contains"; `/.../` means a regex. Both ignore case.
- **Sort order**: relevance (arrival order), views, date, duration, title. Applied in the browser.
- R8: an unknown duration or view count never passes a filter on that value.
- R7: one search lists a video once.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | no filters; a live result without duration and views | filtered | it passes | `SearchFilterTests.No_filters_pass_everything` | [x] |
| 2 | durations 59, 60, 300, 301 | min 60, max 300 (also each alone) | 60 and 300 pass, ends included | `SearchFilterTests.Duration_range_includes_its_ends` | [x] |
| 3 | views 999 and 1000 | min views 1000 | only 1000 passes | `SearchFilterTests.Minimum_views` | [x] |
| 4 | a result without duration or views | a duration or views filter is set | it is dropped | `SearchFilterTests.Unknown_value_does_not_pass` | [x] |
| 5 | title `Lofi (Live) Mix` | title `(live)` | passes: plain text, case ignored, brackets are not a pattern | `SearchFilterTests.Title_contains_ignores_case` | [x] |
| 6 | titles `Remix`, `Live set`, `Cover` | title `/remix\|live/` | the first two pass | `SearchFilterTests.Title_between_slashes_is_a_regex` | [x] |
| 7 | title `/(/`, min above max, a negative number | the filter is created | rejected with a message; the API answers 400 | `SearchFilterTests.Invalid_filter_is_rejected` | [x] |
| 8 | lines: a short video, a long one, the long one again | accepted with min duration | the long one is listed once | `SearchResultsTests.Only_matching_results_are_listed` | [x] |
| 9 | results with some unknown values | sorted by views, date, duration, title, either direction, then relevance | ordered, unknown values last in both directions; relevance gives arrival order | `search-sort.spec.ts` | [x] |
| 10 | the running app, `lofi hip hop`, count 100 | set filters, search, click column headers, also while results arrive | only matching rows; new rows land in their sorted place | by hand | [x] |

## Approach

1. `UtubeRest/Service/SearchFilter.cs` (new, plain): creation with validation, `Matches(SearchResult)`. Regex with `RegexOptions.NonBacktracking`, so user input cannot hang the server (lookarounds and backreferences are rejected as invalid).
2. `UtubeRest/Service/SearchResults.cs`: take the filter in the constructor.
3. `UtubeRest/Service/YtService.cs`: pass the filter through `SearchAsync` and `SearchStreamAsync`.
4. `UtubeRest/Controllers/SearchController.cs`: `minDuration`, `maxDuration`, `minViews`, `title` on both endpoints; 400 before the stream starts.
5. `UtubeFront/src/app/search-stream/search-sort.ts` and `search-sort.spec.ts` (new): pure sort function.
6. `UtubeFront/src/app/service/utube.service.ts`: filter parameters in the stream URL.
7. `search-stream.component.ts` / `.html`: filter inputs (duration entered in minutes, sent in seconds), sortable headers (click: sort, again: reverse, third: relevance).
8. Docs: `mvp.md`, `domain.md`, `copilot-instructions.md` (endpoint parameters).

## Manual check

- [x] `dotnet test UtubeRest.Tests` green, `npx ng build --configuration development` clean.
- [x] `npx ng test --watch=false --browsers=ChromeHeadless`: only the two old failures.
- [x] Example 10 in `docker compose up --build`.
- [x] No filters: the search behaves as before.

## Notes

- No new `yt-dlp` behaviour is relied on: filters work on parsed results. Missing duration and views on live entries was verified in flat-search.
- Checked 2026-12-07: Karma runs headless on the host; 3 specs pass, 2 scaffold specs fail (`FileQualityPickerComponent` has no `HttpClient`, `AppComponent` title).
- Decided with the user: `/.../` marks a regex; unknown values are hidden by a filter on them.
- Implemented. `RegexParseException` and `NotSupportedException` are both turned into `ArgumentException` (400). Image builds. The UI and the running API were not checked.
- 2026-12-07: example 10 and the unfiltered search confirmed by the user. Review: one nit (fractional Min views gives 400), moved to `IDEAS.md`.
