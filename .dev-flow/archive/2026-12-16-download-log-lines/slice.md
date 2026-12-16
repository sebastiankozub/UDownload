# FILE-11: download-log-lines

Status: done
Roadmap: FILE-11 `download-log-lines` (M5)

## Goal

The user (the owner reading `docker compose logs -f api`) can follow a download line by line as `yt-dlp` prints it, starting with the command, each line tagged with the job id, and progress thinned to one line per 10 percent of each file.

## Out of scope

- The rest of the backend logging (searches, other `yt-dlp` failures): LOG-1.
- Job state and progress for the page (`GET api/Downloads`, the stream): FILE-12 and FILE-13. This slice only logs the lines. FILE-12 parses the same lines with its own progress parser.
- Progress lines without a percent (unknown size: `[download]   1.00MiB at ...`) and fragment progress (`(frag 3/20)`). Nobody has seen these from this app's YouTube formats (all `https` DASH with a known size). They are logged as they come, like any other line, and are not thinned.
- Changing the failure message (`DownloadFailure` keeps the last 20 stderr lines) or the start, completed and failed lines that `StreamDownloadBackgroundService` already logs.
- `OsService` itself: it already streams stdout and stderr through callbacks.

## Domain

- **Download job** (domain.md): the queued selection; its `JobId` comes from `QueuedStreamDownloadRequest`.
- **Progress line** (new in domain.md): a `yt-dlp` stdout line `[download] <p>% of <size> at <speed> ETA <time>` (with `--newline`, one per update), and the finished line `[download] 100% of <size> in <time> at <speed>`.
- **R94** (new): see domain.md.
- R21 and R90 stay as they are: the command is still streamed, and the time limit and interrupt do not change.

## Examples = tests

Fixture: `ReelNest.Api.Tests/Fixtures/download-output.txt` holds the stdout of a real download (34 lines, video 160 + audio 140, merged). `download-stderr.txt` is the stderr of the same run and is empty: that run printed no warnings. The stderr examples use `stderr-unknown-playlist.txt` and `stderr-network.txt`.

The plain class is `DownloadLogLines` (Acquisition). It is fed each line and says whether to log it and at which level. Its tests are `DownloadLogLinesTests`.

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | a selection of video 160 and audio 140 of `jNQXAC9IVRw` | the download command is built | it holds `--newline` and, as today, `--js-runtime node`, the `YtDlpArgs.Download` arguments, the quoted `-f '160+140'`, the quoted `-o` template and the quoted URL | `DownloadCommandTests.Asks_for_one_line_per_progress_update` | [x] |
| 2 | the fixture's lines that are not progress lines (`[youtube]`, `[info]`, `[download] Destination:`, `[Merger]`, `Deleting original file ...`) | each is fed | each is logged, at Information | `Logs_every_line_that_is_not_progress` | [x] |
| 3 | the first file's progress lines from the fixture: 0.5, 1.6, 3.7, 7.9, 16.3, 33.0, 66.6, 100.0 % | they are fed in order | only 16.3, 33.0, 66.6 and 100.0 are logged (each is the line that reaches the next 10 percent above the last logged one) | `Logs_the_line_that_reaches_each_next_ten_percent` | [x] |
| 4 | the finished line `[download] 100% of  190.70KiB in 00:00:00 at 252.45KiB/s` | it is fed right after the logged `100.0%` line | it is logged | `Logs_the_finished_line_of_each_file` | [x] |
| 5 | the second file's `[download] Destination: ....f140.m4a` after the first file reached 100 % | its progress lines 0.3 … 100.0 % and its finished line are fed | counting starts again at 0: 10.3, 20.9, 42.0, 84.4, 100.0 and the finished line are logged | `Counts_again_for_each_file` | [x] |
| 6 | the whole fixture | every line is fed in order | exactly 26 of its 34 lines are logged, in their order (the 15 other lines, 5 progress lines of the first file and 6 of the second) | `Thins_a_real_download_to_twenty_six_lines` | [x] |
| 7 | made-up progress lines 9.9, 10.0, 10.1, 19.9, 20.0 % (edge: small steps) | they are fed | only 10.0 and 20.0 are logged | `Logs_one_line_per_ten_percent_with_small_steps` | [x] |
| 8 | made-up progress lines 5.0, 95.0, 99.0, 100.0 % (edge: a jump over several steps) | they are fed | 95.0 and 100.0 are logged, each once; 99.0 is not | `Logs_one_line_for_a_jump_over_several_steps` | [x] |
| 9 | stderr lines from `stderr-unknown-playlist.txt` and `stderr-network.txt` (failure case) | each is fed as stderr | every line is logged: a `WARNING:` line at Warning, an `ERROR:` line at Error, any other line at Information; a `WARNING:` or `ERROR:` line never counts as progress | `Logs_warnings_and_errors_at_their_level` | [x] |
| 10 | a running download (by hand) | `docker compose logs -f api` is followed | the command line is logged first with the job id, then every line, each with the job id, as `yt-dlp` prints it. There is no single block of output at the end, on success or on failure | manual | [ ] |

## Approach

