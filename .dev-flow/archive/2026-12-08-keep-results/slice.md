# keep-results: results survive page changes

Status: done
Roadmap: M1 #4b   MVP refs: - (prepares S7; decision 001, answer 4)

## Goal

The user can open a video's formats, or any other page, and come back to Video search to find the same phrase, filters, results, sort order, status line and scroll position, with a running search still running.

## Out of scope

- Surviving a browser reload or a new tab (would need `sessionStorage`; bookmarkable searches are S11, slice `paste-and-bookmark`).
- More than one remembered search, search history (M3 `search-history`).
- Playlist and channel panels: this slice only makes the video list reusable for them.
- Backend changes: none.

## Domain

- New word **Search session**: the state of the last search on one search page: search query, video list, received count, status line, whether it is running. Lives as long as the app is open; a new search replaces it, a reload drops it.
- **Video list** becomes a plain class (`VideoList`): results in arrival order, sorted view, sort order, `add`, `clear`, `sortBy`. `VideoListComponent` only draws a `VideoList` it is given.
- New rule **R14**: leaving a search page neither stops nor clears its search session; only Stop, a new search or a reload ends it.

## Examples = tests

Frontend Karma specs. `VideoSearchComponent` specs recreate the component (as the router does) and use a fake `EventSource` factory.

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | an empty `VideoList` | three videos are added | `sorted` keeps arrival order | `video-list.spec.ts` "keeps arrival order" | [x] |
| 2 | a `VideoList` with videos of 10, 1000, 100 views | `sortBy('views')` three times | views desc, views asc, arrival order | `video-list.spec.ts` "cycles a sort" | [x] |
| 3 | a `VideoList` sorted by views desc | a video is added, then the list is cleared and two added | each new video lands in place; sort order stays after `clear` | `video-list.spec.ts` "keeps the sort on add and clear" | [x] |
| 4 | a `VideoListComponent` given a `VideoList` | the header Views is clicked | rows redraw sorted, header shows ▼; the given `VideoList` is sorted too | `video-list.component.spec.ts` (existing specs moved onto an input) | [x] |
| 5 | phrase, count and filters were changed on Video search | the page is destroyed and created again | the form shows the same phrase, count, filters and filter summary | `video-search.component.spec.ts` "keeps the query" | [x] |
| 6 | a finished search with 3 results, sorted by views | the page is recreated | the same 3 rows in the same order, status "Done. Received 3 result(s)." | `video-search.component.spec.ts` "keeps results and status" | [x] |
| 7 | a running search, page destroyed | 2 results and `done` arrive while away, then the page is created again | 2 rows, status "Done. Received 2 result(s).", stream closed; destroying the page did not close the stream | `video-search.component.spec.ts` "runs on while away" | [x] |
| 8 | a running search, page left and opened again | Stop is clicked | stream closed, status "Stopped after n result(s)." | `video-search.component.spec.ts` "stops after coming back" | [x] |
| 9 | a search failed while away | the page is opened again | status shows the failure ("Search failed: ...") | `video-search.component.spec.ts` "shows a failure from while away" | [x] |
| 10 | 200 results, scrolled to row ~120 | a title is clicked, then browser Back (and once via the menu) | same rows in view, same sort, status line in the bottom bar | by hand | [x] |

## Approach

1. `UtubeFront/src/app/video-list/video-list.ts`: new `VideoList` class (logic moved from `VideoListComponent`, uses `search-sort.ts`) + `video-list.spec.ts`.
2. `video-list/video-list.component.ts|html|spec.ts`: `@Input() list: VideoList`; keeps `rowHeight`, formatters; scroll offset saved into the list (`scrollOffset`) on every scroll and restored when the viewport is drawn again.
3. `video-search/video-search-session.ts`: new `VideoSearchSession` service (`providedIn: 'root'`) holding query and filter fields, `VideoList`, `received`, `statusMessage`, `isSearching`, the `EventSource`; `start(...)`, `stop()`; `EventSource` created through an injectable factory so specs can fake it. Moves the stream handling out of `VideoSearchComponent`.
4. `video-search/video-search.component.ts|html`: binds to the session; `ngOnDestroy` only clears the bottom bar, no longer closes the stream. New `video-search.component.spec.ts`.
5. `.dev-flow/domain.md`: Search session, Video list, R14. `CLAUDE.md`: `VideoListComponent` / `VideoSearchComponent` notes.

## Manual check

- [x] Search "lofi" with 200 results and a filter, sort by Views, scroll to the middle, open a video, Back: same phrase, filter summary, rows, sort, scroll, status.
- [x] Same via menu → Downloaded files → menu → Video search.
- [x] Start a 1000-result search, open Downloaded files at once, wait, come back: count has grown or is Done; Stop works if still running.
- [x] Reload the page: empty Video search (expected).
- [x] Container log shows only one `yt-dlp` search per search started (no restart on return).

## Notes

- Decided with the user (2026-12-07): a running search keeps running while away; the scroll position is restored.
- No `yt-dlp` behaviour is relied on; nothing to verify in the container.
- Filter inputs got `name` attributes so the spec can find them.
- `npm test`: 45 of 46 pass on 2026-12-07; the one failure is the scaffold `FileQualityPickerComponent` spec (`docs/IDEAS.md`). New specs alone: `npx ng test --watch=false --browsers=ChromeHeadless --include='src/app/video-*/**/*.spec.ts'`.
- A viewport made together with its page (coming back with results) measured itself as 0 px high and drew only its buffer rows, leaving the rest of the table empty. `VideoListComponent` now calls `checkViewportSize()` before restoring the scroll. Found by hand 2026-12-07, checked in the browser (measured 782 px = real 782 px, rows 22-48 drawn at offset 2000).
- Manual checks confirmed by the user on 2026-12-08.
