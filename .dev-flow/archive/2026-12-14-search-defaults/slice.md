# USER-10: search-defaults

Status: done
Roadmap: USER-10 `search-defaults` (split from USER-6 on 2026-12-14)

## Goal

The user can set on `/profiles` what the search pages start with for a profile (video search's order and source filters, and the sort of the video lists), and the pages take them after a reload and on every profile switch, still changeable by hand.

## Out of scope

- The "Received" filters of video search (min / max minutes, min views, title) and the result count: they stay as they are.
- Source filters on the playlist and channel pages: they have none (R16). Those pages only get the default sort of their video list.
- The order of the playlist and channel lists themselves (they have no sort).
- Remembering the last hand-made filters per profile (search history): a default is set on `/profiles` only, never learned from a search.
- Stopping or changing a running search when the profile switches: its filters were already sent.
- The Downloaded files view (library view): its own sort and filters stay per browser session.

## Domain

- **Profile defaults** (`domain.md`), now with the search part.
- **Search defaults** (new): the part of a profile's defaults the search pages start with: source filters (upload period, length, features), source order, and the sort order of the video lists (key and direction); each may be unset (any time, any length, no features, relevance).
- **Source filter**, **source order**, **sort order**, **video list** (`domain.md`): unchanged words; the values are those video search offers today (`SourceFilter.Create`, `SortKey`).
- New rules: R85 (what may be stored, with R9's combination check: live and a length are refused together), R86 (when the defaults are put onto the pages).

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | a profile that never set search defaults | `GET /api/Profiles` | its `searchDefaults` has uploaded, length, order, sort and direction null and no features | `SearchDefaultsTests.ANewProfile_HasNoSearchDefaults` | [x] |
| 2 | one of the user's profiles with download defaults `merge`, 720, `mp4` | `PUT /api/Profiles/{id}/search-defaults` with uploaded `week`, length `long`, features `hd`, `subtitles`, order `views`, sort `date` `desc` | 200 with them; a later `GET` shows them, the download defaults unchanged; all null and no features clears them again | `SearchDefaultsTests.SearchDefaults_AreStoredAndCleared` | [x] |
| 3 | a profile with search defaults | a `PUT` with uploaded `decade`, feature `3d`, order `date`, sort `likes` or direction `up` (one at a time) | 400 naming the field; the stored defaults are unchanged (R85) | `SearchDefaultsTests.UnknownValues_AreRefused` (+ `SearchDefaultsParseTests`) | [x] |
| 4 | a profile | a `PUT` with feature `live` and length `short` | 400 "Live cannot be combined with a length." (R9's check, R85); nothing changes. A sort with no direction takes the first one (`title` asc, others desc); `relevance` keeps none | `SearchDefaultsParseTests.LiveWithLength_IsRefused`, `...MissingDirection_IsTheFirstOne`, `...Relevance_KeepsNoDirection` | [x] |
| 5 | a profile of another user, or no such id | `PUT .../search-defaults` | 404, nothing changes (R46) | `SearchDefaultsTests.AnotherUsersProfile_IsNotFound` | [x] |
| 6 | a video list holding results in relevance order | it is sorted to `views` `desc` from outside (not by a header click) | the rows show most viewed first and a later click on Views continues the cycle from there (reverses) | `video-list.spec.ts: sorts to a given key and direction` | [x] |
| 7 | after a reload, the profile list answers with a current profile whose search defaults are `week`, `long`, `hd`, `views`, `date` `desc` | the defaults are applied | video search's Uploaded, Length, HD and Order show them (filter summary too); the video lists of video search, the playlist panel and the channel panel sort by date, newest first | `search-defaults.spec.ts: puts the current profile's defaults on the search pages` | [x] |
| 8 | defaults applied, then the user picks Length `short` by hand | the profile list is read again with the same current profile and the same search defaults (e.g. after a rename) | Length stays `short` (R86: only a new current profile or new defaults apply) | `search-defaults.spec.ts: keeps hand changes while the profile and its defaults stay the same` (+ `puts new defaults of the current profile on the pages`, `does nothing before the profiles are read, nor for an older API without search defaults`) | [x] |
| 9 | defaults applied, a search running | the user switches to a profile without search defaults | the filters go back to any time, any length, no features, relevance; the lists sort by relevance (arrival order); the running search goes on and its results stay | `search-defaults.spec.ts: a profile switch puts that profile's defaults, a running search goes on` | [x] |
| 10 | `/profiles` | the user sets a profile's search defaults (uploaded, length, features, order, sort) | they are saved through `PUT .../search-defaults` and shown again after a reload; a refusal (e.g. Live with a length) puts the stored values back and says why; saving the current profile's defaults applies them to the search pages (example 7) | `profiles.component.spec.ts: the search defaults of each profile (USER-10)`; by hand (manual check) | [x] |

## Approach

1. `UtubeRest/Modules/Discovery/Contracts/`: expose the source filter and order names and the live/length check (from `SourceFilter`) so Profiles validates against the one list (R73). `Modules/Profiles/SearchDefaults.cs` (new): the named fields, `Parse` (R85), first direction of a sort.
2. `Modules/Profiles/Profile.cs` (search fields, nullable; features as one text column), `UserProfiles.SetSearchDefaults`, `ProfileStore.SetSearchDefaultsAsync` (in the one-transaction `WriteAsync`); migration `SearchDefaults` on `profiles_profile`.
3. `Modules/Profiles/ProfilesController.cs`: `PUT {id}/search-defaults`, `ProfileView.SearchDefaults`. Tests `UtubeRest.Tests/Profiles/SearchDefaultsTests.cs`, `SearchDefaultsParseTests.cs`; API snapshots (`openapi.json`, `routes.txt`).
4. `UtubeFront/src/app/video-list/video-list.ts`: `sortTo(key, direction)`.
5. `service/utube.service.ts` (`Profile.searchDefaults`, `setProfileSearchDefaults`); `video-search/search-defaults.ts` (new root service `SearchDefaultsOnPages`: watches `ProfileList.current` and puts its defaults on `VideoSearchSession`, `PlaylistSearchSession`, `ChannelSearchSession` when the profile id or its defaults change, R86), started by `AppComponent`.
6. `profiles/profile-list.ts` (`setSearchDefaults`, like `setDefaults`), `profiles/profiles.component.*`: a folded "Search defaults" part per profile with the same choices as the video search filters plus the sort.
7. Docs: `docs/dev/reference.md` (route, `/profiles`, search pages), `docs/user/using.md`, `domain.md` R85/R86 status.

## Manual check

- [ ] On `/profiles`, set this week, long, HD, most viewed and sort by date (newest first) on the current profile; open video search: the filters show them, a search returns results sorted by date.
- [ ] Change Length by hand, rename a profile on `/profiles`, come back: Length is still the hand-picked one.
- [ ] Switch to a profile without search defaults during a search: the filters clear, the search goes on, the list goes back to arrival order.
- [ ] Open a playlist's videos: sorted by the current profile's default sort.
- [ ] Reload: the current profile's defaults are on the page again.
- [ ] Set Live together with a length on `/profiles`: refused with the message, the old values come back.

## Notes

- 2026-12-14: examples 1-10 approved by the user.
- 2026-12-14, decided with the user: defaults go onto the pages when the current profile is first known after a reload, on every profile switch, and when the current profile's search defaults change; hand changes stay otherwise (R86). One default sort per profile, for all three video lists (video search, playlist panel, channel panel).
- No new `yt-dlp` behaviour is relied on: the source filters and order are those video search already sends (`SourceFilterTests`), so nothing was tried in the container.
- Own endpoint (`PUT {id}/search-defaults`) rather than widening `PUT {id}/defaults`, so the format picker part (R83) and its tests stay as they are.
- Implementation (2026-12-14): examples 4 (live with a length; relevance) and 5 passed when first written: `SourceFilter.Create`, reached through the new Discovery contract `SourceFilterCheck`, already refuses live with a length, and R46's "no such profile" gives the 404; only the missing direction of example 4 was red. Examples 7-9 share one service; all five of its specs were red on assertions before the green step (the service and the API type existed as stubs first, so the red was not a compile error). The API snapshots (`openapi.json`, `routes.txt`) gained the route and the new fields, with no removals. Missing `searchDefaults` (an older API) counts as none.
- The sort on `/profiles` is one choice of key and direction (`date:desc`), sent as `sort` and `sortDirection`.
- The production build's initial bundle is now 25.42 kB over the 1 MB warning budget (19.47 kB after USER-6); updated in `known-gaps-and-bugs.md`.
- Review (2026-12-14, `/code-review` medium on the uncommitted slice): four nits, all fixed. `VideoList.sortTo` starts the table at the top again when the order changes (a list already on screen keeps its scroll, as after a header click); the filter words live once in `video-search/filter-choices.ts` for video search and `/profiles`; a sort without a direction takes its first one on `/profiles` and on the pages (`firstDirection` in `search-sort.ts`); the page service is `SearchDefaultsOnPages`, apart from the API type `SearchDefaults`.
- Close (2026-12-14): closed with the six manual checks not run, at the user's word; they wait as P1-P6 in `docs/dev/manual-checks.md` (section 3, run A). Tests: 598 backend, 322 frontend; both builds pass; the Docker images were rebuilt.
