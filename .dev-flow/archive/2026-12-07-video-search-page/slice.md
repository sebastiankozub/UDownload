# video-search-page: today's search becomes the "Video search" page

Status: done
Roadmap: 4 (M1)   MVP refs: - (prepares S7)

## Goal

The user can open today's search as the "Video search" page at `/video-search`, with old `/search` links still landing there, and the video results table is a part of its own that the playlist and channel pages can reuse.

## Out of scope

- Playlist and channel pages, and the right-side panel (`playlist-search`, `channel-search`).
- Any change to searching, filters, sorting rules or the API; the backend is not touched.
- A narrower table for the panel (fewer columns): decided in `playlist-search`, when the panel exists.
- Keeping results when leaving the page (`keep-results`), explaining failed searches (`search-errors`).
- The look of other pages (`ui-other-pages`).

## Domain

- **Search page** (new): a page that searches one kind of search result (videos now; playlists and channels later), decision 001.
- **Video list** (new): the sortable table of videos, used by the video search page and later by the playlist and channel panel. It owns the sort order; results are added one by one as they arrive.
- **Sort order**, **Approximate date**, **Live status**: shown, not changed. R5 (`~` date) and R11 (live with a duration refused before searching) stay as they are.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | the app | `/video-search` is opened | the video search page is shown | `app-routing.module.spec.ts`: video search route | [x] |
| 2 | an old link or bookmark | `/search` is opened | the URL becomes `/video-search`, the video search page is shown | `app-routing.module.spec.ts`: /search redirects | [x] |
| 3 | the top bar | drawn | the menu reads Home, Video search, Files Download, Downloaded Files, Video Display; Video search links to `/video-search` | `app.component.spec.ts` (updated) | [x] |
| 4 | an empty video list | drawn | no header and no rows | `video-list.component.spec.ts`: empty list shows nothing | [x] |
| 5 | video list, relevance order | three videos are added | three rows in arrival order, numbered 1-3; each title links to `/manifest/<id>` | `video-list.component.spec.ts`: rows in arrival order | [x] |
| 6 | video list with three videos | the Views header is clicked once, twice, three times | most viewed first (▼); least viewed first (▲); arrival order again, no mark | `video-list.component.spec.ts`: header click cycle | [x] |
| 7 | video list sorted by views | a fourth video arrives, then the list is cleared and one more arrives | the fourth sits in its place by views; after clearing only the new one is listed, still sorted by views | `video-list.component.spec.ts`: adding keeps the sort, clearing keeps the order | [x] |
| 8 | the running app, both themes | search, every filter, live with a duration, sorting, Stop, opening a result and coming back | works and looks as before; status and Stop still in the bottom bar | by hand | [x] |

## Approach

1. `UtubeFront/src/app/service/utube.service.ts`: export the result type (`VideoResult`, today `SearchResultItem` inside the component) so page and list share it.
2. `UtubeFront/src/app/video-list/` (new): `video-list.component.ts/.html/.css` from the results part of `search-stream.component.*` (header, virtual scroll rows, formatters, sort cycle), with `add(video)` and `clear()`; move `search-sort.ts` and its spec here. `video-list.component.spec.ts` for examples 4-7.
3. `UtubeFront/src/app/search-stream/` renamed to `video-search/`, `SearchStreamComponent` to `VideoSearchComponent` (`app-video-search`); it keeps the search row, filters panel, `filter-summary.ts`, bottom bar and the stream, and hands results to `<app-video-list>`.
4. `UtubeFront/src/app/app.module.ts`: declare both components.
5. `UtubeFront/src/app/app-routing.module.ts`: `video-search` route, `search` → `video-search` redirect (`pathMatch: 'full'`); `app-routing.module.spec.ts` (new) for examples 1-2.
6. `UtubeFront/src/app/app.component.html` and `.spec.ts`: menu entry "Video search"; `home/home.component.html` link.
7. Docs: `.github/copilot-instructions.md` (frontend routes, `BottomBar` example), `README.md` (`/search` mentions), `IDEAS.md` (line on `/search`). After merging `docs/claude-instructions` the instructions live in `CLAUDE.md` and ideas in `docs/IDEAS.md`; the route notes were carried over there.

All files named above exist except the new ones.

## Manual check

- [x] `npx ng test --watch=false --browsers=ChromeHeadless` green apart from the known scaffold spec (`FileQualityPickerComponent should create`); development and production builds clean.
- [x] Restart `ng serve`, then example 8; open `http://localhost:64100/search` and see `/video-search`.

## Notes

- Examples 1-8 approved by the user, 2026-12-07.
- No `yt-dlp` or container behaviour is relied on: the slice is frontend only and the API is unchanged, so nothing was tried in the container.
- Order: the roadmap listed this slice first; `ui-foundation` and `ui-video-search` were done before it, so the page being renamed is already the Material one.
- The list owns sorting (header clicks, `insertSorted` on add) because the playlist and channel panel will need the same; the page only adds and clears. Adding through a method, not an `@Input` array, keeps the "place only the new result" behaviour from `ui-video-search`.
- Virtual scroll draws rows only after the viewport has a size; the list spec gives the viewport a fixed height and waits for `whenStable` before reading rows.
- Example 4 passed already against the empty stub (an empty template shows nothing); it guards the `*ngIf` now that the list draws.
- The list's host is `display: contents`, so `.results` keeps its old place in the page's flex column and an empty page reserves no space, as before.
- `domain.md` R5 and R11 named the old `SearchStreamComponent`; now `VideoListComponent` and `VideoSearchComponent`.
- Smoke run after implementing: `/search` lands on `/video-search` with "Video search" highlighted; a 5-result search filled the list and the Views header sorted it; no console errors. Example 8 in full is still for the user.
- Example 8 confirmed by the user, 2026-12-07.
- Review at close: nothing blocking. Left open: the page counts received videos beside the list (could drift if the list ever skips one); the list spec sets its own host size, so the real page layout is covered only by hand; a result count outside 1-10000 is not clamped (pre-existing, noted in `docs/IDEAS.md` for `search-errors`).
