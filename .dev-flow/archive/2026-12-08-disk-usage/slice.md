# disk-usage: free space in the top bar

Status: done
Roadmap: FILE-2 (M5)

## Goal

The user can see, on the right side of the top bar, how much space is free and used on the disk holding the downloads.

## Out of scope

- Admin only: shown to everyone until auth exists (M3).
- Size of the downloads folder itself, or per file and folder (`volume-browser`).
- Warnings or blocking downloads when the disk is nearly full.
- Live updates while a download runs.
- Phone and tablet layout of the top bar (`ui-responsive`).

## Domain

**Disk space**: total and free bytes of the filesystem holding the downloads folder; used is total minus free (R31). Context: Library.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | the downloads folder exists | `GET /api/StreamStorage/space` | `200` with `totalBytes` > 0 and `freeBytes` between 0 and `totalBytes` | `DiskSpaceEndpointTests.Reports_total_and_free_bytes` | [x] |
| 2 | the downloads folder does not exist | same call | `404`, not `500` | `DiskSpaceEndpointTests.Missing_folder_is_not_found` | [x] |
| 3 | 520874881024 total, 421308223488 free | the app opens | the top bar says `392 GB free of 485 GB`, left of the theme switch; its tooltip says `93 GB used` | `app.component.spec.ts` | [x] |
| 4 | 0 bytes free | the app opens | `0 B free of 485 GB`, not `-` | `app.component.spec.ts` | [x] |
| 5 | the call fails (API down, `404`) | the app opens | no space text; the rest of the top bar works | `app.component.spec.ts` | [x] |
| 6 | the space is shown | the user goes to another page | it is asked again and the text follows the new figures | `app.component.spec.ts` | [x] |
| 7 | the running container | compare with the host drive of `download\` | the figures match | by hand | [x] |

Added after review:

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 8 | the space is shown | the current page is chosen again, or Refresh on Downloaded files | it is asked again | `app.component.spec.ts`, `downloads-refresh.spec.ts` | [x] |
| 9 | a window under 1200 px wide | the app opens | no space text, so the menu does not wrap because of it | by hand | [x] |

## Approach

1. `UtubeRest/Controllers/StreamStorageController.cs`: `GET space` using `DriveInfo` on the downloads root.
2. `UtubeRest.Tests/DiskSpaceEndpointTests.cs`: `WebApplicationFactory` with `Storage:DownloadsPath` set to a temp folder, as in `ProductionStartupTests`.
3. `UtubeFront/src/app/service/utube.service.ts`: `getDiskSpace()`.
4. `UtubeFront/src/app/app.component.{ts,html,css,spec.ts}`: text before the theme switch.
5. `docs/reference.md`, `README.md`.

## Manual check

- [x] Restart the backend, open the app: the space is on the right side of the top bar, in both themes.
- [x] It matches the properties of the drive holding `download\`.
- [x] Download something, change page: free space goes down. Run with a 2 GB test file instead of a download: `391 GB free` became `389 GB free`, `freeBytes` fell by exactly 2147483648.

## Notes

- Checked in the running dev container (2026-12-08): `df` on `/home/app/downloads` gives the same total, used and free bytes as the host drive `E:`, while `/` is a different filesystem. So the figures must be read for the downloads path. `DriveInfo` checked too: production images built from this worktree, run on port 64299, gave exactly the byte counts of `df` on `E:`; both themes looked right (example 7).
- When merging with `delete-files`: its delete success handler must call `DiskSpaceRefresh.request()`, because it removes the row without reloading the list.
- The figures are for the whole drive, not only for what UDownload downloaded.
- Built in the worktree `E:\repos\udownload-disk-usage` (branch `feat/disk-usage`, from `master`), in parallel with `delete-files`. Expect small merge conflicts in `roadmap.md`, `domain.md`, `StreamStorageController.cs`, `utube.service.ts` and `docs/reference.md`. `delete-files` takes R30.
- Manual checks were run by Claude in throwaway containers on port 64299; no real YouTube download was made.
- Left from the review: a downloads path of `/` gives `500` (bug 8 in `docs/BUGS.md`); `used` includes blocks a Linux filesystem reserves for root; FILE ids were renumbered although the roadmap says numbers are never reused.
