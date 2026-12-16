# clear-download-queue: clear the download queue

Status: done
Roadmap: FILE-8 (M5)

## Goal

An admin can drop every waiting download at once with a Clear queue button next to the disk space in the top bar; the one downloading now finishes.

## Out of scope

- Cancelling or stopping the running download (killing `yt-dlp` can damage the cookie file, R21).
- Dropping a single waiting download, reordering the queue.
- Showing dropped jobs anywhere (they leave the list, they are not `failed`); a "dropped" state.
- Parallel downloads, refusing a duplicate queue entry (FILE-7, `later`).
- Any change for `user` role users beyond the 403 and the hidden button; no new setting.
- A live waiting count in the top bar: it is read at fixed moments (see Approach), not streamed.

## Domain

- **Download job**, **waiting download** (a `queued` job), **clearing the queue** (added to `domain.md`).
- R95 (jobs in memory, queued and running never dropped by the 50-ended limit), R96 (the stream, `done` once
  nothing is queued or running), R97 (the page follows the stream), R91 (admin-only actions: the button shows
  only once `Account/me` says admin; in `none` mode the Owner is admin).
- New **R98**: only an admin clears the queue (403 for a `user`); jobs `queued` at that moment leave the list
  and never start; running and ended jobs stay; the stream sends `event: dropped` `{ "id" }` per dropped job.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | jobs `a` taken by the background service (`Started(a)`, running), `b` and `c` queued, `d` finished | `DownloadJobs.DropQueued()` | returns `b`, `c`; the list is `a` (still running, it finishes), `d`; each subscriber gets a drop for `b` and for `c`, nothing for `a`, `d` | `DownloadJobsTests.Drops_only_the_waiting_jobs` | [x] |
| 2 | no job queued (one running, one failed) | `DropQueued()` | returns nothing; list and subscribers unchanged | `DownloadJobsTests.Dropping_with_nothing_waiting_changes_nothing` | [x] |
| 3 | `b` queued, then dropped (its request still sits in the queue channel) | the background service dequeues `b` (`Started(b)`) | `Started` answers false; `b` is not listed, nothing is sent, `DownloadService` is never called for it | `DownloadJobsTests.A_dropped_job_never_starts` | [x] |
| 4 | `none` mode (the Owner is admin), two jobs queued in `DownloadJobs` | `DELETE api/Downloads/queued` | 200 `{ "dropped": 2 }`; `GET api/Downloads` lists neither | `ClearDownloadQueueTests.An_admin_drops_the_waiting_jobs` | [x] |
| 5 | `local` mode, a member (`user`), one job queued | `DELETE api/Downloads/queued` | 403; the job is still queued | `ClearDownloadQueueTests.A_member_gets_403_and_nothing_is_dropped` | [x] |
| 6 | an open `GET api/Downloads/stream` that sent `b` and `c` queued (nothing running) | the queue is cleared | the stream sends `event: dropped` `{"id":"b"}` and `{"id":"c"}`, then `event: done` | `DownloadsEndpointTests.Stream_sends_each_dropped_job_then_done` | [x] |
| 7 | the web `DownloadJobs` holds `a` running, `b` queued; the page's stream is open | a `dropped` event for `b` (and one for an unknown id) | `b` leaves the rows; summary `1 downloading`; the unknown id changes nothing | `download-jobs.spec.ts` "drops a job", `downloads-list.component.spec.ts` (session passes `dropped`) | [x] |
| 8 | top bar: `Account/me` admin and `GET api/Downloads` with 2 queued / with none; a member | the top bar shows | admin: Clear queue next to the disk space, enabled / disabled; member: no button and `api/Downloads` not read for it | `app.component.spec.ts` "clear queue button" | [x] |
| 9 | admin, button enabled | click Clear queue | `api/Downloads` read again; the dialog asks "Drop 2 waiting downloads? The one downloading now finishes." (1: "Drop 1 waiting download? ..."); Drop sends `DELETE api/Downloads/queued` and reads the count again; Cancel sends nothing; read again with 0 waiting: no dialog, button disabled | `app.component.spec.ts` "clear queue asks first" | [x] |
| 10 | the format picker | a download is queued successfully | the top bar reads its counts again (`DiskSpaceRefresh.request()`) | `file-quality-picker.component.spec.ts` "queueing refreshes the top bar" | [x] |

## Approach

1. `ReelNest.Api/Modules/Acquisition/DownloadJobs.cs`: `DropQueued()` (under the lock: removes the `queued`
   jobs, returns their ids, sends a drop to each subscriber); `Started(id)` returns `bool` (false when the job
   is not listed or not `queued`). Subscriber messages become "job changed" or "job dropped" (e.g. a small
   record carrying the job or the dropped id). Tests in `ReelNest.Api.Tests/Acquisition/DownloadJobsTests.cs`.
