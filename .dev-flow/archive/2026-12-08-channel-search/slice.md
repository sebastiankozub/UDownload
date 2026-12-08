# channel-search: search channels, see a channel's videos beside the results

Status: done (2026-12-08)
Roadmap: M1 #6   MVP refs: S7 (also S6: channels only when asked for)

## Goal

The user can search YouTube for channels on a "Channel search" page and, by clicking one, see that channel's videos stream into a panel on the right, from which a video opens in the format picker.

## Out of scope

- Search inside the opened channel (`search-in-channel`, S8).
- Source filters (upload period, length, features, order) and duration / views filters on channels: the page has phrase, count and title only ([decision 001](../../decisions/001-search-pages.md), answer 3). The title filter matches the channel name.
- Shorts, live streams and playlists of a channel: the panel lists the channel's "Videos" tab only (`/channel/<id>/videos`).
- Total video count of a channel: the videos tab does not tell it (`playlist_count` is null, see Notes), so the panel says "Done. Received N video(s)." without "of M".
- Channel name in the panel's Channel column: channel video lines carry no `channel` (see Notes); the panel header names the channel instead.
- Sorting the channel results by column (followers etc.); the panel's video list sorts as on the video page.
- Pasting a channel URL or `@handle` (S10), bookmarking (S11), paging, subscribing.

## Domain

- **Channel** (new): a YouTube channel, known by its id (`UC` and 22 letters, digits, `-`, `_`). A channel search result shows avatar, name, handle (`@name`, may be missing), follower count (may be missing), verified mark and a short description.
- **Channel panel** (new): right side box of the channel search page; lists the videos of the opened channel's videos tab in a video list, with its own count and status. Opening another channel replaces it.
- **Search page**, **Search result**: channel search is the third search page.
- New rule:
  - R17 The browser sends a channel id, never a URL or handle; an id that is not `UC` plus 22 letters, digits, `-` or `_` is rejected before `yt-dlp` runs.
- Widened: R16 (a channel search, like a playlist search, asks YouTube for channels only and takes no source filter, duration or views filter), R7 (a channel search lists a channel once, a channel panel a video once).
- Kept: R4 (quoting), R6 (id and title), R12 (failures), R14 (leaving the page keeps the session, panel included).

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | a saved channel search line (`ie_key` `YoutubeTab`, url `/channel/UCSJ4g...`, "Lofi Girl", 15800000 followers, verified, `@LofiGirl`, avatars 88 and 176 px) | parsed as a channel | channel result with id, name, handle, followers, verified, description, smallest avatar, url `https://www.youtube.com/channel/<id>`; an avatar starting with `//` gets `https:`, a name is trimmed | `ChannelResultParserTests.Parses_channel_line`, `..Avatar_without_scheme_gets_https_and_name_is_trimmed` (fixture `search-channels.jsonl`) | [x] |
| 2 | a "- Topic" channel line (no followers, no handle, verified null) | parsed | result listed, followers and handle empty, not verified | `ChannelResultParserTests.Topic_channel_has_no_handle_or_followers` | [x] |
| 3 | a playlist line, a video line, a line without id or name, a broken line | parsed as a channel | nothing | `ChannelResultParserTests.Drops_non_channels_and_incomplete_lines` | [x] |
| 4 | phrase `lofi`, count 25 | channel search command built | `--playlist-end 25` and the quoted results URL with `sp=EgIQAg%3D%3D` (channels only); a phrase with `'` stays quoted | `SearchCommandTests.Channel_search_asks_for_channels`, `..Channel_search_phrase_stays_quoted` | [x] |
| 5 | `type=channel` with `uploaded=week`, or with `minDuration`/`minViews` | search requested | rejected (`rejected` failure on the stream, 400 on plain GET) (R16) | `SearchKindTests.Channel_rejects_source_and_number_filters` | [x] |
| 6 | channel search with title filter `girl`, and the same channel twice in the output | lines accepted | only names containing `girl` (text or `/regex/`), each channel once | `ChannelResultsTests.Title_filter_and_listed_once` | [x] |
| 7 | channel id `UCSJ4gkVC6NrvII8umztf0Ow`, count 20 | channel videos command built | `--playlist-end 20` and quoted `https://www.youtube.com/channel/<id>/videos`; count outside 1..10000 gives 10000 | `ChannelCommandTests.Lists_channel_videos` | [x] |
| 8 | id empty, `UCx` (too short), `PLOzDu-...` (a playlist), `@LofiGirl`, `UC...';rm`, a URL, an id followed by a newline | channel videos requested | rejected before `yt-dlp` runs (R17) | `ChannelCommandTests.Rejects_ids_that_are_not_channel_ids` | [x] |
| 9 | saved lines of a channel's videos tab (`ie_key` `Youtube`, `playlist_count` null, `channel` null, one without `view_count`) | accepted for the panel | videos as on video search (date approximate), each once; no total count | `SearchResultsTests.Channel_videos_are_videos` (fixture `channel-videos.jsonl`) | [x] |
| 10 | stderr `ERROR: [youtube:tab] UC...: This channel does not have a videos tab`, exit 1; and `... YouTube said: This channel does not exist.` | failure read | `failed` with that message (shown as "Channel failed: ...") | `SearchFailureTests.Channel_without_videos_tab_fails`, `..Unknown_channel_fails` (fixtures `stderr-channel-no-videos-tab.txt`, `stderr-unknown-channel.txt`) | [x] |
| 11 | a channel search with results and an open panel streaming | user leaves the page and comes back; then opens another channel | both lists and statuses are still there (R14); opening another channel closes the first panel stream and clears the panel | `channel-search.component.spec.ts` (fake `EVENT_SOURCE`) | [x] |
| 12 | page with results | by hand | layout: channels left (avatar, name, handle, followers, verified), panel right; clicking a panel video opens `/manifest/<id>`; menu "Channel search" | manual | [x] |

