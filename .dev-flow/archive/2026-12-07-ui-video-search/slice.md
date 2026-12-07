# ui-video-search: video search in Material style, fast with many results

Status: done
Roadmap: U2 (M2)   MVP refs: S2, S3, S4, S12 (look only)

## Goal

The user can read and use video search easily: a tidy search row, filters folded away with a summary of what is set, and a results list that stays smooth with thousands of rows.

## Out of scope

- New search features or changed filter rules; the API is unchanged.
- Renaming the page (`video-search-page`), keeping results across pages (`keep-results`), bookmarking (S11).
- Explaining a rejected or failed search (`search-errors`).
- Other pages (`ui-other-pages`).

## Domain

- **Search query**, **Source filter**, **Local filter**, **Sort order**, **Approximate date**, **Live status**: shown, not changed.
- R5: an approximate date stays marked (`~`).
- R11: live with a length or duration is still refused before searching.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | no filter set | the summary is made | empty: the panel shows "No filters" | `filter-summary.spec.ts`: no filters | [x] |
| 2 | uploaded `week`, length `long`, features `hd`, `4k`, order `views` | the summary is made | `this week`, `over 20 min`, `HD`, `4K`, `most viewed` | `filter-summary.spec.ts`: YouTube filters in words | [x] |
| 3 | min 10, max 60 minutes; min views 1000; title `/remix/` | the summary is made | `10–60 min`, `≥ 1,000 views`, `title /remix/`; only min gives `≥ 10 min`, only max `≤ 60 min` | `filter-summary.spec.ts`: local filters in words | [x] |
| 4 | results sorted by views, desc, with unknown values | a new result arrives | it is put in its place: same order as sorting everything again, unknown values last | `search-sort.spec.ts`: inserting keeps the sort | [x] |
| 5 | sort order relevance | a new result arrives | it is added at the end | `search-sort.spec.ts`: relevance appends | [x] |
| 6 | the page in both themes | opened | search row (phrase, count, Search), a folded "Filters" panel with the summary, results with thumbnail, title, live badge, channel with verified mark, duration, views, `~date`, sortable headers that stay visible while scrolling | by hand | [x] |
| 7 | a search for `lofi`, count 2000 | results arrive and the list is scrolled | the page stays responsive: scrolling is smooth, the phrase can be typed into, Stop works at once | by hand | [x] |
| 8 | the running app | every filter, sorting, live with a duration, Stop, opening a result | works as before | by hand | [x] |

## Approach

1. `UtubeFront/src/app/search-stream/filter-summary.ts` (new, plain) and `.spec.ts`: filter values to short words.
2. `UtubeFront/src/app/search-stream/search-sort.ts` and `.spec.ts`: `insertSorted`, so an arriving result is not followed by a sort of the whole list.
3. `UtubeFront/src/app/app.module.ts`: Material form field, input, select, checkbox, expansion panel; CDK scrolling.
4. `search-stream.component.html` / `.ts` / `.css` (new): Material search row and filters panel; results as rows in a virtual scroll list (only visible rows are drawn) with a sticky header.
5. `UtubeFront/src/styles.scss`: drop the temporary page rules this page no longer needs, if no other page uses them.
6. Docs: `copilot-instructions.md` frontend section.

## Manual check

- [x] `npx ng test --watch=false --browsers=ChromeHeadless` green apart from the known scaffold spec; development and production builds clean.
- [x] Examples 6-8 after restarting `ng serve`.

## Notes

- Today every arriving result re-sorts the whole list and redraws all rows (`applySort` in `search-stream.component.ts`); with up to 10000 results that is the slow part (decision 002 risk).
- Order: the roadmap puts `video-search-page` first; the user started this slice first.
- Decided with the user: compact table-style rows drawn only while visible (not cards); the filters panel starts folded, its summary always visible.
- Decided with the user: the Material parts and animations take the initial bundle to ~707 kB, so the `angular.json` budget warning was raised from 500 kB to 1 MB (error from 1 MB to 2 MB).
