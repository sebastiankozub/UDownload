# download-timeout: download long videos to the end

Status: done
Roadmap: FILE-6

## Goal

The user can download a long video (more than 10 minutes at the rate limit) to the end, and a download that does run over its time limit is stopped without damaging the cookie file and is logged as a timeout naming the setting to raise.

## Out of scope

- No time limit at all, or a limit on a stalled download (no output for N minutes) instead of the whole run: a new setting or a changed default is the owner's call (`.claude/autonomous.md`).
- The manifest read before a download (`SearchService` through `OsService.RunUnixCommandWithResultAsync`) still has the fixed 10-minute limit and is killed without an interrupt; noted as a known gap at close, not changed here.
- Logging the download line by line (FILE-11), job status and progress (FILE-12), removing the folder a failed download leaves (known gap).
- A time-limit message for limits that are not whole minutes (`{TotalMinutes:0}` rounds 90 s to "2 minutes").
- Changing `.env`, `.env.example` or `docs/user/settings.md`: they already name `YtDlp__DownloadTimeoutSeconds` (since `3fdfa03`).

## Domain

- Download job, Format, Download kind (`domain.md`, words).
- R21: a stop interrupts `yt-dlp` before killing it, so it can save its cookies.
- R23: the config folder's default `appsettings.json` is written only when missing; R24: every setting in it is commented out.
- New R90 (added to `domain.md`): a download has its own time limit, `YtDlp:DownloadTimeoutSeconds` (zero or less: 7200 s), apart from the search's `YtDlp:SearchTimeoutSeconds`; a download over it is interrupted before it is killed (R21) and fails as a timeout naming the limit and the setting to raise.

## Examples = tests

Rows 1-6 came with `3fdfa03` ("fix(rest): give downloads their own time limit", 2026-12-12), before this slice; they pass on this branch (run while shaping).

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | no `DownloadTimeoutSeconds` set | the download's time limit is read | 2 hours | `DownloadTimeLimitTests.Default_IsTwoHours` | [x] |
| 2 | `DownloadTimeoutSeconds` 0 or -5 | the limit is read | 2 hours (the default) | `DownloadTimeLimitTests.ZeroOrLess_IsTheDefault` | [x] |
| 3 | `DownloadTimeoutSeconds` 1800 | the limit is read | 30 minutes | `DownloadTimeLimitTests.Configured_IsUsed` | [x] |
| 4 | default options, or `SearchTimeoutSeconds` 0 | the search limit is read | still 10 minutes: the download's limit does not change the search's | `DownloadTimeLimitTests.SearchLimit_StaysTenMinutes` | [x] |
| 5 | a download stopped by its 120-minute limit, stderr `ERROR: one`, `ERROR: two` | its failure is built | a `TimeoutException` saying "timed out after 120 minutes", naming `YtDlp:DownloadTimeoutSeconds`, with the last stderr lines | `DownloadTimeLimitTests.TimedOut_SaysSoWithTheLimitAndTheSetting` | [x] |
| 6 | a download that ended by itself with exit code 1 and "Requested format is not available" | its failure is built | an `InvalidOperationException` with "exit code 1" and that stderr, no timeout wording | `DownloadTimeLimitTests.Failed_KeepsTheExitCodeAndStderr` | [x] |
| 7 | no config file in the config folder | the default file is written | it lists `"DownloadTimeoutSeconds": 7200` in the `YtDlp` section, commented out like `"SearchTimeoutSeconds": 600`, so the file still sets nothing (R24) | `ConfigFolderTests.TemplateListsTheDownloadTimeLimit` | [x] |
| 8 | dev mode, a format that needs more than 10 minutes at the rate limit (over about 1.2 GB at `2M`, or `YtDlp__RateLimit=500K` for a few hundred MB) | it is downloaded from the formats page | the file is complete in Downloaded files and plays to the end; the log has "Completed queued download", no timeout | by hand | [ ] |
| 9 | dev mode, `YtDlp__DownloadTimeoutSeconds=120` set for the check only, a download that needs longer | it is downloaded | after about 2 minutes the log has "timed out after 2 minutes; raise YtDlp:DownloadTimeoutSeconds or YtDlp:RateLimit" (the interrupt, not a kill); `cookies/youtube.txt` still starts with `# Netscape HTTP Cookie File` and a search afterwards lists results | by hand | [ ] |

