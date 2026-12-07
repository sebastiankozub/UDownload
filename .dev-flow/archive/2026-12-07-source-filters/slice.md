# source-filters: filter and order a search on YouTube's side

Status: done
Roadmap: 3   MVP refs: S3 (upload period), S9

## Goal

The user can narrow a search by upload period, length and features, and ask YouTube for the most viewed first.

## Out of scope

- Result types playlist and channel (slice 5); source filtering always asks for videos.
- Paging (slice 4), filters kept in the page URL (S11).
- Strict ordering: YouTube's view-count order is only rough. Column sorting in the browser stays.
- Order by upload date or rating (do not work).
- Making odd YouTube combinations work, e.g. live with 4K returns nothing.

## Domain

- **Source filter**: upload period (`hour`, `today`, `week`, `month`, `year`), length (`short` under 4 min, `medium` up to 20, `long` over 20), features (`live`, `hd`, `subtitles`, `4k`).
- **Source order**: `relevance` or `views`, applied by YouTube.
- New rule: a length filter never lists a result with unknown duration (like R8).
- New rule: `live` cannot be combined with a length or a local duration filter.
- R4: the search phrase reaches the shell only quoted.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | no source filter, order relevance | the command is built | `ytsearch{N}:` as today | `SearchCommandTests.Without_source_filters_the_search_is_unchanged` | [x] |
| 2 | upload period `week` | `sp` is built | `EgQIAxAB` (week and videos only) | `SourceFilterTests.A_filter_also_asks_for_videos_only` | [x] |
| 3 | each upload period, length, feature and order alone | `sp` is built | the value verified in the container | `SourceFilterTests.Each_value_has_its_code` | [x] |
| 4 | views, `year`, `short` together | `sp` is built | `CAMSBggFEAEYAQ%3D%3D` | `SourceFilterTests.Filters_and_order_combine` | [x] |
| 5 | a source filter, phrase `can't & #1`, count 10000 | the command is built | quoted results URL with the phrase URL-encoded, `sp=`, `--playlist-end 600`, flat and lazy as before | `SearchCommandTests.Source_filters_search_through_the_results_page` | [x] |
| 6 | empty values, other letter case, `features=hd,4k` | the filter is created | empty means any; case is ignored | `SourceFilterTests.Values_are_read_from_the_request` | [x] |
| 7 | `uploaded=decade`, `length=tiny`, `features=3d`, `order=date`, or `live` with a length | the filter is created | rejected with a message; the API answers 400 | `SourceFilterTests.Invalid_source_filter_is_rejected` | [x] |
| 8 | length `short`; lines for a live stream and a short video | accepted | only the short video is listed | `SearchResultsTests.A_length_filter_drops_unknown_duration` | [x] |
| 8a | feature `live` and a local min or max duration | the two filters are checked together | rejected; the API answers 400 | `SourceFilterTests.Live_is_rejected_with_a_local_duration` | [x] |
| 9 | the running app | choose upload period, length, features, order and search | results match the choice and appear as they arrive; with nothing chosen the search is as before | by hand | [x] |

## Approach

1. `UtubeRest/Service/SourceFilter.cs` (new, plain): reads and validates the values, builds `sp`.
2. `UtubeRest/Service/SearchCommand.cs`: results URL with `--playlist-end` when a source filter or order is set.
3. `UtubeRest/Service/SearchResults.cs`: drop unknown duration under a length filter.
4. `UtubeRest/Service/YtService.cs`, `UtubeRest/Controllers/SearchController.cs`: `uploaded`, `length`, `features`, `order` on both endpoints.
5. `UtubeFront/src/app/service/utube.service.ts`, `search-stream/search-stream.component.ts` / `.html`: selects and checkboxes.
6. Docs: `mvp.md`, `domain.md`, `.github/copilot-instructions.md`.

## Manual check

- [x] `dotnet test UtubeRest.Tests` green, `npx ng build --configuration development` clean.
- [x] `lofi`, upload `week`, length `long`: recent videos over 20 minutes.
- [x] `funny cats`, length `short`, count 60: about 60 videos under 4 minutes.
- [x] Feature `live`: only LIVE badges. `live` with a length, Min or Max minutes cannot be searched.
- [x] Order by views: roughly descending views.

## Notes

Checked 2026-12-07 in the `utuberest` image, `yt-dlp 2026.12.06`, without cookies, flat and lazy on `results?search_query=...&sp=...`:

- All five upload periods, three lengths, `hd`, `subtitles`, `live`, `4k` and order by views work. `hd` was not verified beyond returning results.
- Without "videos only" in `sp`, a filtered search can end after a few hits (`funny cats`: short 5, week 8; with it 60).
- `short` includes live streams (`lofi`: 44 of 60), hence example 8. Such a search can list far fewer than asked.
- `live` with `4k` returned nothing; `live` with `hd` or `long` returned one odd hit.
- `--playlist-end 200` gave 200 results; an encoded phrase with `'`, `&`, `#`, `%` was accepted.
- `medium` and `hour`, `today`, `month` were not in the MVP API sketch; verified now, so included.
- Implemented. Examples 1 and 4 passed as soon as written (existing behaviour, and covered by example 3); the others failed first.
- All filter codes in the tests were re-run in the container. `lofi` with `short`, first 30: all live, so that search lists nothing.
- Order by views alone also asks for videos only (`CAMSAhAB`, verified).
- Cloud review (`/code-review ultra`): one nit, Live with a local duration filter listed nothing. Fixed as example 8a.
- 2026-12-07: all manual checks confirmed by the user. A first report that Live and "this month" did not filter could not be reproduced through the API and was gone on retry; probably a backend still running the old code.
