# UI-4: ui-responsive

Status: done
Roadmap: | UI-4 | ui-responsive | use every page comfortably in a tablet and a phone browser | done |

## Goal

The user can open every page on a tablet (768 px) and a phone (375 px) and read, search, download and play without sideways scrolling or cut-off controls.

## Out of scope

- Touch gestures (swipe, pull to refresh), a PWA / install to home screen.
- A separate phone layout per page beyond stacking and hiding columns.
- Uploading from a phone (IDEAS), new themes (UI-5).
- Landscape phone tuning beyond what the tablet rules give.

## Domain

- **Screen size**: `phone` (< 600 px), `tablet` (600-1023 px), `desktop` (>= 1024 px). One source, `ScreenSize` service on CDK `BreakpointObserver`; CSS uses the same numbers. (add to `domain.md`)
- Top bar on `desktop` and `tablet` keeps the inline links (they wrap on tablet); on `phone` they go behind a menu button.
- Disk space stays hidden below 1200 px (existing rule).

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | width 375 / 768 / 1280 | `ScreenSize` reads the breakpoints | `phone` / `tablet` / `desktop` | `screen-size.spec.ts` | [x] |
| 2 | `desktop` or `tablet` | app loads | inline nav links shown (wrapping on tablet), no menu button | `app.component.spec.ts` | [x] |
| 3 | `phone` | app loads | menu button shown, links hidden; click opens a menu with all 8 pages, the active one marked | `app.component.spec.ts` | [x] |
| 4 | menu open | a page is picked | it navigates and the menu closes | `app.component.spec.ts` | [x] |
| 5 | `phone` | Downloaded files page | columns `name`, `size`, `play` (type and modified hidden) | `downloads-list.component.spec.ts` | [x] |
| 6 | `tablet` / `desktop` | Downloaded files page | all five columns | `downloads-list.component.spec.ts` | [x] |
| 7 | `phone`, playlist or channel search | page shown | results list and panel stack; picking a result shows the panel, a back button returns to the list | `playlist-search` / `channel-search` specs | [x] |
| 8 | phone 375 px, each of the 8 pages | open the page | no horizontal scroll, search row wraps, bottom bar status ellipsized, buttons reachable | by hand | [x] |
| 9 | tablet 768 px, each page | open the page | same as 8; panel pages keep two columns | by hand | [x] |

## Approach

1. `UtubeFront/src/app/screen-size.ts` (+ spec): `ScreenSize` root service, signal `size()`.
2. `app.component.{ts,html,css}`: menu button + `mat-menu` on `phone`; tighter `.page` padding on phone.
3. `downloads-list/downloads-list.component.ts`: `columns` computed from `size()`.
4. `search-panel-page.css` + `playlist-search`, `channel-search` components: stacked mode on phone with a back button.
5. CSS per page (`video-search`, `paste-url`, `file-quality-picker`, `video-display`, `home`, `video-list`): wrap search rows, fluid widths, `video` max-width 100%.
6. `docs/reference.md` (screens section): note the phone/tablet behaviour.

## Manual check

- [x] Chrome devtools at 375x812 and 768x1024: every page, no sideways scroll, menu works, a search, a download and playback work.
- [x] Desktop 1280 unchanged.
- [x] A real phone on the LAN (`http://<host>:64200`) if available.

## Notes

- No `BreakpointObserver` use or `@media` rule yet except the disk-space one in `app.component.css`.
- No `yt-dlp` or backend change, nothing to verify in the container.
- `home`, `video-display` and `downloads-list` CSS needed no change: no overflow at 375 px (the `video` already has `width: 100%`).
- `VideoListComponent` uses container queries, not screen size: on the panel pages it is narrower than the screen.
- Phone list/panel turns are component state (`backToList`), not session state: leaving the page shows the panel again.
- The browser pane's viewport emulation fires no `matchMedia` change events, so a live resize could not be checked there; after a reload every size is right. Check rotating a real phone or dragging a window by hand.
- Tablet with a playlist opened could not be checked: the API answered "Search stream failed" (connection closed) during the session.
- Closed 2026-12-09: the user confirmed every manual check (incl. the `100dvh` bottom bar fix on a real phone). `/code-review` of the slice diff was not run.