## Approach

1. `ReelNest.Api.Tests/Host/ConfigFolderTests.cs`: row 7, red.
2. `ReelNest.Api/Host/ConfigFolder.cs`: add `//   "DownloadTimeoutSeconds": 7200` after `"SearchTimeoutSeconds": 600` in `Template` (that line gets the comma, as in the shipped `ReelNest.Api/appsettings.json`), green.
3. Rows 1-6: no code; the existing `ReelNest.Api.Tests/Acquisition/DownloadTimeLimitTests.cs` stays as it is (`ReelNest.Api/YtDlp/YtDlpOptions.cs`, `ReelNest.Api/Modules/Acquisition/DownloadService.cs`, `ReelNest.Api/YtDlp/OsService.cs`).
4. Close: `docs/dev/known-gaps-and-bugs.md` (the manifest read's kill, see Out of scope), `docs/dev/manual-checks.md` (rows 8, 9). `docs/dev/reference.md` already describes the limit (`POST /api/StreamStorage/Import`).

## Manual check

- [ ] Row 8: a download longer than 10 minutes finishes and plays to the end.
- [ ] Row 9: with a 120 s limit, the download is logged as timed out after 2 minutes, and the cookie file still works for a search. Remove the setting afterwards; `.env.dev` is committed.

Both in the main checkout (a worktree has no `cookies\` or `download\`, lessons).

## Notes

- Most of FILE-6 was done outside a slice: `3fdfa03` (2026-12-12) gave downloads their own limit (default 7200 s), made the download use `OsService.RunUnixCommandStreamingAsync` (interrupt first, R21) and documented the setting in `.env`, `.env.example`, `docs/user/settings.md`, `docs/user/troubleshooting.md` and `docs/dev/reference.md`. The roadmap row stayed `todo`; FILE-11's row already calls `3fdfa03` "FILE-6's fix". This slice records it as R90, adds the setting to the config folder template, and leaves the real-download checks to the owner.
- Decided overnight: the download keeps the configurable 7200 s limit from `3fdfa03` instead of no limit or a stall limit, because FILE-11's row calls `3fdfa03` "FILE-6's fix" and `docs/user/settings.md` already tells users to raise `YtDlp__DownloadTimeoutSeconds`; changing the default or adding a setting is the owner's (`.claude/autonomous.md`).
- Decided overnight: the config folder template gets the commented `DownloadTimeoutSeconds` line, because R24 and the template's purpose (`ConfigFolder.Template`: list the settings, all commented out) point to it and the shipped `appsettings.json` already has the key; an existing config file is not changed (R23).
- `yt-dlp` was not checked in a container: `docker ps` shows no `reelnest-api` container (only `dockercompose...-api-1`, possibly the owner's Visual Studio run, not touched). No example depends on unseen `yt-dlp` behaviour: rows 1-7 are plain classes, rows 8-9 are by hand.
- `OsService` starts `/bin/bash`, so the interrupt on a timeout cannot run in the host tests; it stays a by-hand check (R21, row 9).
- Open manual check (overnight): row 8, a download longer than 10 minutes finishes and plays to the end (dev mode, main checkout).
- Open manual check (overnight): row 9, `YtDlp__DownloadTimeoutSeconds=120`: the download is logged as timed out after 2 minutes and `cookies/youtube.txt` still works for a search.
- Review notes (overnight): nothing blocked the close. Existing code, not changed here, now in `known-gaps-and-bugs.md`: after a timeout `OsService.StopAsync` reads stderr during its 5 s grace but drops the lines, and a `yt-dlp` that ends at about the moment the limit fires can still be reported as `TimedOut`. The test on the template's exact comment text (`//   "SearchTimeoutSeconds": 600,`) is whitespace-sensitive, acceptable because it tests the template text.
- Closed with rows 8 and 9 open: added to `docs/dev/manual-checks.md` (section 3, T1 and T2); the manifest read's fixed 10-minute kill is in `known-gaps-and-bugs.md`.
