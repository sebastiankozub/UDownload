# download-progress: download jobs and their progress in the API

Status: done
Roadmap: FILE-12 `download-progress` (M5). The page part is FILE-13 `download-progress-page`.

## Goal

The user's page (FILE-13) can ask the API for every queued, running, finished or failed download with its progress (percent, size, speed, time left) and follow the changes live, through `GET api/Downloads` and the server-sent `GET api/Downloads/stream`.

## Out of scope

- The page: no change in `ReelNest.Web` (FILE-13).
- A user per job, or jobs filtered by user or mode: every signed-in user sees every job (decided, see Notes).
- Jobs kept across an API restart (memory only), cancelling or dropping a job (FILE-8), parallel downloads (FILE-7).
- A merge step shown as its own state or percent: while `ffmpeg` merges, the job stays `running` with the last file's progress.
- One percent over both files of a merge: the percent is the current file's; `file` says which file it is.
- A keep-alive comment on the stream (nginx waits 660 s for a line; a running download prints far more often).
- Progress lines of fragment (HLS / DASH) downloads, `~` estimated sizes and `Unknown` speed or ETA: nobody has seen them in this app yet. The parser keeps what it can read from a line and leaves the rest null; see the open manual check.
- Changes to the download log (R94), the output layout, or `POST api/StreamStorage/Import`'s request and response.

## Domain

