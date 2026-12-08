# delete-files: delete a downloaded file

Status: done
Roadmap: FILE-1

## Goal

The user can delete a downloaded file from "Downloaded Files", after confirming it in a Material dialog.

## Out of scope

- Admin only: for now everyone can delete (roles come with M3).
- Deleting folders or several files at once.
- Removing folders left empty by a delete (FILE-4, `clean-empty-folders`).
- Undo or a trash folder: the file is gone.
- Stopping a download job that is still writing the file.

## Domain

Library item, R2 (a library path never leaves the download root; tightened here), R30 (deleting).

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | download root `.../downloads` | resolve `a/b.mp4` | the full path inside the root | `LibraryPathTests` | [x] |
| 2 | same | resolve ``, `.`, `../x`, `../downloads-x/f`, an absolute path | rejected | `LibraryPathTests` | [x] |
| 3 | `V [id]/audio/q/f.m4a` and another file of that video | delete `f.m4a` | only that file is gone; folders stay, even empty ones | `LibraryDeleteTests` | [x] |
| 4 | no such file, or the path is a folder | delete | "not found", nothing is removed | `LibraryDeleteTests` | [x] |
| 5 | the list shows files, playable or not | look at a row | every row has Delete, next to Play when there is one | `downloads-list.component.spec.ts` | [x] |
| 6 | the dialog is open (it names the file and its size) | Cancel, Escape or click outside | no request, the file stays | `downloads-list.component.spec.ts` | [x] |
| 7 | same | confirm Delete | `DELETE StreamStorage/files?path=...`; the row and the file count update | `downloads-list.component.spec.ts` | [x] |
| 8 | the delete request fails | confirm Delete | an error message is shown, the list stays visible; a file already gone (404) leaves the list | `downloads-list.component.spec.ts` | [x] |

## Approach

1. `UtubeRest/Service/LibraryPath.cs` (new): resolve a relative path inside the root, no file access.
2. `UtubeRest/Service/LibraryDelete.cs` (new): delete one file (tests use a temp folder).
3. `UtubeRest/Controllers/StreamStorageController.cs`: `DELETE files?path=` (204, 400, 404); `Stream` uses `LibraryPath` too.
4. `UtubeFront/src/app/service/utube.service.ts`: `deleteDownloadedFile(path)`.
5. `UtubeFront/src/app/downloads-list/`: Delete button, confirm dialog component (new), error line apart from the load error; `app.module.ts`: `MatDialogModule`.
6. `docs/reference.md`, `README.md`.

## Manual check

- [x] Restart the backend, open Downloaded Files: Delete sits next to Play.
- [x] Delete, then Cancel: nothing changes. The dialog looks right in the dark and the light theme.
- [x] Delete and confirm: the row goes, the file is gone from `download\`.
- [x] Production compose (`docker compose up`): deleting works through the proxy.

## Notes

- Decided with the request: delete is open to everyone for now, although the roadmap says admin.
- Cleaning up empty folders is its own feature on the roadmap, not part of this slice.

- 2026-12-08: checked in a throwaway production stack with temporary folders: dialog in both themes, Escape, delete through the proxy, 400 and 404 answers. Folders stayed. The user then confirmed it works on their setup.
- Review (ultrareview): fixed paths under a filesystem root, NUL in a path and a double delete (`8adfe04`); the locked or read-only file case went to `docs/IDEAS.md`. These fixes were checked by tests only, not by hand.
