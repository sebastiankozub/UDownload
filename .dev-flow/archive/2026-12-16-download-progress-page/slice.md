# download-progress-page: download jobs and their progress on "Downloaded files"

Status: done
Roadmap: FILE-13 `download-progress-page` (M5). The API part is FILE-12 `download-progress` (done).

## Goal

The user can follow, on "Downloaded files", every queued, running, finished or failed download with its progress (percent, size, speed, time left) as it changes, and finds the file list refreshed when a download finishes.

## Out of scope

- Any API change: the page reads `GET api/Downloads/stream` as FILE-12 built it (R95, R96).
- Following the jobs while the page is closed, or a stream reopened by itself after `done`: a download queued while the page is open (from another tab) shows after Refresh or on the next visit (see Notes).
- The video's title or thumbnail on a job row (a job only carries the video id and formats), a link to the file of a finished job.
- Cancelling, retrying or dropping jobs (FILE-8), parallel downloads (FILE-7).
- One percent for the whole job: the row shows the current file's percent and which file it is (R96).
- Formatting `yt-dlp`'s size, speed and ETA: shown as the API sends them.
- A progress display on the search pages where the download is queued.

## Domain

- **Download job**, **Download progress** (`domain.md`, FILE-12); R95 (every signed-in user sees every job, queue order), R96 (progress per file, `file` is 1 or 2).
- New rule **R97** (added to `domain.md`): "Downloaded files" follows the download jobs while it is open: opening the page or Refresh opens `api/Downloads/stream` again (closing the previous one) and replaces the jobs shown; leaving the page closes it. The rows show the running job first, then the queued ones in queue order, then the ended ones, the last queued first. When a job this stream showed queued or running turns `finished`, the file list, the folder sizes (while grouped, R93) and the disk space are read again; a job first received finished, or a failed one, reads nothing.
- Touches R14's pattern (a root `*Session` keeps the page's state), R91 (nothing admin-only here: every user sees the jobs).

## Examples = tests

Job shape (FILE-12): `{ id, videoId, videoFormatId, audioFormatId, state, file, percent, size, speed, eta, error }`.

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | a running job, video `160` + audio `140`, file 1, percent 16.3, size `190.70KiB`, speed `1.86MiB/s`, ETA `00:00`; the same at file 2; a job with only video `18` at file 1, percent 42, no speed and no ETA; a running job at file 0, percent null | each is described | `file 1 of 2 · 16.3% of 190.70KiB at 1.86MiB/s · 00:00 left`; `file 2 of 2 · …`; `42% of …` (no "file 1 of 1", the missing parts dropped); `starting` | `formatting.spec.ts` "describes a running download job" | [x] |
| 2 | a queued, a finished and a failed job (error `ERROR: video unavailable` then a second stderr line) | each is described | `waiting`; `finished`; `failed: ERROR: video unavailable` (only the error's first line; the whole error is the row's tooltip) | `formatting.spec.ts` "describes a waiting, finished or failed download job" | [x] |
| 3 | jobs in queue order: finished A, failed B, running C, queued D, queued E | the rows are ordered | C, D, E, B, A (R97) | `download-jobs.spec.ts` "puts the running job first, then the queued ones, then the ended ones last queued first" | [x] |
| 4 | the page with 3 files | it opens | a stream opens at `<apiUrl>/Downloads/stream`; its messages (A finished, C running at 16.3%) show two job rows with their descriptions; a later message for C at 33.0% replaces C's row, not a third row; with no jobs at all the "Downloads" section is not shown | `downloads-list.component.spec.ts` "download jobs (R97)" › "shows each job from the stream and updates it in place" | [x] |
| 5 | the page following running job C, grouped by video | C arrives `finished` | the files and the folder sizes are read again once and the disk space is requested; the row says `finished` | "… reads the files again when a job it saw running finishes" | [x] |
| 6 | the page | the stream's first messages bring job A already `finished`, then failed job B changes from running to `failed` | the files are not read again, the disk space is not requested | "… reads nothing for a job first seen finished or a failed one" | [x] |
| 7 | 3 files; jobs: C running, D and E queued | the bottom bar is read; then every job ends (C finished, D and E failed) and `done` arrives | `3 files · 1 downloading · 2 waiting`; after `done`: `3 files` (the stream is closed); with the stream failing instead (error before `done`): `3 files · Downloads stream failed.` | "… sums up the jobs in the bottom bar" | [x] |
| 8 | the page with an open stream | Refresh is clicked; then the page is left | Refresh closes the stream and opens a new one, the rows come from the new stream only; leaving closes it | "… opens the stream again on Refresh and closes it on leaving" | [x] |
| 9 | a real merge download queued from Video search, then "Downloaded files" open | the download runs | the row's percent moves live for file 1, again for file 2, then `finished`, and the new file appears in the list without Refresh; a failed download shows `failed: …` | by hand (open manual check) | [ ] |