2. `StreamDownloadBackgroundService.cs`: skip a request when `Started` answers false (log it at Information).
3. `DownloadsController.cs`: `[HttpDelete("queued")]` with `[Authorize(Roles = "admin")]` (literal, as the row
   decided; `AccountClaims` is outside Accounts' `Contracts`), answers `{ dropped: n }`; `Stream` writes
   `event: dropped` with `{"id":...}` and removes the id from `going`. New
   `ReelNest.Api.Tests/Acquisition/ClearDownloadQueueTests.cs`; stream test in `DownloadsEndpointTests.cs`;
   route and OpenAPI snapshots in `ReelNest.Api.Tests/Architecture/` updated.
4. Web: `service/reelnest-api.service.ts` `clearDownloadQueue()` (`DELETE Downloads/queued`) and
   `getDownloads()` if missing; `downloads-list/download-jobs.ts` `drop(id)`; `downloads-list-session.ts`
   passes the `dropped` event (SearchStream's `onEvent`) to it.
5. `app.component.ts` / `.html` / `.css`: for an admin only, the waiting count read from `GET api/Downloads`
   when the disk space is read (page chosen, `DiskSpaceRefresh`) and after a clear; the Clear queue button after
   the disk space; new `confirm-clear-queue-dialog.component.*` (pattern of
   `downloads-list/confirm-remove-empty-folders-dialog.component`), declared in `app.module.ts`.
6. `file-quality-picker/file-quality-picker.component.ts`: `DiskSpaceRefresh.request()` after a queued download.
7. Docs: `docs/dev/reference.md` (`DELETE /api/Downloads/queued`, the `dropped` event, the top bar),
   `docs/user/using.md` (Clear queue), R98 "tested" column.

## Manual check

- [ ] As admin (`none` mode), queue three short downloads: Clear queue is enabled next to the disk space; click it,
  the dialog says "Drop 2 waiting downloads? ..." (or 3 if none started yet); Drop: the running one finishes,
  "Downloaded files" (open in another tab) drops the two waiting rows at once and its stream ends after the
  running one; the button turns disabled.
- [ ] Cancel in the dialog leaves the queue as it was.
- [ ] As a member in `local` mode: no Clear queue button.
- [ ] On a phone width the button still fits in the top bar.

## Notes

- No `yt-dlp` behaviour involved: nothing checked in the container.
- Decided overnight: admin only through `DELETE api/Downloads/queued` with `[Authorize(Roles = "admin")]`, 403 for a
  `user`, no button for them, disabled when nothing waits, the dialog text and Drop / Cancel, dropped jobs leave the
  list, because the roadmap row FILE-8 ("Decided before the night run (2026-12-16)") says so.
- Decided overnight: an open stream learns of a drop through `event: dropped` with `{ "id" }`, because R96 ends the
  stream only once nothing is queued or running (a dropped job never changes again, so the stream must hear it left)
  and the row says dropped jobs leave the list rather than show as failed; no new job state.
- Decided overnight: the top bar reads the waiting count with `GET api/Downloads` at the moments it reads the disk
  space, after a queued download and after a clear, and once more on click so the dialog's N is fresh, because the row
  wants the button disabled when nothing waits and no stream is open outside "Downloaded files" (R97); a live count is
  out of scope.
- Decided overnight: N = 1 reads "Drop 1 waiting download? The one downloading now finishes." (plain singular of the
  row's text).
- Decided overnight: the requests still in the `StreamDownloadQueue` channel are not removed; the background service
  skips a request whose job is no longer queued (`Started` false). A drop and a start run under `DownloadJobs`' lock,
  so a job is either dropped or running, never both (lessons: a rule checked on what was just read races).
- 10 examples; the real queue in the browser is the manual check.
- Implemented overnight: subscribers now get a `DownloadJobChange` (a changed job or a dropped id); the existing
  `DownloadJobsTests` helper reads `.Job` from it. Examples 2 and the member half of 8 passed at once against the
  empty stubs (nothing dropped / no button): they guard against regressions rather than drive code.
- Implemented overnight: the Clear queue button appears only once `GET api/Downloads` has answered for an admin (hidden
  while unknown or when the call fails), so the top bar of a member or of a failed read is unchanged; it stays on phone
  widths, where the disk space is hidden (CSS narrows its padding like Sign out). The dialog lives in
  `src/app/confirm-clear-queue-dialog.component.*` (app-level, next to `AppComponent`).
- Open manual check (overnight): as admin (`none` mode) queue three short downloads; Clear queue is enabled; the dialog
  says "Drop 2 waiting downloads? ..." (or 3); Drop: the running one finishes, an open "Downloaded files" drops the
  waiting rows at once and its stream ends after the running one; the button turns disabled.
- Open manual check (overnight): Cancel in the dialog leaves the queue as it was.
- Open manual check (overnight): as a member in `local` mode, no Clear queue button.
- Open manual check (overnight): on a phone width the button still fits in the top bar.
- Reviewer note (open): example 3 says `DownloadService` is never called for a dropped job, but only `DownloadJobs.Started` returning false is tested; the skip in `StreamDownloadBackgroundService.cs:39-46` has no test of its own (a background-service test with a fake queue would cover it).
- Reviewer note (open): `AppComponent.clearQueue()`: the button stays enabled while the fresh `GET api/Downloads` is in flight and while the dialog is open; a quick double click can open two dialogs and send two DELETEs (harmless, the second drops 0). A busy flag would guard it.
- Reviewer note (open): `AppComponent.me` is `shareReplay(1)` of `getMe()` with `catchError(() => of(null))`: if `Account/me` fails once, the Clear queue button stays hidden until a page reload (as `currentUser` already behaved).
- Reviewer note (open): `DownloadQueueCleared` sits in `DownloadsController.cs`; fine for a one-field response, in case the module keeps its DTOs elsewhere.
- Reviewer note (open): the 403 for a `user` comes from the role attribute and carries no problem `detail` (`StorageController` and `ThemesController` answer "Only admins can ..."); the web client does not show it, so no user impact.
- Fixed at close: `DownloadQueueCleared` in `reelnest-api.service.ts` moved above the `DownloadJob` JSDoc.
