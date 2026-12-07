# test-harness: backend test project with a first test on saved yt-dlp JSON

Status: in progress
Roadmap: 0   MVP refs: - (foundation for the "Done when" unit tests in `mvp.md` section 5)

## Goal

A developer can run the backend tests with one `dotnet test` command on Windows, and the first tests prove that today's search result parsing works on real, saved `yt-dlp` output.

## Out of scope

- Any change in search behaviour: no flat mode switch, no new `SearchResult` fields (thumbnail from `thumbnails`, live status, date): that is slice `flat-search`.
- Hiding non-video entries (S6), filters, `sp=` builder.
- Tests for controllers, the download queue, `OsService` or anything that starts a process.
- Frontend tests, CI.
- Calls to YouTube from tests.

## Domain

- **Search result**: one hit. This slice tests how one `yt-dlp` JSON line becomes a search result; the `yt-dlp` field names (`view_count`, `webpage_url`) stay inside the parser (adapter).
- Rules touched: none of R1-R5. No new words: `domain.md` unchanged.

## Examples = tests

Fixture: `search-flat-sample.jsonl`, 5 lines of real `--flat-playlist --dump-json "ytsearch5:lofi hip hop"` output (captured 2026-12-07, see Notes). Test class: `SearchResultParserTests`.

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | the test project | `dotnet test UtubeRest.Tests` | builds, runs, reports the tests below | `FixtureTests.Saved_flat_search_fixture_is_available_to_tests` (smoke) | [x] |
| 2 | the 5-line fixture | each line is parsed | 5 search results, ids in fixture order (`rFZHOHl-L8A`, `n61ULEU7CO0`, ...) | `Parses_every_line_of_saved_flat_search` | [x] |
| 3 | fixture line 2 (normal video) | parsed | id `n61ULEU7CO0`, title with emoji kept intact, channel `Lofi Girl`, duration 22258, views 59165017, url `https://www.youtube.com/watch?v=n61ULEU7CO0` | `Parses_video_fields` | [x] |
| 4 | fixture line 1 (live stream) | parsed | result returned, duration and views are null | `Live_entry_has_no_duration_or_views` | [x] |
| 5 | a line `{"id":"abc","title":"t"}` without `webpage_url` | parsed | url falls back to `https://www.youtube.com/watch?v=abc` | `Missing_webpage_url_falls_back_to_watch_url` | [x] |
| 6 | an empty or whitespace line | parsed | no result (null) | `Blank_line_gives_no_result` | [x] |
| 7 | a line with id but empty title, or title but no id | parsed | no result | `Line_without_id_or_title_gives_no_result` | [x] |
| 8 | a non-JSON line (e.g. a `yt-dlp` warning) | parsed | no result, no exception | `Malformed_line_gives_no_result` | [x] |
| 9 | the change | `docker compose up --build`, then a search in the app | image builds as before, search still returns results | by hand | [x] |

## Approach

1. `UtubeRest.Tests/UtubeRest.Tests.csproj` at repo root (xUnit, `net8.0`, project reference to `UtubeRest`). Outside `UtubeRest/`, so the web project doesn't compile the tests and the Dockerfile (`COPY UtubeRest/.`) doesn't see them.
2. Copy `search-flat-sample.jsonl` to `UtubeRest.Tests/Fixtures/`, copied to the output directory.
3. Add the test project to `UDownload.sln`.
4. Move `YtService.ParseSearchResult` (private) into `internal static class SearchResultParser` in `UtubeRest/Service/` (no `Process`, no options); `YtService.SearchStreamAsync` calls it. `InternalsVisibleTo("UtubeRest.Tests")` in `UtubeRest.csproj`.
5. `SearchResultParserTests`, examples 2-8.
6. Docs: `CLAUDE.md` "Checking changes" (backend tests exist, command), `.github/copilot-instructions.md` if it mentions tests.

Existing files verified: `UtubeRest/Service/YtService.cs` (`ParseSearchResult` at line ~507, `SearchJsonOptions`), `UtubeRest/ViewModel/SearchResult.cs`, `UDownload.sln`, `UtubeRest/Dockerfile`.

## Manual check

- [x] `dotnet test UtubeRest.Tests` on Windows: all green.
- [x] `dotnet build UtubeRest/UtubeRest.csproj` still clean.
- [x] `docker compose up --build`, `/search` for any phrase still lists results.

## Notes

- 2026-12-07, container `utuberest:dev`, `yt-dlp 2026.12.06`, no cookies: `yt-dlp --js-runtime node --no-warnings --flat-playlist --dump-json "ytsearch5:lofi hip hop"` returned 5 lines (~10 KB) quickly. Every line has `_type: url`, `ie_key: Youtube`, `id`, `title`, `channel`, `uploader`, `url`, `webpage_url`, `thumbnails` (no `thumbnail`), `live_status`, `description`, `channel_is_verified`. Three of the five are live streams (`live_status: is_live`) with `duration` and `view_count` null. `__x_forwarded_for_ip` is null (no client data in the file).
- So today's parser already handles flat-mode lines; the fixture is flat-mode on purpose, so `flat-search` can reuse it.
- Raw capture kept next to this file: `search-flat-sample.jsonl`. One channel name in it is profane (`STEEZYASFUCK`); fine for a fixture, or swap for a different query during TDD.
- Test framework: xUnit (most common for ASP.NET Core, no extra assertion library).
- Host has .NET SDK 10/11 and runtime 8.0.34: `net8.0` tests run on Windows.
- Plain `dotnet test` at the root would pick `UDownload.sln`, which also holds the Function App projects and `docker-compose.dcproj`; not checked whether that builds. Use `dotnet test UtubeRest.Tests` as the documented command.
- Manual check 2026-12-07: search failed at first with "Sign in to confirm you're not a bot" (expired cookies, not this change); after refreshing `cookies\youtube.txt` it works in `/search`. The app ran in Visual Studio's Docker mode, which mounts `UtubeRest/` and runs the host-built DLL (checked: it contains `SearchResultParser`). That mode skips the Dockerfile, so `docker compose -f docker-compose.yml build` was run separately: image builds.
- Examples 3-8 passed on the first run: the behaviour already existed, the tests lock it in before `flat-search` changes the parser. Checked they can fail: with the id/title check, the url fallback and the `JsonException` catch removed, examples 5, 7 (both cases) and 8 failed; restored afterwards.
- Code review: `{"title":"t"}` returns null only because `SearchResult.Id` is `required` (System.Text.Json throws, the catch returns null), so it never reached the id check. Added `{"id":"","title":"t"}` and `{"id":null,"title":"t"}` to example 7; removing the id check now fails both.
- Review also found (older code, not fixed here): a fractional `duration` or `view_count` would make the whole line fail to parse and the result vanish silently. Worth a look in `flat-search`.
