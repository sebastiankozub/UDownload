# admin-only-files: only an admin deletes files and removes empty folders

Status: done
Roadmap: FILE-10

## Goal

Only an admin can delete a downloaded file or remove empty folders: a user with the role `user` gets 403 from the API and sees neither Delete nor Remove empty folders on "Downloaded files". Nothing changes in `none` mode, where the Owner is admin.

## Out of scope

- Listing, playing and downloading: they stay open to every signed-in user.
- A clearer message when an admin is demoted while the page is open and then clicks Delete: the 403 shows the existing "Could not delete <name>." (known gap "Locked or read-only file on delete" stays open too).
- Deleting folders or several files at once (known gaps).
- The disk space in the top bar (FILE-2) and the file grouping (FILE-9): unchanged.
- Admin-only clearing of the download queue: FILE-8.
- A shared "current user" service for the frontend: the page asks `Account/me` itself, as `UsersComponent` does.

## Domain

- **Library item** (exists), **Owner** (exists, admin in `none` mode), **Current user** (exists, `ICurrentUser.IsAdmin`).
- Decision 003: roles `admin` (manages YouTube cookies, **deletes files**) and `user` (searches, downloads, plays); the same checks in every mode.
- R30 (delete one library item, confirmed), R39 (cleaning only empty folders, confirmed), R41 (signed-in user required, 401 otherwise): still hold.
- **R91** (new): only an admin deletes a library item or removes empty folders, in every mode: a `user` gets 403 and nothing changes; listing and playing stay open. "Downloaded files" shows Delete and Remove empty folders only once `Account/me` says admin.
- Module rule (decision 006): Storage uses Accounts only through `Accounts.Contracts`, so the check is `ICurrentUser.IsAdmin` (as `ThemesController`, R79), not `[Authorize(Roles = AccountClaims.AdminRole)]` (`AccountClaims` is not in `Contracts`).

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | `local` mode, member Ann (`user`), a downloads folder with `a.mp4` | Ann `DELETE /api/StreamStorage/files?path=a.mp4` | `403`, detail "Only admins can delete files."; `a.mp4` still there | `AdminOnlyFilesTests.AMember_CannotDeleteAFile` | [x] |
| 2 | `local` mode, Ann, a downloads folder with an empty folder `x/audio` | Ann `DELETE /api/StreamStorage/empty-folders` | `403`, detail "Only admins can remove empty folders."; `x/audio` still there | `AdminOnlyFilesTests.AMember_CannotRemoveEmptyFolders` | [x] |
| 3 | `local` mode, Ann, `a.mp4` | Ann `GET /api/StreamStorage/files` | `200`, lists `a.mp4` (listing stays open) | `AdminOnlyFilesTests.AMember_StillListsFiles` | [x] |
| 4 | `local` mode, the owner (admin), `a.mp4` and an empty folder `x` | owner deletes `a.mp4`, then removes empty folders | `204`, `a.mp4` gone; `200 { removed: 1 }` | `AdminOnlyFilesTests.AnAdmin_DeletesAndCleans` | [x] |
| 5 | `none` mode (Owner is admin), `a.mp4` | `DELETE files?path=a.mp4`; `DELETE empty-folders` | `204` and `200` as today | `AdminOnlyFilesTests.NoneMode_TheOwnerDeletesAsBefore`; `EmptyFoldersEndpointTests` unchanged | [x] |
| 6 | `Account/me` answers `admin: true`, two files | the page opens | every row has Delete, the bottom bar has Remove empty folders (and Refresh) | `downloads-list.component.spec.ts` "shows Delete and Remove empty folders to an admin" | [x] |
| 7 | `Account/me` answers `admin: false`, two files (one playable) | the page opens | no Delete on any row, no Remove empty folders; Play and Refresh still there | `downloads-list.component.spec.ts` "hides Delete and Remove empty folders from a user" | [x] |
| 8 | `Account/me` not answered yet, or fails | the page shows the files | no Delete, no Remove empty folders; the list works | `downloads-list.component.spec.ts` "hides both until me says admin" | [x] |
| 9 | `local` mode in the running app: signed in as a `user`, then as the owner | open "Downloaded files" | user: no Delete, no Remove empty folders; owner: both, and they work | by hand | [ ] |

## Approach

1. `ReelNest.Api.Tests/Storage/AdminOnlyFilesTests.cs` (new): `TestApp.Local(configure: b => b.UseSetting("Storage:DownloadsPath", <temp>))`, `Family.Owner`, `Family.Create`, `Family.SignedIn` (as `ThemesEndpointTests.AMember_CannotChangeThemes`); `TestApp` with the temp folder for example 5.
2. `ReelNest.Api/Modules/Storage/StorageController.cs`: inject `ICurrentUser` (`ReelNest.Api.Accounts.Contracts`); in `DeleteFile` and `DeleteEmptyFolders`, before anything else, `if (!currentUser.IsAdmin) return Problem(detail: ..., statusCode: 403)`. Update the class summary.
3. `ReelNest.Api.Tests/Fixtures/openapi.json`: if the OpenAPI fixture test goes red for the new 403 (it should not: no attribute changes), update it.
4. `ReelNest.Web/src/app/downloads-list/downloads-list.component.ts/.html`: read `api.getMe()` on init into an `admin` flag (false until it answers, false on failure); `*ngIf="admin"` on the row's Delete and on the bottom bar's Remove empty folders.
5. Specs: `downloads-list.component.spec.ts` gets examples 6-8. The existing specs that open the page (`downloads-list.component.spec.ts`, `remove-empty-folders.spec.ts`, `downloads-refresh.spec.ts` if it renders the page) now see an `Account/me` request: answer it as admin in their setup so they keep testing what they test (setup only, no expectation changes).
6. Docs: `docs/dev/reference.md` (the two DELETE lines: admin only, 403 for a `user`, drop "Open to every signed-in user until FILE-10"); `docs/user/using.md` (Delete and Remove empty folders only for admins); `docs/dev/known-gaps-and-bugs.md` (remove "Delete is open to everyone", keep the sentence about folders and several files).

## Manual check

- [ ] `local` mode (`AUTH_MODE=local`), signed in as a `user`: "Downloaded files" lists and plays, shows no Delete and no Remove empty folders, also at phone width.
- [ ] Same browser, signed in as the owner: Delete and Remove empty folders are there and work as before (R30, R39).
- [ ] `none` mode: the page looks and works as before.

## Notes

- No `yt-dlp` behaviour is involved.
- Decided overnight: the API check is `ICurrentUser.IsAdmin` with a 403 problem detail, as `ThemesController` does, because decision 006 lets Storage use Accounts only through `Contracts` and `AccountClaims.AdminRole` (what `[Authorize(Roles = ...)]` would need) is outside it; decision 003 asks only for the same check in every mode.
- Decided overnight: the buttons stay hidden until `Account/me` answers admin, and stay hidden when it fails, because the roadmap row says a `user` sees neither button and R65/R79 hide admin-only entries the same way (shown only when `me.admin`).
- Open manual check (overnight): example 9 and the manual checks above; now in `docs/dev/manual-checks.md` (section 4b).
- Reviewer note: `docs/user/using.md` lines 34 and 37 both say that only an admin deletes files or removes empty folders. The repeat does no harm; drop one sentence if a shorter text is wanted.