Twelve rows, like `playlist-search`: rows 1-3 are one test class and 7-8 another, so the code is smaller than the count suggests. If that is too much, split: backend (rows 1-10) and page (11-12).

## Approach

Backend (`UtubeRest`, test-first):

1. `UtubeRest.Tests/Fixtures/search-channels.jsonl`, `channel-videos.jsonl`, `stderr-channel-no-videos-tab.txt`, `stderr-unknown-channel.txt`: saved from the container runs in Notes (re-run them; scratch copies may be gone).
2. `ViewModel/ChannelResult.cs` (new): id, title, handle, followers, verified, description, thumbnail, webpageUrl.
3. `Service/ChannelResultParser.cs` (new) beside `PlaylistResultParser.cs`; a line counts only when its `url` starts with `https://www.youtube.com/channel/`.
4. `Service/SearchCommand.cs`: `BuildChannelSearch` (fixed `sp=EgIQAg%3D%3D`). New `Service/ChannelCommand.cs`: id check (R17) and `/channel/<id>/videos` URL, like `PlaylistCommand.cs`.
5. `Service/SearchKind.cs`: `type=channel`; R16 check for channels too (replace `IsPlaylist` checks with "not video").
6. `Service/ChannelResults.cs` (new), or make `PlaylistResults` generic over the parser if that stays short: title filter and once-only.
7. `Service/YtService.cs`: `SearchChannelsStreamAsync`, `ChannelVideosStreamAsync` through `StreamListingAsync`.
8. `Controllers/SearchController.cs`: `type=channel` on `Search` and `Search/stream`; new `GET /api/Search/channel/stream?id=&count=` (SSE as the playlist panel; `done` with no data needed beyond `complete`).

Frontend (`UtubeFront`):

9. `service/utube.service.ts`: `ChannelResult`, `getChannelSearchStreamUrl`, `getChannelVideosStreamUrl`; `type` accepts `'channel'`.
10. `channel-search/` (new): `channel-search-session.ts` (root service, like `PlaylistSearchSession`) + `channel-search.component.*` with a virtual-scroll list of channels (round avatar, name, handle, followers via `formatting.ts`, verified mark) on the left and `<app-video-list>` in the right side box. Take what both pages share (count clamp, panel layout CSS) out of `playlist-search/` where it is cheap; the playlist specs must stay green.
11. `app-routing.module.ts`, `app.module.ts`, menu in `app.component.html` (and `app.component.spec.ts`, which lists the menu), card in `home/`.
12. `CLAUDE.md` (endpoints, routes), `domain.md` (R16, R17 enforced/tested), roadmap.

## Manual check

Restart the backend first (lessons: the frontend reloads, the backend does not); run one video search to check cookies.

