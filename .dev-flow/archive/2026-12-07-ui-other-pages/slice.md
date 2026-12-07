# ui-other-pages: format picker, downloads and player in Material style

Status: done
Roadmap: U3 (M2)   MVP refs: F2, F3, F4, F5 (look only)

## Goal

The user can pick formats, see downloaded files and play them on pages that look like video search: Material parts, both themes, status and buttons in the bottom bar.

## Out of scope

- New features or changed rules on these pages; the API is unchanged (decision 002: "Changing what any page does").
- Playlist and channel pages and the side box: they don't exist yet, and they will be built in Material from the start (`playlist-search`, `channel-search`).
- Grouping or sorting downloaded files, folders, renaming (M4).
- Download job progress (no status endpoint, `docs/IDEAS.md`).
- Telling audio from video by content type instead of file extension in the player.
- Video search (done in `ui-video-search`).
- The unused `CheckboxListComponent` stays as it is, apart from being dropped if nothing uses it.

## Domain

- **Manifest**, **Format**, **Selection**, **Download job**, **Library item**: shown, not changed.
- R1 (a selection has at least one format, at most one audio and one video) gets a client-side test through the new plain `FormatSelection`; the server still enforces it.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | durations 0, unknown, 59, 3599, 3600 s; view counts unknown, 0, 1234567 | formatted | `-`, `-`, `0:59`, `59:59`, `1:00:00`; `-`, `-`, `1,234,567` (one formatter, used by video list and format picker) | `formatting.spec.ts`: duration and views | [x] |
| 2 | file sizes unknown, 0, 512, 1536, 15 728 640 bytes | formatted | `-`, `-`, `512 B`, `1.5 KB`, `15 MB` | `formatting.spec.ts`: file size | [x] |
| 3 | nothing selected | the selection is read | cannot queue; no request | `format-selection.spec.ts`: empty selection | [x] |
| 4 | audio A selected | audio B is picked, then video V | only B and V are selected; request `{ videoId, audioFormatIds: [B], videoFormatIds: [V] }` | `format-selection.spec.ts`: one of each kind | [x] |
| 5 | audio A selected | A is picked again | nothing selected | `format-selection.spec.ts`: picking again clears | [x] |
| 6 | the format picker for a video, both themes | opened | while loading a spinner; then a video card (thumbnail, title, channel, duration, views, description), audio and video format tables in Material; clicking a row selects it (highlighted), clicking it again clears it; bottom bar: what is selected ("1080p + 140" or "nothing selected") and Queue download; queueing, queued and errors in the bottom bar | by hand | [x] |
| 7 | the format picker with no video id, or an id the manifest call refuses | opened / fetched | an id field with Fetch; the error is shown on the page, not an empty page | by hand | [x] |
| 8 | the downloads page, both themes | opened | Material table: name, type, size, modified, Play button for playable files; bottom bar: file count and Refresh; loading, error and "no files" states | by hand | [x] |
| 9 | the player | opened from Downloaded files; opened with no path | file name as heading, media centred, link back to Downloaded files; without a path a message with that link | by hand | [x] |
| 10 | the running app, both themes | home, menu (Home, Video search, Formats, Downloaded files, Player), search → open → pick → queue → Downloaded files → play | home in Material style; the whole flow works as before; the temporary global `input`/`button`/`table` rules in `styles.scss` are gone and nothing looks broken | by hand | [x] |

## Approach

1. `UtubeFront/src/app/formatting.ts` (new, plain) and `.spec.ts`: duration, views, file size. Use it in `video-list/video-list.component.ts`, `file-quality-picker/file-quality-picker.component.ts`, `downloads-list/downloads-list.component.ts`.
2. `UtubeFront/src/app/file-quality-picker/format-selection.ts` (new, plain) and `.spec.ts`: pick, clear, `canQueue`, `request(videoId)`. Replace the selection arrays in `file-quality-picker.component.ts`.
3. `UtubeFront/src/app/app.module.ts`: `MatTableModule`, `MatCardModule`, `MatProgressSpinnerModule`.
4. `file-quality-picker/file-quality-picker.component.html` / `.ts` / `.css`: card, two Material tables, bottom bar portal (as in `VideoSearchComponent`).
5. `downloads-list/downloads-list.component.html` / `.ts` / `.css`: Material table, bottom bar with count and Refresh.
6. `video-display/video-display.component.html` / `.ts` / `.css`: heading, back link, media centred; drop `var(--gray-700)`.
7. `home/home.component.html` and `app.component.html`: menu labels "Formats" and "Player".
8. `UtubeFront/src/styles.scss`: remove the "Pages are not restyled yet" rules.
9. `file-quality-picker/checkbox-list/`: remove if still unused.
10. Docs: `CLAUDE.md` frontend section.

## Manual check

- [x] `npx ng test --watch=false --browsers=ChromeHeadless` green apart from the known scaffold specs; development and production builds clean.
- [x] Restart `ng serve` after the module changes; restart the backend and run one search first (lessons: cookies).
- [x] Examples 6-10 in light and dark.

## Notes

- Order: the roadmap puts `keep-results` and the rest of M1 before this slice; the user started this slice first.
- Frontend only, the API is unchanged: no `yt-dlp` behaviour to verify in the container.
- `formatDuration` and `formatViews` exist twice today (`VideoListComponent`, `FileQualityPickerComponent`); example 1 merges them.
- The format picker shows no loading state today: a slow manifest call looks like an empty page.
- `CheckboxListComponent` is imported in `AppModule` but no template uses it.
- Decided with the user: a format is chosen by clicking its row (click again to clear), no checkboxes or radios.
- Decided with the user: the menu keeps both pages, renamed "Formats" and "Player"; without an id or a path each page says what to do.
- `app.component.spec.ts` pinned the old menu labels; its expected list now holds the approved ones (example 10).
- `formatViews` takes an optional locale so the test does not depend on the machine's locale; the pages still use the browser's.
- Removed with `CheckboxListComponent`: the client-only `friendlyName` on formats, which only it used.
- Format rows can be picked with the keyboard too (Tab, Enter or Space).
- Not done: the "Formats" menu entry is not marked active on `/manifest/:videoId` (it links to `/file-quality-picker`).
- Still failing, as before this slice: the scaffold spec `FileQualityPickerComponent should create` (no `HttpClient` provider).
- The video table drops the old "Note" column: the backend fills Quality from the same format note.
- Review: the diff was read through before closing (no `/code-review` run); no bugs found.
- Examples 6-10 confirmed by the user in the running app; parts of 6, 8, 9 and 10 also checked in the browser pane (formats load, row pick and clear, file list, audio file plays, light and dark).
