# download-dir: one folder per video id, with its description and manifest

Status: done
Roadmap: FILE-3

## Goal

The user can find every download of a video in one folder named exactly like its video id, together with the video's title, description and whole manifest.

## Out of scope

- Moving or renaming existing `Title-[id]` folders: they stay and still list and play.
- Showing title, description or manifest in the app.
- Changing the media file name (`<title>.[<id>].<ext>`) or the `audio` / `video` / `merge` folders.
- Removing the info files or the folder when the last media file is deleted (they stay on disk; FILE-5 must decide about folders holding only info files).

## Domain

- **Video folder**: `<downloads>/<video id>/`, holding `audio`, `video`, `merge` and the info files.
- **Info files**: `description.md` and `manifest.json` in the video folder. Not library items.
- R32: the video folder name is the video id, unchanged (an id may start with `-` or hold `--`).
- R33: a successful download writes both info files, replacing older ones; `manifest.json` is the `yt-dlp` output unchanged.
- R34: info files are never listed as library items.
- Also holds: R2, R25.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | video id `dQw4w9WgXcQ`, title `Song`, audio format only | the output location is built | `<downloads>/dQw4w9WgXcQ/audio/<quality>/`, no title in the folder path; file name template unchanged | `OutputLocationTests.VideoFolder_IsTheVideoId` | [x] |
| 2 | video id `-a--b_Cdef-` | the output location is built | the folder is `-a--b_Cdef-`, not trimmed or collapsed | `OutputLocationTests.VideoFolder_KeepsDashes` | [x] |
| 3 | title `Song`, description of two lines | the description text is built | `# Song`, an empty line, then the description unchanged | `InfoFilesTests.Description_HasTitleAndText` | [x] |
| 4 | no description | the description text is built | only the title heading | `InfoFilesTests.Description_Missing_IsTitleOnly` | [x] |
| 5 | a video folder and raw manifest JSON with fields we do not model | the info files are written | both files exist; `manifest.json` equals the raw JSON | `InfoFilesTests.Write_SavesBothFiles` | [x] |
| 6 | info files from an earlier download | they are written again | both hold the new content | `InfoFilesTests.Write_ReplacesOldFiles` | [x] |
| 7 | a video folder with a media file, `description.md` and `manifest.json` | the files are listed | only the media file | `LibraryListingTests.InfoFiles_AreHidden` | [x] |
| 8 | a real video | download audio, then video | one folder named like the id, with `audio`, `video` and both info files; the page lists only the two media files, both play | by hand | [ ] |
| 9 | a download that fails in `yt-dlp` | the job ends | no info files are written | by hand (code order) | [ ] |
| 10 | formats 249 and 250, both labelled `low-opus` | the output location is built | `low-opus-249`, `low-opus-250`; video `1080p-h264-137`; merge `1080p-h264-137+low-opus-250` | `OutputLocationTests.QualityFolder_TellsFormatsWithTheSameLabelApart` | [x] |

## Approach

1. `Service/YtService.cs`: `OutputLocation` uses the video id as the first folder; move its tests to `OutputLocationTests` as needed (`StorageOptionsTests` keeps the R25 one).
2. New `Service/InfoFiles.cs`: names, description text (pure), writing into a video folder.
3. `Service/YtService.cs`: keep the raw manifest output beside the parsed one; after `yt-dlp` ends with exit code 0, write the info files. A write error is logged and does not fail the download.
4. `Controllers/StreamStorageController.cs`: leave the info files out of `GET files` (only those two names, directly in a video folder).
5. `docs/reference.md`, `README.md`: folder layout.

## Manual check

- [ ] Restart the backend, run one search (cookies still good).
- [ ] Download audio only of a video: `download\<id>\` holds `audio\...`, `description.md`, `manifest.json`.
- [ ] Download video only of the same video: same folder, info files rewritten.
- [ ] Downloaded files lists the two media files (no `.md` / `.json`); both play; an older `Title-[id]` file still plays.

## Notes

- Decided: info files are hidden from Downloaded files.
- Decided: `manifest.json` is raw. Checked in the container (`yt-dlp` 2026.12.06, code's flags, with cookies): no cookie values in it, about 57 KB; stream URLs hold the public IP address and expire.
- `SanitizePathSegment` trims and collapses `-`, so it must not be used for the id. The id comes from `yt-dlp`'s manifest; refuse a download whose id is not `[A-Za-z0-9_-]` (path safety).
- Example 6 passed as soon as it was written: writing already replaces files.
- Added test `OutputLocationTests.VideoFolder_RefusesAnIdThatIsNoFolderName` for the path safety note.
- No frontend change needed: the list gets its files from the API.
- Found in the manual check: formats sharing a label shared one file, and `yt-dlp` skipped the second as already downloaded. Added example 10 (approved), for audio, video and merge alike.
- Closed with these not confirmed: example 8 (playing a new-layout file in the browser) and example 9 (a failed download writes no info files, never run). The manual check boxes stay unticked.
- Seen at close (2026-12-09): the file list showed no info files and an older `Title-[id]` file streamed. Earlier in the slice, downloads of one video shared one folder with both info files, and audio, video and merge arrived in their own quality folders.