1. `ReelNest.Api/Modules/Acquisition/DownloadCommand.cs` (new): a static `Build(url, formatSelector, outputTemplate, downloadArgs)` that returns today's command string plus `--newline`, like `Discovery/ManifestCommand.cs`. `DownloadService` calls it (example 1).
2. `ReelNest.Api/Modules/Acquisition/DownloadLogLines.cs` (new, plain class, one per download): `LogLevel? Output(string line)` and `LogLevel? Error(string line)` (null means skip). The 10-percent counter starts again on each `[download] Destination:` line. It takes a lock, because stdout and stderr are pumped at the same time (examples 2-9).
3. `ReelNest.Api/Modules/Acquisition/DownloadService.cs`: `DownloadSelectedStreamsAsync` gets the job id as its first parameter. It logs `Running yt-dlp for download {JobId}: {Command}` before it starts. It passes `onOutput` and `onError` callbacks that log `yt-dlp {JobId}: {Line}` at the level `DownloadLogLines` gives. The `StringBuilder` and the one-block "yt-dlp completed" log go.
4. `ReelNest.Api/Modules/Acquisition/StreamDownloadBackgroundService.cs`: passes `request.JobId`.
5. Tests: `ReelNest.Api.Tests/Acquisition/DownloadCommandTests.cs` and `DownloadLogLinesTests.cs`, plus the two fixtures already saved.
6. Docs: `docs/dev/reference.md`, only if it describes the download logging (search "log"). Add R94 to domain.md (done in slice-new).

## Manual check

- [ ] Start a short download from the format picker and follow `docker compose logs -f api`. The `Running yt-dlp for download <job id>: yt-dlp --js-runtime node ... --newline ...` line comes first. Then the `[youtube]` and `[info]` lines, then `Destination`, progress at about every 10 % and the `100% ... in ...` line for each file, then `[Merger]`. Every line carries the same job id and appears while the download runs, not in one block at the end.
- [ ] A download that fails (for example with cookies made invalid in a copy, or a format id that no longer exists) shows its `ERROR:` line at error level with the job id, as it comes.

## Notes

- Checked in the container (2026-12-16, Visual Studio's `dockercompose2890841199381434548-api-1`, `yt-dlp` 2026.12.12): this was the one download the roadmap row allows, `jNQXAC9IVRw` (19 s), `-f 160+140`, the `DownloadService` arguments (cookies, user agent, `--rate-limit 2M`, `--sleep-requests 1`, `--retries 6`, `--fragment-retries 6`) plus `--newline`, output under `/tmp/reelnest-file11/`. It ended by itself, exit 0. Its stdout is saved in `Fixtures/download-output.txt`, its stderr (empty) in `Fixtures/download-stderr.txt`.
  - With `--newline`, progress lines go to stdout: `[download]   7.9% of  190.70KiB at    1.77MiB/s ETA 00:00`. Each file ends with the finished line `[download] 100% of  190.70KiB in 00:00:00 at 252.45KiB/s`.
  - `[Merger] Merging formats into "..."` goes to stdout, and so do the two `Deleting original file ... (pass -k to keep)` lines, which have no `[...]` prefix.
  - `[youtube] Sleeping 1.0 seconds ...` lines come from `--sleep-requests`.
- The night guard refused `rm` inside the container, so the merged 19-second file `/tmp/reelnest-file11/Me at the zoo.[jNQXAC9IVRw].mp4` (about 500 KB) is still in the container's `/tmp`. It goes away when the container is recreated.
- Decided overnight: progress lines are thinned to the line that reaches the next 10 percent of each file, plus the 100 % finished line; every other line is always logged. Source: the roadmap row's "Decided before the night run (2026-12-16)" note. Reading of that note: after a jump (e.g. 5 % to 95 %), the next logged line is the one at or above the next multiple of 10 above the last logged percent. The counter starts again on each `Destination:` line, so it counts per file.
- Decided overnight: stderr lines are logged at the level their prefix gives (`WARNING:` at Warning, `ERROR:` at Error, others at Information), stdout lines at Information. Source: the row asks for warnings and errors to be logged and names no level; this keeps them findable with the existing log levels and adds no setting.
- Implementation: examples 4, 6, 7 and 8 passed as soon as they were written. Example 4 passed because the progress pattern needs `ETA`, so the finished line is never thinned. Examples 6–8 are edge cases of the rule that examples 3 and 5 put in place. The job id is the existing `string JobId` of `QueuedStreamDownloadRequest`.
- Open manual check (overnight): example 10 / manual checks above. Follow `docker compose logs -f api` during a real download (`Running yt-dlp for download <job id>` first, lines while it runs, `ERROR:` at error level on a failing download).
- Open manual check (overnight): compare the logged lines of a real download through the app with the fixture (manual check above).
- Reviewer note: `DownloadLogLines.cs` 13-14: the progress pattern `% of .* ETA ` also matches the fragment and estimated-size forms (`... 50.0% of ~ 10.00MiB at ... ETA 00:10 (frag 3/20)`), so those lines are thinned too. "Out of scope" says they are logged as they come, not thinned. The current behaviour is arguably better; say which one is meant before FILE-12 copies the rule.
- Reviewer note: `DownloadLogLines.cs` 441-456 (diff): the lock never sees contention (only `Output` touches `_nextPercent`, called one line at a time; `Error` is stateless). Harmless, but the remark "stdout and stderr are pumped at the same time, so it takes a lock" suggests shared state that does not exist.
- Reviewer note: if yt-dlp reports a lower percent for the same file without a new `Destination:` line (a retry or resume), nothing is logged until the old next step is passed. Fine for a log; FILE-12's parser should not inherit this.
- Reviewer note: `DownloadCommandTests.cs` 233: `Assert.Contains(downloadArgs, command)` uses the default `YtDlpOptions`, so it only means something while those defaults are non-empty (they are today). The argument order is not asserted.
- Reviewer note: `DownloadService.cs` 48: the logged command includes the cookies file path and the user agent. Not secrets, but they now appear in every download's log.
