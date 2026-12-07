# search-errors: say why a search failed

Status: done
Roadmap: M1 row 4a   MVP refs: - (gaps in `docs/IDEAS.md`)

## Goal

The user can see when a video search failed, timed out or was rejected, and why, instead of an empty list or "Done".

## Out of scope

- Logging or reporting result lines `SearchResultParser` cannot read ("Search results dropped silently" stays in `docs/IDEAS.md`).
- Errors of the manifest page, downloads (job status) and the player.
- Cancelling the plain `GET /api/Search` and `fetchmanifest` when the client leaves.
- Retrying a failed search, or refreshing cookies / updating `yt-dlp` from the UI: the message only says what to do.
- Validating the title regex in the browser: the server stays the one judge, the UI shows its reason.

## Domain

- New word **Search failure**: why a search ended before `yt-dlp` finished normally; one kind (`cookies`, `outdated`, `timeout`, `rejected`, `failed`) and a message for the user. Not: a search with no results, and not a search the user stopped.
- New rule **R12**: a search that did not end normally never ends as done; it ends with a search failure. Results received before it stay.
- New rule **R13**: a search stopped by the user (Stop, leaving the page) is not a search failure.
- Touches R4 (nothing new reaches the shell).

## Examples = tests

Search failure is built from what the command left behind: exit code, stderr, timed out or not (`SearchFailure.From`).

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | `yt-dlp` exits 0, stderr empty or only `WARNING:` lines, 0 or more results | search ends | no failure: done, also with 0 results | `SearchFailureTests.CleanExit_IsNoFailure` | [x] |
| 2 | exits 1, stderr one `ERROR: ... Unable to download API page ...` line (fixture `stderr-network.txt`, captured in the container) | search ends | kind `failed`, message is that `ERROR:` line without the "please report this issue" tail | `SearchFailureTests.ErrorLine_IsTheMessage` | [x] |
| 3 | stderr contains "Sign in to confirm you're not a bot", any exit code | search ends | kind `cookies`, message "YouTube asks to sign in: the cookies are missing or expired." | `SearchFailureTests.BotCheck_MeansCookies` | [x] |
| 4 | stderr contains "n challenge solving failed", "Signature solving failed" or "Only images are available" | search ends | kind `outdated`, message "yt-dlp is out of date: rebuild the image." | `SearchFailureTests.ChallengeFailure_MeansOutdated` | [x] |
| 5 | the command was killed by the timeout | search ends | kind `timeout`, message says the search took longer than the time limit and was stopped; wins over stderr | `SearchFailureTests.Timeout_WinsOverStderr` | [x] |
| 6 | `Search/stream` and the search fails (any of 2-5) | stream ends | `event: failed` with `{ kind, message }` instead of `event: done`; stderr is logged as a warning in the container log | by hand | [x] |
| 7 | `Search/stream` with a bad filter, e.g. `title=/(/` | request | answer is an event stream with one `event: failed`, kind `rejected`, message the reason (today's 400 text) | by hand | [x] |
| 8 | `GET /api/Search` and the search fails | request | 502 problem with the message; 400 for a bad filter as today | by hand | [x] |
| 9 | a search is running | user presses Stop or leaves the page | no `failed`, no warning logged, `yt-dlp` killed (R13) | by hand | [x] |
| 10 | `/video-search`, the stream sends `failed` after some results | - | status line shows the message (e.g. "Failed after 37 result(s): yt-dlp is out of date ..."), the 37 results stay, Stop is disabled | by hand | [x] |
| 11 | `/video-search`, Min views `1500.6`, Results `0` / empty / `20000` / `-5` | Search | sent as `minViews=1501`, `count` 20 / 20 / 10000 / 1, and the fields show the sent values | by hand | [x] |

Rows 1-5 are unit tests on saved stderr (fixtures in `UtubeRest.Tests/Fixtures/`). Rows 3 and 4 use the messages as quoted in `lessons.md` / CLAUDE.md, not captured output (see Notes).

## Approach

1. `UtubeRest/Service/SearchFailure.cs` (new): record `SearchFailure(Kind, Message)` and `From(exitCode, stderr, timedOut)`; tests `UtubeRest.Tests/SearchFailureTests.cs`, fixture `Fixtures/stderr-network.txt`.
2. `UtubeRest/Service/OsService.cs`: `RunUnixCommandStreamingAsync` collects stderr and returns exit code, stderr and "timed out"; a cancel by the caller is thrown again instead of being swallowed. `CommandTimeout` from `YtDlp` options (default 10 min) so the timeout can be checked by hand with a few seconds. Keep `RunUnixCommandAsync(..., writers)` (used by `ValuesController`) working.
3. `UtubeRest/Service/YtService.cs`: `SearchStreamAsync` returns `SearchFailure?`, logs stderr with `_logger` on failure; `SearchAsync` passes it on. `UtubeRest/Options/YtDlpOptions.cs` + `appsettings.json`: timeout setting.
4. `UtubeRest/Controllers/SearchController.cs`: stream sends `failed` (rows 6, 7), plain `Get` answers 502 (row 8).
5. `UtubeFront/src/app/service/utube.service.ts`: `SearchFailure` type. `video-search/video-search.component.ts`: `failed` listener, count clamp 1-10000, min views rounded.
6. Docs: CLAUDE.md endpoint lines (`failed` event, 502), remove the three gaps from `docs/IDEAS.md`, `domain.md` R12, R13.

## Manual check

- [x] Backend restarted (lesson), one normal search ends with "Done. Received N result(s)."
- [x] Search with title `/(/`: status shows the regex reason, not "Search stream failed."
- [x] Rename `cookies/youtube.txt` away or use a stale one: a search shows the cookies message, or (if YouTube answers anonymously) note what it shows.
- [x] Timeout set to ~5 s, search 500 results: some results appear, then the timeout message; the results stay. Set the timeout back.
- [x] Stop a running search: "Stopped after N result(s).", no warning in `docker compose logs`.
- [x] Min views 1500.6 and Results 20000: the network tab shows `minViews=1501&count=10000`.
- [x] `GET /api/Search?q=x&title=/(/` gives 400; with timeout ~1 s gives 502.

## Notes

- 2026-12-07, container `yt-dlp 2026.12.06`: a flat search that cannot reach YouTube (`--proxy http://127.0.0.1:9`) exits **1**, prints nothing on stdout and one line on stderr: `ERROR: query "test" page 1: Unable to download API page: (...) ; please report this issue on ...`. So a non-zero exit plus the `ERROR:` line is reliable for generic failures.
- Not verified: the exit code of a flat search hitting the bot check. `lessons.md` says it shows as an empty list with the message in the log, so it may exit 0; that is why rows 3 and 4 match the stderr text whatever the exit code. Not reproduced on purpose (would need spoiled cookies against YouTube); checked by hand in the manual check.
- The search command has no `--no-warnings`, so `WARNING:` lines reach stderr on good searches too: they alone are never a failure (row 1).
- `EventSource` cannot read the body of a 400, which is why the UI says only "Search stream failed." today. Decided 2026-12-07: `Search/stream` answers a rejected filter with 200 and one `event: failed` (kind `rejected`), so every failure reaches the UI the same way; plain `GET /api/Search` keeps its 400.
- `SearchCommand.Build` already turns a count outside 1-10000 into 10000 (so `0` asks for 10000 today); row 11 clamps in the browser so the user sees what is sent.
- 2026-12-07: manual check passed, all items as listed (checked by the user); rows 7 and 8 (400) also checked with curl against the running backend.
- 2026-12-07: without `cookies/youtube.txt` YouTube asks for sign-in and the page shows "YouTube asks to sign in: the cookies are missing or expired." Row 3 confirmed against real output. At close: update the `lessons.md` entry that says the bot check shows only as an empty list.
- Close review (2026-12-07): fixed a search phrase echoed in `yt-dlp` errors (`query "not a bot" page 1`) passing for a known message (test `EchoedQuery_IsNotAKnownMessage`); an unrelated cancel no longer counts as a timeout; `SearchTimeoutSeconds` <= 0 means 600; only the last 50 stderr lines are logged; the timeout message no longer promises kept results (the plain `GET` drops them, the page keeps them anyway). Left open, in `docs/IDEAS.md`: `yt-dlp` keeps running when writing a result throws something other than a cancel (older than this slice).
