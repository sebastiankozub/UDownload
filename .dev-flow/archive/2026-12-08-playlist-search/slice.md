# playlist-search: search playlists, see a playlist's videos beside the results

Status: done (2026-12-08)
Roadmap: M1 #5   MVP refs: S7 (also S6: playlists only when asked for)

## Goal

The user can search YouTube for playlists on a "Playlist search" page and, by clicking one, see that playlist's videos stream into a panel on the right, from which a video opens in the format picker.

## Out of scope

- Channel search and the channel panel (`channel-search`), search inside a channel (`search-in-channel`).
- Source filters (upload period, length, features, order) and duration / views filters on playlists: the page has phrase, count and title only ([decision 001](../../decisions/001-search-pages.md), answer 3).
- Video count, description or update date of a playlist in the result list: flat playlist search does not return them (see Notes).
- Pasting a playlist URL (S10), bookmarking (S11), paging.
- Downloading a whole playlist.
- Sorting the playlist results by column; the panel's video list sorts as on the video page because it reuses `VideoList`.

## Domain

- **Playlist**: a YouTube list of videos, known by its id (letters, digits, `-`, `_`, e.g. `PLOzDu-MXXLlgKMA3S2FXY_XVyDrukc0si`, `RDCLAK5uy_...` for a YouTube Music mix). A playlist search result shows title, channel (may be missing) and thumbnail.
- **Playlist panel**: right side box of the playlist search page; lists the videos of the opened playlist in a video list, with its own count and status. Opening another playlist replaces it.
- **Search session** now exists per search page; the playlist search session holds both the playlist results and the panel.
- New rules (added to `domain.md`):
  - R15 The browser sends a playlist id, never a URL; an id that is not letters, digits, `-` or `_` is rejected before `yt-dlp` runs.
  - R16 A playlist search asks YouTube for playlists only and takes no source filter, duration or views filter.
- Kept: R4 (quoting), R6 (id and title), R7 (listed once, per playlist search and per panel), R12 (failures), R14 (leaving the page keeps the session, panel included).

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | a saved playlist search line (`ie_key` `YoutubeTab`, id `PLOzDu-...`, title, channel, two thumbnails) | parsed as a playlist | playlist result with id, title, channel, channel url, smallest thumbnail, url `https://www.youtube.com/playlist?list=<id>` | `PlaylistResultParserTests.Parses_playlist_line` (fixture `search-playlists.jsonl`) | [x] |
| 2 | a video line, a line without id or title, a broken line | parsed as a playlist | nothing | `PlaylistResultParserTests.Drops_non_playlists_and_incomplete_lines` | [x] |
| 3 | a playlist line without `channel` (seen in the container) | parsed | result with no channel, still listed | `PlaylistResultParserTests.Channel_may_be_missing` | [x] |
| 4 | phrase `lofi`, count 25 | playlist search command built | `--playlist-end 25` and the quoted results URL with `sp=EgIQAw%3D%3D` (playlists only); a phrase with `'` stays quoted | `SearchCommandTests.Playlist_search_asks_for_playlists`, `..Playlist_search_phrase_stays_quoted` | [x] |
| 5 | `type=playlist` with `uploaded=week`, or with `minDuration`/`minViews` | search requested | rejected (`rejected` failure on the stream, 400 on plain GET); unknown `type=foo` rejected too | `SearchKindTests.Playlist_rejects_source_and_number_filters`, `..Unknown_type_rejected` | [x] |
| 6 | playlist search with title filter `rain`, and the same playlist twice in the output | lines accepted | only titles containing `rain` (text or `/regex/`), each playlist once | `PlaylistResultsTests.Title_filter_and_listed_once` | [x] |
| 7 | playlist id `PLOzDu-MXXLlgKMA3S2FXY_XVyDrukc0si`, count 20 | playlist videos command built | `--playlist-end 20` and quoted `https://www.youtube.com/playlist?list=<id>`; count outside 1..10000 gives 10000 as on search | `PlaylistCommandTests.Lists_playlist_videos` | [x] |
| 8 | id empty, `PL x`, `PL';rm`, or a URL | playlist videos requested | rejected before `yt-dlp` runs (R15) | `PlaylistCommandTests.Rejects_ids_that_are_not_ids` | [x] |
| 9 | saved lines of a playlist's videos (`ie_key` `Youtube`, `playlist_count` 29) | accepted for the panel | videos as on video search (date approximate), each once; the playlist's total 29 is known | `SearchResultsTests.Playlist_videos_are_videos` (fixture `playlist-videos.jsonl`) | [x] |
| 10 | stderr `ERROR: [youtube:tab] PLx: Unable to download API page: HTTP Error 400: Bad Request`, exit 1 | failure read | `failed` with that message (shown as "Playlist failed: ...") | `SearchFailureTests.Unknown_playlist_fails` (fixture `stderr-unknown-playlist.txt`) | [x] |
| 11 | a playlist search with results and an open panel streaming | user leaves the page and comes back; then opens another playlist | both lists and statuses are still there (R14); opening another playlist closes the first panel stream and clears the panel | `playlist-search.component.spec.ts` (fake `EVENT_SOURCE`, 6 specs) | [x] |
| 12 | page with results | by hand | layout: results left, panel right; clicking a panel video opens `/manifest/<id>`; menu "Playlist search" | manual | [x] |