## Approach

1. `ReelNest.Web/src/app/service/reelnest-api.service.ts`: `DownloadJob` interface (state `'queued' | 'running' | 'finished' | 'failed'`), `getDownloadsStreamUrl()` returning `${baseUrl}/Downloads/stream`.
2. `ReelNest.Web/src/app/formatting.ts` (+ spec): `describeJob(job)` (examples 1, 2).
3. `ReelNest.Web/src/app/downloads-list/download-jobs.ts` (new, + spec): plain `DownloadJobs` list: `clear()`, `receive(job)` (replace by id; returns whether a job seen queued or running turned finished), `rows()` in R97's order, `summary()` (`1 downloading · 2 waiting`, empty when nothing is active) (examples 3 to 7).
4. `ReelNest.Web/src/app/downloads-list/downloads-list-session.ts`: inject `ReelNestApiService`, `NgZone`, `EVENT_SOURCE`; a `SearchStream<DownloadJob>` with words `{ running: 'Following downloads...', name: 'Downloads', items: 'job(s)' }`; `followJobs(onFinished)`, `stopJobs()`, `jobs`, `jobsStatus()` (the summary while the stream is fine, its failure message when it failed).
5. `downloads-list.component.ts` / `.html` / `.css`: follow on `ngOnInit` and in `refresh()`, stop in `ngOnDestroy`; on a finished job: `loadFiles()`, `loadFolderSizes()` when grouped, `diskSpace.request()`; a "Downloads" section above the filters (one line per row: video id, formats `160+140`, `describeJob`, the error as `title`), shown when there are jobs; `statusMessage()` appends `jobsStatus()` (examples 4 to 8).
6. `downloads-list.component.spec.ts`: provide `EVENT_SOURCE` with `FakeStream` (existing tests would otherwise open a real `EventSource`).
7. Docs: `docs/dev/reference.md` (`/downloads` screen line), `docs/user/using.md` (drop "There is no progress display yet", say where progress shows), `docs/dev/known-gaps-and-bugs.md` (line 9's pointer to FILE-12 for status and progress: done), `.dev-flow/domain.md` (R97 already added).

## Manual check

- [ ] Main checkout, app running: queue a merge download (video + audio) from Video search, open "Downloaded files": the job row shows `file 1 of 2 · N% of … at … · … left` moving live, then `file 2 of 2`, then `finished`; the new file appears in the list without Refresh, the disk space in the top bar changes; the bottom bar shows `… · 1 downloading` then only the file count.
- [ ] Queue two downloads: the second shows `waiting` under the running one.
- [ ] A failing download (e.g. `YtDlp:DownloadTimeoutSeconds` small): the row shows `failed: …` with the full error in its tooltip; the list is not read again.
- [ ] On a phone: the Downloads section fits (rows wrap, nothing cut).

## Notes

- Decided overnight: every signed-in user sees every job on the page, no admin-only part, because the roadmap rows FILE-12 and FILE-13 say so ("every user sees every job"; decision 003, files are shared).
- Decided overnight: the stream runs only while the page is open; opening the page or Refresh opens it again, and after `done` it stays closed (as `SearchStream` does, so `EventSource` does not reconnect). A download queued from another tab while the page is open shows after Refresh. Because the row promises live progress "on Downloaded files" through `SearchStream`, whose `done` closes the stream, and downloads are queued from other pages, so opening the page catches them.
- Decided overnight: rows in R97's order (running, queued, then ended last queued first) instead of the API's queue order, because FILE-12's notes leave the order to FILE-13 ("FILE-13 can sort or format as it likes") and with up to 50 ended jobs the running one would otherwise sit at the bottom.
- Decided overnight: size, speed and ETA shown as `yt-dlp` prints them, because FILE-12 decided to keep them unconverted for the page to show.
- Decided overnight: a failed job shows its error's first line, the whole error in the tooltip, because FILE-12's review notes that the error holds up to 20 stderr lines.
- Decided overnight: the file list is read again only for a job this stream saw queued or running turning `finished`, because the row asks for a refresh "when one finishes" and the files are read anyway when the page opens.
- Examples approved overnight (night run rules). I checked them against R91, R93, R95, R96 and decision 003; none expects what a rule rules out.
- `yt-dlp` check: none needed: the slice reads the API of FILE-12, whose stream is tested; no `reelnest-api` container was running (only Visual Studio's `dockercompose…-api-1`).
- Implementation: the stream's failure text is `SearchStream`'s: `Downloads stream failed.` when the stream breaks before any message, `Stream closed after N job(s).` after some (N counts messages, i.e. job updates). The `failed` named event, if the API ever sends one, shows `Downloads failed: …`.
- `downloads-refresh.spec.ts` and `remove-empty-folders.spec.ts` also create the page: they now provide `EVENT_SOURCE` with `FakeStream` too, so no spec opens a real `EventSource` (setup only, no assertion changed).
- Open manual check (overnight): example 9 and the four items under **Manual check** (live percent for file 1 and 2 of a merge, `finished` and the new file without Refresh, `waiting` under the running one, a failed download's `failed: …` and tooltip, the section on a phone). They need the running app and a real download.
- FILE-12 review notes that touch this page: a skipped `has already been downloaded` file leaves `file` at 0 and percent null (the row says `starting` until `finished`); fragment downloads may leave the percent at 0. Both stay as they are here; the manual checks in `docs/dev/manual-checks.md` 4e cover the parser.
- Review note: `readLibrary()` → `loadFiles()` clears `cleanResult`, `cleanError` and `deleteError`, so a download finishing while the page is open wipes an admin's "Removed N empty folders" or "Could not delete x" message without a click. Consider a reload that keeps them.
- Review note: nothing cancels or orders overlapping `getDownloadedFiles()` calls (page opening plus a job finishing, or two jobs finishing close together); an older response arriving last overwrites the newer list. Small risk; `switchMap` or a request counter would remove it.
- Review note: when the stream breaks after some messages, the rows stay frozen at their last state and the bottom bar says `Stream closed after N job(s).` where N counts updates, not jobs. Wording like `Downloads stream closed; Refresh to follow again.` would be clearer.
- Review note: `SearchStream` closes on any `onerror`, so a short network blip stops following until Refresh (the "no reconnect" decision); only the stream failure text tells the user.
- Review note: `download-jobs.spec.ts` covers only example 3; `receive()`'s return value and `summary()` are tested only through the component spec. Two small plain specs would pin the rule where it lives.
- Review note: the `count` getter in `download-jobs.ts` is never used.
- Review note: `formatting.ts` imports the API service module for the `DownloadJob` type; `import type` or a neutral home for the type would keep it type-only.
- Review note: while a finished job reloads the files, `statusMessage()` shows `Loading files...` and briefly hides the jobs summary (harmless).
- Review note: `describeJob` shows `file N of 2` only when both a video and an audio format id are set; a job with only an audio format shows no file part.
- Open manual check (overnight) is listed in `docs/dev/manual-checks.md` section 4f.
