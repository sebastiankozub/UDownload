# files-sort-filter: sort and filter the downloaded files

Status: done
Roadmap: FILE-4

## Goal

The user can sort Downloaded files by name, type, size or date, and narrow the list by type, by a size band and by a range of download dates.

## Out of scope

- A name or text filter, and grouping by video (FILE-9).
- A folded filters panel with a summary, as on the search pages: the fields sit in one row above the table and wrap on small screens.
- Keeping the sort and filters after a page reload (they stay until the reload, like the search sessions).
- Sorting or filtering on the server: the endpoint still sends every file, newest first; the browser does the rest.
- Reading the real media type from inside a file (e.g. telling an audio-only `.webm` from a video one in the old root files).

## Domain

- **Folder kind** (new): `audio`, `video` or `merge`, the folder two levels above a file inside a video folder (`<videoId>/<kind>/<quality>/<file>`), also in the older `Title-[id]` folders. Files elsewhere (the old root files, the user's own folders) have none.
- **File type** (new): the folder kind and the MIME type from the extension, separated by a space (`audio video/webm`, `merge video/mp4`); just the MIME type when there is no folder kind. Shown in the Type column.
- **Library view** (new): the sort and the filters of Downloaded files; a root session service keeps them until a reload.
- Rules (new): R37 the folder kind is read only from the place `<folder>/<kind>/<quality>/<file>`; R38 a date filter takes whole days in the browser's local time, both ends included; a From after To lists nothing and says so.
- Library item, Video folder, Info files (R34) unchanged.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | paths `id/audio/q/a.m4a`, `id/merge/q/a.mkv`, `id/video/q/a.mp4`, `Title [id]/merge/q/a.mp4`, `a.webm`, `own/notes/a.mp4`, `audio/a.mp3`, `id/other/q/a.mp4` | the folder kind is read | `audio`, `merge`, `video`, `merge`, none, none, none, none | `FolderKindTests` | [x] |
| 2 | a video folder with an audio file and a root file | `GET StreamStorage/files` | each item carries its folder kind (`audio`, and empty for the root file) | `LibraryListingTests` | [x] |
| 3 | a file with folder kind `audio` and `video/webm`; a root file with `video/mp4` | its file type is asked | `audio video/webm`; `video/mp4` | `library-view.spec.ts` | [x] |
| 4 | files as the server sends them, no sort picked | the list is shown | newest modified first (as today) | `library-view.spec.ts` | [x] |
| 5 | the default order | Name is clicked once, twice, three times | A-Z, then Z-A, then newest first again; Size first gives largest first, Modified first gives newest first, Type first gives A-Z; equal values keep newest first | `library-view.spec.ts` | [x] |
| 6 | files of three file types | the type filter is opened, then one type picked | it offers "Any type" and the types present, sorted, each once; only files of the picked type are listed | `library-view.spec.ts` | [x] |
| 7 | files of 99.9 MB, exactly 100 MB, exactly 1 GB and 1.1 GB (1 MB = 1024 × 1024 bytes) | each size band is picked | under 100 MB: 99.9 MB; 100 MB-1 GB: 100 MB and 1 GB; over 1 GB: 1.1 GB | `library-view.spec.ts` | [x] |
| 8 | files modified (local time) 30 Nov 23:59, 1 Dec 00:00, 9 Dec 23:59, 10 Dec 00:00 | From 1 Dec and To 9 Dec; then only From; then only To; then From 9 Dec and To 1 Dec | the two middle files; From alone keeps everything from 1 Dec; To alone everything up to 9 Dec; From after To lists nothing and says "From is after To" (R38) | `library-view.spec.ts` | [x] |
| 9 | 12 files and filters that leave 3, then filters that leave none | the page is shown | all filters apply together; the bottom bar says "3 of 12 files"; with none left "No files match the filters." and a Clear filters button that resets the filters, not the sort | `downloads-list.component.spec.ts` | [x] |
| 10 | a sort and filters picked | the user leaves Downloaded files and comes back, presses Refresh, or deletes a listed file | the sort and filters stay, the type choices follow the new list, the deleted file goes; a page reload resets everything (reload by hand) | `downloads-list.component.spec.ts`; reload by hand | [x] |

## Approach

1. `UtubeRest/Service/FolderKind.cs` (new, plain static `FromPath`) with `UtubeRest.Tests/FolderKindTests.cs` (new).
2. `UtubeRest/Controllers/StreamStorageController.cs`: `DownloadedFileItem.FolderKind`, filled in `GetFiles`; `UtubeRest.Tests/LibraryListingTests.cs`.
3. `UtubeFront/src/app/service/utube.service.ts`: `folderKind` on `DownloadedFileItem`.
4. `UtubeFront/src/app/downloads-list/library-view.ts` (new): file type, sort cycle (the `VideoList` pattern: header buttons with ▲▼), type / size band / date filters; `library-view.spec.ts` (new).
5. `UtubeFront/src/app/downloads-list/downloads-list-session.ts` (new root service holding the library view).
6. `downloads-list.component.ts/.html/.css/.spec.ts`: sort headers, filter row (`mat-select` for type and size, `matInput type="date"` for From and To, no new module) with Clear filters at its end when a filter is set; the "n of m files" count in the bottom bar.
7. `docs/reference.md` (Downloaded files screen, `files` endpoint field), `.dev-flow/domain.md` (terms, R37, R38).

## Manual check

- [ ] Backend restarted; `/swagger/v1/swagger.json` shows `folderKind` on the files item.
- [ ] Downloaded files: the Type column shows `merge video/mp4` for a new download and `video/webm` for an old root file.
- [ ] Click each header: the ▲▼ mark and the order follow the cycle; the third click returns to newest first.
- [ ] Pick a type, a size band and a date range: the count says "n of m files"; Clear filters brings all back and keeps the sort.
- [ ] Go to Video search and back: sort and filters are still set; reload: they are gone.
- [ ] Delete a filtered file and press Refresh: the filters stay.
- [ ] Phone width (after a reload in the pane, and on a real phone): the filter fields wrap, Name and Size still sort, nothing scrolls sideways; fields sit two to a row; a Type sort shows "Sorted by type ▲" with Newest first.

## Notes

- Checked: `yt-dlp` uses `--no-mtime` by default (`docs/yt-dlp-help.txt`) and `YtService` does not pass `--mtime`, so a file's modified time is when it was downloaded, not the YouTube date. A recent download (`download/AIBv2GEnXlc/merge/...mp4`) has its time from the night it was downloaded (2026-12-09 02:52).
- An opus audio download is saved as `.webm` and its MIME type from the extension is `video/webm`; the folder kind in the file type (`audio video/webm`) is what tells it apart. Old root files keep only the MIME type.
- Answers from shaping: type = folder kind + MIME type; dates = From / To; size = bands; state kept until reload.
- Date inputs: native `<input type="date">` in a `mat-form-field`, so no datepicker module or date adapter is needed.
- Review fixes (`/code-review`): a date compared as text failed for years over 9999, `new Date(year, …)` read years 0-99 as 19xx (`setFullYear` now), the filter row no longer disappears during Refresh, and a phone names a sort on a hidden column ("Sorted by type ▲", Newest first). `SortDirection` and the ▲▼ mark (`sortMark`) are shared with `VideoList` in `search-sort.ts`.
- **Closed on 2026-12-09 at the user's request with every manual check unconfirmed**: none of the seven checks above was run (the backend was not rebuilt in Docker). Run them with the next manual session.
- Merge note: the `clean-empty-folders` branch builds `DownloadedFileItem` in `remove-empty-folders.spec.ts` without `folderKind`, now required; add `folderKind: ''` there when both are merged.