Twelve rows: rows 11 and 12 are the frontend; rows 1-3 and 7-8 are small and could be one test class each.

## Approach

Backend (`UtubeRest`, test-first):

1. `UtubeRest.Tests/Fixtures/search-playlists.jsonl`, `playlist-videos.jsonl`, `stderr-unknown-playlist.txt`: saved from the container runs in Notes.
2. `ViewModel/PlaylistResult.cs` (new): id, title, channel, channelUrl, thumbnail, webpageUrl.
3. `Service/PlaylistResultParser.cs` (new) beside `SearchResultParser.cs`; share the thumbnail pick.
4. `Service/SearchCommand.cs`: playlist search (fixed `sp=EgIQAw%3D%3D`). New `Service/PlaylistCommand.cs`: id check (R15) and playlist URL.
5. `Service/SearchKind.cs` (new, or in `SourceFilter.cs`): `type=video|playlist`, R16 checks.
6. `Service/PlaylistResults.cs` (new): title filter (reuse `SearchFilter`'s title match) and once-only, as `SearchResults`.
7. `Service/YtService.cs`: `SearchPlaylistsStreamAsync`, `PlaylistVideosStreamAsync` on the same streaming path as `SearchStreamAsync` (timeout, failure, log).
8. `Controllers/SearchController.cs`: `type` on `Search` and `Search/stream`; new `GET /api/Search/playlist/stream?id=&count=` (SSE as video search; `done` carries `{ playlistCount }`). Videos of the playlist use the existing `SearchResult`.

Frontend (`UtubeFront`):

9. `service/utube.service.ts`: `PlaylistResult`, `getPlaylistSearchStreamUrl`, `getPlaylistVideosStreamUrl`.
10. Extract the stream handling of `VideoSearchSession` (open, received count, done / failed / error, stop) into a small reusable class so the session and the panel share it; `video-search.component.spec.ts` must stay green.
11. `playlist-search/` (new): `playlist-search-session.ts` (root service: results, panel `VideoList`, two streams) + spec, `playlist-search.component.*` with a plain virtual-scroll list of playlists on the left and `<app-video-list>` in the right side box.
12. `app-routing.module.ts`, `app.module.ts`, menu in `app.component.html`, card in `home/`.
13. `CLAUDE.md` (endpoints, routes), `domain.md` (R15, R16 rows enforced/tested).

## Manual check

Restart the backend first (lessons: the frontend reloads, the backend does not); run one video search to check cookies.

- [x] Menu "Playlist search": search `lofi`, 20 → playlists appear as they arrive with thumbnail, title, channel; status "Done. Received 20 playlist(s)."
- [x] Title filter `/rain/` → only matching playlists.
- [x] Click a playlist → panel opens on the right, its videos stream in with duration, views, `~` date; status shows received of total (e.g. "Done. 20 of 29 videos.").
- [x] Sort the panel by views; click a video → format picker of that video; Back → page, results and panel still there.
- [x] Click another playlist while the panel streams → panel clears, the new playlist streams, the old one stops.
- [x] Panel count 10000 on a big playlist, Stop → status "Stopped after N".
- [x] Video search still works and keeps its own results.
- [x] `docker compose -f docker-compose.yml build` passes (2026-12-08) (lessons: VS Docker mode skips the Dockerfile).

## Notes

Container checks on 2026-12-08, image `utuberest:latest`, `yt-dlp 2026.12.06`, without cookies:

- Playlist search: `yt-dlp --js-runtime node --flat-playlist --lazy-playlist --extractor-args youtubetab:approximate_date --dump-json --playlist-end 25 "https://www.youtube.com/results?search_query=lofi&sp=EgIQAw%3D%3D"` → 25 lines, exit 0. Every line `ie_key` `YoutubeTab`, `_type` `url`, `url`/`webpage_url` `https://www.youtube.com/playlist?list=<id>`, `title`, `channel`, `channel_id`, `channel_url`, `uploader`, 2-3 `thumbnails`. `channel` null on one line. `description`, `playlist_count`, `view_count` always null. Ids include short ones (`PLaklDK5Yxuss`) and a YouTube Music mix `RDCLAK5uy_nZJzoZEBYRptA2XXskbxGTvKkevapT_F4` (channel "YouTube Music").
- Playlist videos: same flags with `--playlist-end 4 "https://www.youtube.com/playlist?list=<id>"` → 4 lines, exit 0, `ie_key` `Youtube`, with duration, view_count, approximate `upload_date`, no description; `playlist_count` 29 (and 68 for the `RD...` mix, which listed fine), `playlist_title` set. The existing `SearchResultParser` reads them as videos.
- Unknown id `PLdoesnotexist000`: exit 1, `ERROR: [youtube:tab] PLdoesnotexist000: Unable to download API page: HTTP Error 400: Bad Request (caused by <HTTPError 400: Bad Request>)`. `SearchFailure.From` gives `failed` with that message today.
- Fixtures for rows 1, 9 and 10 are saved from these commands (re-run them in the container when implementing; the scratch copies may be gone).

Implementation, 2026-12-08:

- Example 10 passed as soon as it was written: `SearchFailure.From` already reads the error line. The test stays as a guard.
- Search lines carry `playlist_count` too (the count asked of `ytsearch`), so `SearchResults.PlaylistCount` means something only for a playlist listing; a first extra test that assumed otherwise was wrong and removed.
- The id check uses `\z`, not `$`: .NET's `$` also matches before a trailing newline (`PLx\n` is in `PlaylistCommandTests`).
- `SearchStream` (`UtubeFront/src/app/search-stream.ts`) now holds what `VideoSearchSession` did with its stream; the video search session, the playlist search and the panel use it. Video search status texts are unchanged (its 8 specs stayed green). `EVENT_SOURCE` moved there and is re-exported from `video-search-session.ts`; the fake stream moved to `testing/fake-stream.ts`.
- `YtService` runs searches, playlist searches and playlist listings through one `StreamListingAsync`; the controller shares `CreateSearch` and `RunStreamAsync` between `Search/stream` and `Search/playlist/stream`.
- `app.component.spec.ts` lists the menu, so it now expects "Playlist search".
- The panel's video list needs about 820 px; the playlist column is 380 px wide, so the page is meant for a wide window.

Code review fixes, 2026-12-08:

- A playlist search lists only entries whose `url` is a `/playlist?list=` URL: channels and radio mixes are `youtube:tab` entries too (the test lines for them are made up, not saved output).
- The panel closes its stream before reading the `done` data, so unreadable data can no longer leave an EventSource that reconnects and lists the playlist again.
- `SearchResults` reads `playlist_count` from the first line only; before, a search with a source filter (`playlist_count` null) parsed every line twice.
- `q` is nullable on `GET /api/Search` and `Search/stream`, so a missing `q` is the documented `rejected` event (and a 400 with the message) instead of MVC's automatic 400; the plain GET passes the request's cancellation on.

Closed 2026-12-08: manual checks confirmed by the user; backend 124 tests, frontend 52 of 53 specs (the known `FileQualityPickerComponent` scaffold failure).
