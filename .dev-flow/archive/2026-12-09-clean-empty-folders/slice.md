# clean-empty-folders: remove the folders left empty in the download volume

Status: done
Roadmap: FILE-5

## Goal

The user can remove, with one confirmed button on "Downloaded files", every folder left empty in the download volume, while a video with no media left keeps its `<videoId>` folder with `description.md` and `manifest.json`.

## Out of scope

- Admin only: for now everyone can do it, like delete (roles come with M3).
- Removing folders automatically after a delete: delete stays as it is (R30).
- Deleting the info files, or a video folder that still holds them.
- Deleting leftover partial or hidden files (`*.part`, `*.ytdl`, `.DS_Store`): any file keeps its folder.
- Listing which folders would go before removing them; undo.
- Showing folders in the file list.

## Domain

- **Empty folder** (new): a folder under the downloads folder with no file anywhere below it, only other empty folders or nothing. The downloads folder itself is never one.
- **R39** (new; R37 while shaping, renumbered at the merge with FILE-4): Cleaning removes only empty folders, never a file, never the downloads folder, and never follows a link out of it; the user confirms first.
- Also holds: Video folder, Info files, R2, R25, R30 (delete still removes one file, never a folder).

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | `id/audio/q/` (its media deleted), `id/description.md`, `id/manifest.json` | clean | `id/audio/q` and `id/audio` are gone; `id` with both info files stays; 2 removed | `EmptyFoldersTests.VideoWithNoMediaLeft_KeepsItsFolderAndInfoFiles` | [x] |
| 2 | `id/audio/q/a.m4a` and an empty `id/video/q2/` | clean | `id/video/q2` and `id/video` are gone; the audio file and its folders stay | `EmptyFoldersTests.FoldersWithAFileBelowThem_Stay` | [x] |
| 3 | folders holding only `.hidden` or `f.mp4.part` | clean | they stay; 0 removed | `EmptyFoldersTests.AnyFile_KeepsItsFolder` | [x] |
| 4 | an older `Title-[id]/audio/q/` and a video folder of a failed download (no info files, `video/q/` empty) | clean | both trees are gone whole, top folder included | `EmptyFoldersTests.WhollyEmptyTrees_AreRemoved` | [x] |
| 5 | an empty downloads folder | clean | it stays; 0 removed | `EmptyFoldersTests.TheDownloadsFolder_Stays` | [x] |
| 6 | a link inside the downloads folder to an empty folder outside it | clean | the outside folder stays (the link is not followed) | `EmptyFoldersTests.Links_AreNotFollowed` (skipped where links cannot be made) | [x] |
| 7 | a downloads folder with 3 empty folders; a missing downloads folder | `DELETE StreamStorage/empty-folders` | `200 { removed: 3 }`; missing folder `200 { removed: 0 }` | `EmptyFoldersEndpointTests` | [x] |
| 8 | Downloaded files is open | click "Remove empty folders", then Cancel, Escape or click outside | a dialog says what is removed (empty folders only, info files stay); no request is sent | `remove-empty-folders.spec.ts` | [x] |
| 9 | same | confirm | the request is sent; the status says `Removed 3 empty folders` / `Removed 1 empty folder` / `No empty folders`; the button is disabled while it runs | `remove-empty-folders.spec.ts` | [x] |
| 10 | the request fails | confirm | an error message is shown, the list stays visible | `remove-empty-folders.spec.ts` | [x] |

## Approach

1. `UtubeRest/Service/EmptyFolders.cs` (new): remove empty folders below a root, deepest first, skipping links; returns the count (tests use a temp folder, like `LibraryDeleteTests`).
2. `UtubeRest/Controllers/StreamStorageController.cs`: `DELETE empty-folders` -> `{ removed }`.
3. `UtubeFront/src/app/service/utube.service.ts`: `removeEmptyFolders()`.
4. `UtubeFront/src/app/downloads-list/`: button in the bottom bar portal next to Refresh, confirm dialog (new component, or `ConfirmDeleteDialogComponent` made general if it stays simple), result in the status line, error line.
5. `.dev-flow/domain.md` (done while shaping), `docs/reference.md`, `README.md`.

## Manual check

- [ ] Restart the backend. Delete the only media file of a downloaded video on Downloaded files.
- [ ] Remove empty folders, Cancel: nothing changes in `download\`. The dialog looks right in the dark and the light theme, and on a phone.
- [ ] Confirm: `download\<id>\` holds only `description.md` and `manifest.json`; the status shows the count; other videos are untouched.
- [ ] Click it again: `No empty folders`.
- [ ] Production compose (`docker compose up`): works through the proxy.

## Notes

- Decided with the user: a button, not a clean after every delete; with a confirm dialog.
- Checked in the container (`yt-dlp` 2026.12.06, source only, no network): before writing, `yt-dlp` creates the parent folders of the media and the temp file (`_ensure_dir_exists` in `YoutubeDL.process_info`). So a clean that removes a quality folder `YtService` has just made, before `yt-dlp` starts writing, does no harm; once a `.part` file is in it, it is not empty.
- Worked in worktree `feat/clean-empty-folders` while another session does FILE-4 (`files-sort-filter`). Both touch `downloads-list` and `domain.md`: expect a merge; renumber R37 if FILE-4 takes it first.
- Examples 2-5 passed as soon as they were written: the recursive clean from example 1 already covered them.
- Example 6: this Windows machine cannot make symbolic links without admin rights, so the test falls back to a junction (`mklink /J`), which went red as expected (the clean followed it and removed `outside/sub` and the link). On Linux it uses a real symbolic link; not run there yet.
- A folder is deleted non-recursively, and an `IOException` (a file appeared meanwhile, e.g. a download starting) keeps it instead of failing the request.
- The frontend examples are in their own `remove-empty-folders.spec.ts`, not `downloads-list.component.spec.ts`, to keep away from FILE-4's changes there. The dialog is a new `ConfirmRemoveEmptyFoldersDialogComponent`; the delete dialog is unchanged.
- The worktree got its own `npm ci`.
- Review fix: a folder that cannot be read or deleted (`UnauthorizedAccessException`), or is gone meanwhile, is kept instead of failing the whole clean with a 500 (`EmptyFoldersTests.AFolderThatCannotBeRead_Stays_AndTheRestIsCleaned`, `AFolderThatIsGone_RemovesNothing`). A read-only folder was already kept: Windows reports it as an `IOException`.
- Review fix: on a phone the button reads "Clean folders" and the status is cut with an ellipsis, so Refresh stays on screen (checked at 375 px in the browser pane: nothing overflows, Refresh ends at 367 px). A delete clears the last clean result from the status.
- Closed on 2026-12-09 at the user's request with the manual check not done: none of its five boxes was confirmed (the running container is built from the main checkout and the worktree has no `download\` or `cookies\`). Only the phone bottom bar was seen, in the browser pane at 375 px, without a backend.
- Review findings left as they are: the unreadable-folder test fails as root on Linux, and the link test passes silently where no link can be made (`docs/known gaps & bugs.md` 10, 11); `EmptyFolders` mixes R39 with file access like `LibraryDelete`; the walk has no cancellation.