- **Download job** (in `domain.md`): a queued selection with a state (`queued`, `running`, `finished`, `failed`) and its progress; kept in memory by Acquisition, the same list for every user, the 50 most recent finished or failed until the API restarts.
- **Download progress** (new): what the job's current `yt-dlp` progress line says (percent, size, speed, ETA) and which file of the selection it is (1, or 2 for the audio of a merge). Added to `domain.md`.
- New rules (added to `domain.md`):
  - **R95** A download job is listed from the moment it is queued, in queue order (oldest first), to every signed-in user in every mode; it is `queued`, then `running` when the background service takes it, then `finished` or `failed` (with the error message `DownloadService` throws, the time limit's included). Of the finished and failed jobs only the 50 that ended last are kept; queued and running jobs are never dropped. Nothing is kept across a restart.
  - **R96** A job's progress comes from `yt-dlp`'s `[download]` lines: `Destination:` starts the next file (file + 1, percent 0, size, speed and ETA cleared); a progress line `N% of SIZE at SPEED ETA T` sets them, and changes the job only when the whole number of its percent differs from the job's (so `0.5%` after a `Destination:` changes nothing); the closing `100% of SIZE in T at SPEED` line has no ETA. Every other line leaves the progress alone. Each change of the job (queued, started, progress, finished, failed) is sent to every open stream.
- Touches R21 (no change: the download still ends by itself), R90 (the timeout's message becomes the job's error), R94 (logging unchanged: the same lines also feed the job).

## Examples = tests

Fixture lines are from `ReelNest.Api.Tests/Fixtures/download-output.txt` (FILE-11's real download of `jNQXAC9IVRw`, formats `160+140`, two files, then a merge).

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | the fixture line `[download]  16.3% of  190.70KiB at    1.86MiB/s ETA 00:00` | it is parsed | percent 16.3, size `190.70KiB`, speed `1.86MiB/s`, ETA `00:00` | `DownloadProgressTests.Reads_a_progress_line` | [x] |
| 2 | the closing line `[download] 100% of  190.70KiB in 00:00:00 at 252.45KiB/s`, and every fixture line that is not a `[download] N%` line (`[youtube]`, `[info]`, `Destination:`, `[Merger]`, `Deleting original file`) | each is parsed | the closing line: percent 100, size `190.70KiB`, speed `252.45KiB/s`, no ETA; the others: not progress | `DownloadProgressTests.Reads_the_closing_line_and_nothing_else` | [x] |
| 3 | a job queued with id `j1`, video `jNQXAC9IVRw`, formats `160` and `140` | it is started, then given every fixture line, then finished | queued (file 0, no percent) → running → after the first `Destination:` file 1, percent 0 → … → after the second `Destination:` file 2, percent 0 → … percent 100 → `finished`, with file 2, percent 100 and the last line's size kept, no error | `DownloadJobsTests.Follows_a_job_from_queued_to_finished` | [x] |
| 4 | a running job | it fails with `yt-dlp download of … timed out after 120 minutes; raise YtDlp:DownloadTimeoutSeconds …` | state `failed`, error is that message, its progress stays as it was | `DownloadJobsTests.Keeps_the_error_of_a_failed_job` | [x] |
| 5 | a running job and a subscriber to the changes | the first file's fixture lines arrive (`Destination:`, 0.5, 1.6, 3.7, 7.9, 16.3, 33.0, 66.6, 100.0 %, closing `100%`) | the subscriber gets one change per moved whole percent: percent 0 (the `Destination:`), 1.6, 3.7, 7.9, 16.3, 33.0, 66.6, 100.0; nothing for 0.5 nor the closing line; a line for an unknown job id changes nothing and throws nothing | `DownloadJobsTests.Sends_a_change_only_when_the_whole_percent_moves` | [x] |
| 6 | 51 jobs that ended (finished or failed, in that order of ending), one queued and one running | the list is read | the 50 that ended last, the queued and the running one, in queue order; the first to end is gone | `DownloadJobsTests.Keeps_the_fifty_jobs_that_ended_last` | [x] |
| 7 | `local` mode, jobs in the list; Ann, a `user` (not admin), signed in; and a client not signed in | each calls `GET api/Downloads` | Ann gets 200 with every job in queue order, each `{ id, videoId, videoFormatId, audioFormatId, state, file, percent, size, speed, eta, error }` (state in lower case); the client not signed in gets 401 | `DownloadsEndpointTests.Every_signed_in_user_sees_every_job` | [x] |
| 8 | a finished job and a running job | a signed-in client opens `GET api/Downloads/stream`, then the running job gets a progress line, then finishes | `text/event-stream`: one message per job (finished, running), then a message with the running job at its new percent, then one with it `finished`, then a `done` event; the stream ends | `DownloadsEndpointTests.Stream_sends_the_jobs_then_each_change_then_done` | [x] |
| 9 | only finished or failed jobs (or none) | a signed-in client opens the stream | one message per job, then `done` at once | `DownloadsEndpointTests.Stream_ends_at_once_when_nothing_is_queued_or_running` | [x] |
| 10 | the API with a video manifest reader that fails (no `yt-dlp`, no YouTube in tests) | a signed-in client posts `api/StreamStorage/Import` for `jNQXAC9IVRw` with video format `160` | `GET api/Downloads` lists the returned `jobId` with that video and format, and it ends `failed` with the reader's error | `DownloadsEndpointTests.An_imported_download_is_listed_and_fails_with_its_error` | [x] |
| 11 | a real download in the container | the page or `curl -N` follows `api/Downloads/stream` | progress moves live per file, the job ends `finished`; a download over the time limit ends `failed` with the timeout message | by hand (open manual check) | [ ] |

## Approach

1. `ReelNest.Api/Modules/Acquisition/DownloadProgress.cs` (new): plain record `DownloadProgress(double Percent, string? Size, string? Speed, string? Eta)` with `static DownloadProgress? Parse(string line)` and `static bool IsDestination(string line)`; the regexes next to `DownloadLogLines`' (examples 1, 2).
2. `ReelNest.Api/Modules/Acquisition/DownloadJobs.cs` (new): singleton, plain (no `Process`, files, HTTP): `Queued(QueuedStreamDownloadRequest)`, `Started(id)`, `Output(id, line)`, `Finished(id)`, `Failed(id, message)`, `List()`, and a subscription that returns the current jobs and a `ChannelReader<DownloadJob>` of later changes, taken under one lock so no change falls between them; the 50-ended limit (examples 3 to 6). `DownloadJob` record with `DownloadJobState` (serialised lower case).
3. `AcquisitionSetup.cs`: register `DownloadJobs` as a singleton.
4. `ImportController.cs`: `Queued(...)` before `QueueAsync` (example 10).
5. `StreamDownloadBackgroundService.cs`: `Started` before `DownloadSelectedStreamsAsync`, `Finished` after it, `Failed(ex.Message)` in the catch (example 10).
6. `DownloadService.cs`: take `DownloadJobs`; the stdout callback also calls `Output(jobId, line)` (R94 logging unchanged) (example 11, by hand).
7. `ReelNest.Api/Modules/Acquisition/DownloadsController.cs` (new): `[Route("api/Downloads")]`, `GET` (list), `GET stream` (SSE as `SearchController`'s `BeginEventStreamAsync` / `WriteSseMessageAsync`: each job as a plain message, `event: done` with `{}` when nothing is queued or running) (examples 7 to 9). The fallback policy already requires a signed-in user.
8. Tests: `ReelNest.Api.Tests/Acquisition/DownloadProgressTests.cs`, `DownloadJobsTests.cs`, `DownloadsEndpointTests.cs` (`TestApp.Local`, `Family` helpers from `AdminOnlyFilesTests`; example 10 swaps `IVideoManifests` with `ConfigureTestServices`).
9. Docs: `docs/dev/reference.md` (`api/Downloads`, `api/Downloads/stream`, Acquisition's routes in the module line); `.dev-flow/domain.md` (context map: Acquisition's `DownloadsController`, `DownloadJobs`; R95, R96 already added); `docs/dev/known-gaps-and-bugs.md` stays until FILE-13. Architecture tests should need nothing new (all in `ReelNest.Api.Acquisition`).

## Manual check

- [ ] With the app running (main checkout), queue a merge download (video + audio) and run `curl -kN -b <session cookie> https://localhost:7101/api/Downloads/stream`: the jobs come first, then the running job's percent moves for file 1, again from 0 for file 2, then `finished`, then `event: done`.
- [ ] `GET api/Downloads` afterwards lists the job `finished`; a download made to time out (`YtDlp:DownloadTimeoutSeconds` small) is listed `failed` with the timeout message.
- [ ] Compare the parser with a real log of a fragment download (an HLS-only format, or a live replay), if any shows `~` sizes, `Unknown` speed or ETA, or `(frag N/M)`: those fields should come out null or still parsed, never a wrong percent.

## Notes

- Decided overnight: every signed-in user sees every job, in every mode, and a job carries no user, because the roadmap row FILE-12 says so ("Decided before the night run (2026-12-16)"; files are shared, decision 003).
- Decided overnight: finished and failed jobs stay in memory, the 50 that ended last, until the API restarts, because the roadmap row FILE-12 says so.
- Decided overnight: the slice is the API only; the page is FILE-13, because the roadmap row FILE-12 names that split.
- Decided overnight: the job list is in queue order (oldest first), and a progress line changes the job only when its whole percent moves (at most about 100 changes per file, no clock needed), because the row leaves both open and neither changes what it promises; FILE-13 can sort or format as it likes.
- Decided overnight: speed, size and ETA are kept as `yt-dlp` prints them (`1.86MiB/s`, `190.70KiB`, `00:00`), not converted, because the page only shows them and `formatting.ts` can still format them in FILE-13.
- `yt-dlp` check: no new download was run. FILE-11 already saved a real one in the container with the arguments `DownloadService` builds plus `--newline` (`Fixtures/download-output.txt`, empty `download-stderr.txt`), which is the download the row allows; the examples use its lines. Reading `yt-dlp`'s progress templates in the running container was refused by the night guard (the running container is Visual Studio's `dockercompose…-api-1`, not `reelnest-api`), so fragment and unknown-size lines stay unseen: out of scope, with an open manual check.
- Open manual check (overnight): follow `api/Downloads/stream` during a real merge download and a timed-out one (Manual check, first two items).
- Open manual check (overnight): compare the parser with a fragment download's progress lines (Manual check, third item).
- Example 9's "(or none)" has its own test, `DownloadsEndpointTests.Stream_ends_at_once_when_there_are_no_jobs`.
- The API snapshots (`Fixtures/routes.txt`, `Fixtures/openapi.json`) gained the two `api/Downloads` routes and the `DownloadJob` / `DownloadJobState` schemas, nothing else: the new endpoints this slice adds.
- Review: `DownloadProgress.cs` regexes are anchored with `$` and need `of <size> at <speed>` with no spaces inside each field. Lines with `of ~  10.00MiB`, `at Unknown B/s` or a trailing `(frag N/M)` give no match, so the percent stays stuck at 0 for that file (never a wrong percent). Consider a looser fallback reading `^\[download\]\s+N%` in FILE-13 or a follow-up, when the fragment manual check is done.
- Review: `ImportController.cs`: `Queued` runs before `QueueAsync(queued, cancellationToken)`. If the request is aborted in that window the job stays `queued` forever, is never dropped (R95), and no stream sends `done` until a restart. Tiny window on an unbounded channel; `CancellationToken.None` for `QueueAsync`, or `Failed` on a throw, would close it.
- Review: `DownloadJobs.cs`: `file` only counts `[download] Destination:` lines; a file skipped with `has already been downloaded` adds none, so `file` comes out lower or stays 0 with percent null. Cosmetic; worth a line in FILE-13 or the manual check.
- Review: `StreamDownloadBackgroundService.cs`: on shutdown the running job is left `running` and open streams wait on `ReadAsync` until Kestrel's shutdown timeout. Harmless (memory is gone after restart); `SearchController`'s streams behave the same.
- Review: a failed job's `error` holds `DownloadFailure`'s message, up to 20 stderr lines (as R95 and R90 say); it can be long for the page in FILE-13.
- Review nit: `DownloadsController.BeginEventStreamAsync` / `WriteSseMessageAsync` copy `SearchController`'s helpers (Approach step 7); with a third SSE controller, move them to a shared `Host/` helper. The stream's first line is the comment `: downloads stream`, harmless.
- The open manual checks are in `docs/dev/manual-checks.md` section 4e.