- [x] Menu "Channel search": search `lofi`, 20 → channels appear with avatar, name, `@handle`, followers, verified mark; status "Done. Received 20 channel(s)."
- [x] Title filter `/girl/` → only matching channels.
- [x] Click "Lofi Girl" → panel opens on the right, newest videos stream in with duration, views, `~` date; status "Done. Received 20 video(s)."
- [x] Click a "- Topic" channel → status "Channel failed: ... This channel does not have a videos tab" (no empty "Done").
- [x] Sort the panel by views; click a video → format picker; Back → page, results and panel still there.
- [x] Click another channel while the panel streams → panel clears, the new channel streams, the old one stops.
- [x] Panel count 10000 on a big channel, Stop → "Stopped after N".
- [x] Video and playlist search still work and keep their own results.
- [x] `docker compose -f docker-compose.yml build` passes (2026-12-08) (lessons: VS Docker mode skips the Dockerfile).

## Notes

Container checks on 2026-12-08, image `utuberest:latest`, `yt-dlp 2026.12.06`, without cookies. Flags as in `SearchCommand.Flat`: `yt-dlp --js-runtime node --flat-playlist --lazy-playlist --extractor-args youtubetab:approximate_date --dump-json`.

- Channel search: `... --playlist-end 25 "https://www.youtube.com/results?search_query=lofi&sp=EgIQAg%3D%3D"` → 25 lines, exit 0. Every line `ie_key` `YoutubeTab`, `_type` `url`, `url`/`webpage_url`/`channel_url` `https://www.youtube.com/channel/<id>`, all ids `UC` + 22 characters. Fields: `title` (= `channel`), `channel_follower_count`, `channel_is_verified` (true or null), `uploader_id` (`@handle`) and `uploader_url`, `description`, 2 `thumbnails` (avatar 88 and 176 px, `https://yt3.ggpht.com/...`). "- Topic" channels have no handle and often no follower count; one name had spaces around it (`" Lofi Song "`: trim). `playlist_count` null.
- Channel videos: `... --playlist-end 4 "https://www.youtube.com/channel/UCSJ4gkVC6NrvII8umztf0Ow/videos"` → 4 lines, exit 0, `ie_key` `Youtube`, newest first, with `duration`, `view_count` (null on the newest, a day old), approximate `upload_date`; `channel`, `channel_id`, `uploader`, `description` null; `playlist_count` null; `playlist_channel` and `playlist_title` ("Lofi Girl - Videos") set.
- Topic channel `UCi5YpRRZmwegT235crEZ2YQ` (Lofi Girl - Topic): exit 1, `ERROR: [youtube:tab] UCi5YpRRZmwegT235crEZ2YQ: This channel does not have a videos tab`.
- Unknown `UCdoesnotexist0000000000`: exit 1, `WARNING: ... This channel does not exist.` then `ERROR: [youtube:tab] UCdoesnotexist0000000000: YouTube said: This channel does not exist.`
- `SearchFailure.From` already turns both errors into `failed` with the ERROR line, so row 10 may pass at once (kept as a guard, as in `playlist-search`).

Shaping decisions, 2026-12-08 (user):

- R17 uses the strict `UC` + 22 characters rule, not the looser playlist id rule.
- "- Topic" channels stay in the results; opening one without a videos tab shows the failure.
- One slice with 12 examples, no split.

Implementation, 2026-12-08:

- Fixtures are 6 channel lines and the 4 video lines from the container runs above, plus the two ERROR lines (the unknown channel keeps its WARNING line).
- Some avatars come as `//yt3.ggpht.com/...` (2 of 6 saved lines): the parser adds `https:`. Added to example 1.
- `PlaylistResults` and the new `ChannelResults` are one `TabResults<T>` (`Service/TabResults.cs`) over `ITabResult` (id and title); `PlaylistResults.cs` is gone, its tests are unchanged.
- `SearchKindTests.Unknown_type_rejected` had `channel` as an unknown type; it now uses `channels`.
- Examples 9 and 10 passed as soon as they were written: `SearchResults` reads channel videos and `SearchFailure.From` reads both errors. Kept as guards.
- Frontend: `clampCount` moved to `search-stream.ts` (video, playlist and channel sessions use it); the panel page layout moved from `playlist-search.component.css` to `search-panel-page.css`; the playlist page keeps its old class names next to the shared ones (`results`, `item-title`, `item-sub`), so its specs are unchanged. `ChannelSearchComponent` repeats the viewport and bottom-bar code of `PlaylistSearchComponent` (about 40 lines); not extracted.
- The channel row shows "@handle · 15,800,000 subscribers", or "-" when YouTube tells neither; the description is the row's tooltip.

Closed 2026-12-08: manual checks confirmed by the user; backend 164 tests, frontend 58 of 59 specs (the known `FileQualityPickerComponent` scaffold failure); code review (low) found nothing.
