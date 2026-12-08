# paste-url: list the videos of a pasted YouTube link

Status: done
Roadmap: M1 #8   MVP refs: S10

## Goal

On a page of its own ("Paste URL" in the menu), the user can paste a YouTube search, playlist or `/channel/UC...` link and see its videos in a video list, with count, Load, Stop and status as on the other search pages.

## Out of scope

- Video links of any form (`watch?v=`, also with `&list=`; `youtu.be/`, `/shorts/`, `/live/`): slice `paste-video`. They are rejected here with "not supported yet".
- Channels as `@handle`, `/c/`, `/user/`, and channel tabs other than videos (`/shorts`, `/streams`, `/playlists`, ...): slice `paste-channel-forms`. Rejected here.
- Mixes (`list=RD...`) and `music.youtube.com`: slice `paste-mix-music`. Rejected here.
- A pasted search link whose `sp=` asks YouTube for playlists or channels: rejected as "not supported yet" (see Notes).
- Private lists (`list=WL`, `list=LL`): they pass the id check and end as a `failed` search, as any playlist YouTube refuses.
- Local filters, source filter fields, sort by anything else than the video list already offers; history of pasted links.

## Domain

- New word **Pasted link**: a YouTube address the user pastes on the Paste URL page; the backend takes it apart into a search phrase (plus YouTube's `sp=` filters), a playlist id, or a channel id (plus a channel search phrase), and lists the videos it points to.
- New rule **R19**: a pasted link reaches `yt-dlp` only as a URL rebuilt from its checked parts (phrase, `sp`, playlist id, channel id); its host must be `youtube.com`, `www.youtube.com` or `m.youtube.com` (no user info, no port, scheme `https`, `http` or none); anything else, or a form not supported yet, is rejected before `yt-dlp` runs. Builds on R4 (quoted), R15 (playlist id) and R17 (channel id): the raw link itself never reaches the shell.
- An `sp` value is accepted only as base64 characters after removing YouTube's double URL encoding, at most 100 characters; it is URL-encoded again when the results URL is rebuilt.
- R7 (each video once) and R12 (a search that did not end normally ends with a search failure) hold as on the other pages; R14 (leaving the page keeps the search session) too.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | `https://www.youtube.com/results?search_query=lofi+girl` | parse, build | search with phrase `lofi girl`, no `sp`; the same `ytsearch` command as a video search | `PastedUrlTests.Search_link_gives_its_phrase` | [x] |
| 2 | search link with `sp=EgIIAw%253D%253D` (as YouTube's address bar has it) | parse, build | results URL with `search_query=lofi%20girl&sp=EgIIAw%3D%3D`, shell-quoted, no `--playlist-end` (stopped once `count` videos are listed) | `PastedUrlTests.Search_link_keeps_its_filters`, `SearchCommandTests.Pasted_filters_go_to_the_results_page` | [x] |
| 3 | search link with blank `search_query`, or `sp` with other characters (`x';rm -rf`) or longer than 100 | parse | rejected | `PastedUrlTests.Bad_search_link_is_rejected`, `Too_long_sp_is_rejected` | [x] |
| 4 | `youtube.com/playlist?list=PLOzDu-MXXLlgKMA3S2FXY_XVyDrukc0si&si=abc` (no scheme, extra parameter) | parse, build | playlist id; the same command as the playlist panel | `PastedUrlTests.Playlist_link_gives_its_id` | [x] |
| 5 | `https://m.youtube.com/channel/UCSJ4gkVC6NrvII8umztf0Ow`, also with `/`, `/videos`, `/featured`; and `.../channel/UC.../search?query=christmas` | parse, build | channel id; videos tab, or channel search with phrase `christmas` (R18) | `PastedUrlTests.Channel_link_gives_its_id`, `Channel_search_link_gives_its_id_and_phrase` | [x] |
| 6 | `watch?v=...`, `watch?v=...&list=PL...`, `youtu.be/...`, `/shorts/...`, `/live/...`, `/@lofigirl`, `/c/x`, `/user/x`, `/channel/UC.../shorts`, `playlist?list=RD...`, `music.youtube.com/...` | parse | rejected with a message that this kind of link is not supported yet | `PastedUrlTests.Later_forms_are_rejected_as_not_yet` | [x] |
| 7 | `https://evil.net/results?search_query=x`, `https://youtube.com.evil.net/...`, `https://youtube.com@evil.net/...`, `https://youtube.com:8080/...`, `ftp://youtube.com/...`, `not a url`, empty | parse | rejected as not a YouTube link (R19); `yt-dlp` never runs | `PastedUrlTests.Foreign_links_are_rejected` | [x] |
| 8 | the backend runs | `GET Search/url/stream?url=<bad>`; then a good playlist link | a `failed` event of kind `rejected`; for the good one, a `link` event (`kind`, phrase or id), result lines, `done` | by hand | [x] |
| 9 | Paste URL page | paste a link and press Load | old stream stops; stream URL carries `url` (encoded) and `count`; list cleared; status names what the link is ("Playlist PL...: received N") | `paste-url.component.spec.ts` "loads the pasted link and says what it is", "shows why a link was rejected" | [x] |
| 10 | search running on the Paste URL page | leave the page and come back | link, list and status kept (R14) | `paste-url.component.spec.ts` "keeps the link and its results ..." | [x] |

## Approach

1. `UtubeRest/Service/PastedUrl.cs` (new): `Parse(string?)` returns kind (`search`, `playlist`, `channel`) with phrase / `sp` / id; throws `ArgumentException` for everything else (R19). Uses `PlaylistCommand.CheckId`, `ChannelCommand.CheckId`.
2. `UtubeRest/Service/SearchCommand.cs`: `BuildPasted(query, sp, commonArgs)`: results page without `--playlist-end`; without `sp` the usual `Build`.
3. `UtubeRest/Service/YtService.cs`: `PastedUrlStreamAsync` dispatches to the search, playlist or channel listing; the search with `sp` stops once full, like `ChannelVideosStreamAsync`.
4. `UtubeRest/Controllers/SearchController.cs`: `GET url/stream?url=&count=`, `link` event first, then as the other streams.
5. `UtubeRest.Tests/PastedUrlTests.cs` (new), `SearchCommandTests.cs`.
6. `UtubeFront/src/app/service/utube.service.ts`: `getPastedUrlStreamUrl(url, count)`; `search-stream.ts`: optional `link` handler.
7. `UtubeFront/src/app/paste-url/` (new): `paste-url-session.ts` (root service), `paste-url.component.html/.ts/.css/.spec.ts`; reuses `<app-video-list>`, `SearchStream`, bottom bar.
8. `app-routing.module.ts` (`/paste-url`), `app.module.ts`, `app.component.html` (menu "Paste URL"), `home/home.component.html` (card).
9. `CLAUDE.md` endpoint and screen text, `domain.md` (done while shaping: word and R19).

## Manual check

- [x] Restart the backend; `/swagger` shows `Search/url/stream`.
- [x] Paste a YouTube search link copied from the browser with a filter set (e.g. "This week"): videos arrive, status "Search lofi: received N", recent dates.
- [x] Paste a playlist link copied from YouTube's share button (`&si=...`): the playlist's videos, done shows the count.
- [x] Paste `https://www.youtube.com/channel/UCSJ4gkVC6NrvII8umztf0Ow`: the channel's videos tab.
- [x] Paste a `watch?v=` link and an `@handle` link: "not supported yet", no request reaches `yt-dlp` (container log quiet).
- [x] Paste `https://example.com/results?search_query=x`: "not a YouTube link".
- [x] Start a long search, go to Downloaded files and back: still running, list kept.

## Notes

- Decisions (2026-12-08, with the user): the link is parsed on the server (one checked place, needed by the later paste slices anyway); a search link keeps its `sp=` filters; watch links with `&list=` wait for `paste-video`.
- Checked in the container (2026-12-08, `utuberest:dev`, without cookies): `results?search_query=lofi&sp=EgIIAw%253D%253D` (double-encoded, as YouTube's address bar has it) and `sp=EgIIAw%3D%3D` give the same flat video lines (this week). `sp=EgIQAw%253D%253D` (type playlist) gives only `YoutubeTab` playlist lines, which the video parser drops.
- A pasted `sp` is not checked to ask for videos only (R9 is for our own filters): YouTube may mix in playlists, channels or shelves, which `--playlist-end` would count. So the pasted search runs without `--playlist-end` and stops once `count` videos are listed (`SearchResults(limit:)`), as the channel search does.
- Playlist and channel links reuse `PlaylistCommand.Build` and `ChannelCommand.Build`: no new `yt-dlp` behaviour there.
- Load stays enabled while a link loads (as the panels' Load): pasting another link stops the old one (example 9). The spec found it disabled at first.
- The `link` event is sent before any result, so the bottom bar names what the link is while videos arrive; `SearchStream.start` takes named events (`onEvent`) for it.
- Review fixes: the type and length filters are read from `sp` (protobuf field 2, subfields 2 and 3). Playlist and channel searches are rejected: without `--playlist-end` they would page on with nothing to list (the check above used `--playlist-end 3`, so it did not show this). A length filter drops videos without a duration (R10).
- Every pasted link runs `PastedUrl.Build` and `PastedUrl.Results`; there is no second switch in `YtService`.
- `ChannelVideosStreamAsync` and the pasted link share `YtService.StreamVideosUntilFullAsync` (stop at count as a normal end).
- `FileQualityPickerComponent should create` still fails on master (no `HttpClient` provider in the scaffold spec), not this slice.
- Closed 2026-12-08: the user ran the manual checks and all passed. Code review (xhigh) found 8 things, all fixed in `c447b88`. 226 backend tests pass; 65 of 66 frontend specs (the known `FileQualityPickerComponent` scaffold spec).
