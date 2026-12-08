# search-in-channel: search inside the opened channel

Status: in progress
Roadmap: M1 #7   MVP refs: S8

## Goal

On the channel search page, the user can type a phrase in the channel panel and list only that channel's videos matching it; an empty phrase lists the videos tab as today.

## Out of scope

- Source or local filters (duration, views, upload date) inside a channel search.
- Searching a channel from the video or playlist search pages, or by pasted URL / `@handle` (that is `paste-and-bookmark`).
- Searching several channels at once; keeping a history of in-channel phrases.

## Domain

- New word **Channel search phrase**: the phrase typed in the channel panel; YouTube's own channel search (`/channel/<id>/search?query=`) answers it. Empty means the videos tab.
- R4 (quoted user text) and R17 (only a channel id) stay; the phrase is URL-encoded and then shell-quoted, like the results page.
- New rule R18: a channel search phrase is sent only together with a valid channel id; a blank phrase means the videos tab, never an empty search.
- Unlike the videos tab, YouTube's channel search may also list live streams and Shorts (not filtered out, see Notes).

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | channel id, no phrase | build the command | videos tab URL, as today | `ChannelCommandTests.No_phrase_lists_videos_tab` | [x] |
| 2 | channel id, blank phrase `"  "` | build | videos tab URL | `ChannelCommandTests.Blank_phrase_lists_videos_tab` | [x] |
| 3 | channel id, phrase `lofi live` | build | `.../channel/<id>/search?query=lofi%20live`, no `--playlist-end` (see Notes) | `ChannelCommandTests.Phrase_searches_the_channel` | [x] |
| 4 | phrase `it's "x" & $(rm)` | build | URL-encoded and shell-quoted: no raw `'`, `"`, `&`, `$` reaches the shell (R4) | `ChannelCommandTests.Phrase_is_encoded_and_quoted` | [x] |
| 5 | bad id with a phrase | build / call `channel/stream?id=x&q=lofi` | rejected before `yt-dlp` runs (R17, R18) | `ChannelCommandTests.Bad_id_with_phrase_is_rejected` | [x] |
| 6 | channel search line from `yt-dlp` | parse | same video result as a videos-tab line; a playlist entry in the results is dropped (fixture `channel-search-videos.jsonl`) | `SearchResultParserTests.Channel_search_lines_parse_as_videos_and_drop_playlists` | [x] |
| 7 | channel open in the panel | type `live` in Search in channel and press Load | old stream stops; stream URL carries `id`, `count` and `q=live`; list cleared | `channel-search.component.spec.ts` "searches inside the opened channel with the panel phrase" | [x] |
| 8 | channel search running | clear the phrase and search again, or open another channel | the old stream stops; the other channel opens with an empty phrase (videos tab) | `channel-search.component.spec.ts` "a blank phrase lists the videos tab again; ..." | [x] |
| 9a | channel search with count 2 and a playlist among the hits | accept lines | two videos listed, the playlist not counted; the list says it is full so `yt-dlp` is stopped | `SearchResultsTests.Limit_counts_listed_videos_only_and_says_when_full` | [x] |
| 9 | phrase with no hits | search | ends "Done. Received 0" (yt-dlp exits 0 with no lines), not a failure | by hand | [ ] |
| 10 | leave page during a channel search and come back | — | phrase, list and status kept (R14) | `channel-search.component.spec.ts` "keeps the panel phrase and its results ..." | [x] |

## Approach

1. `UtubeRest/Service/ChannelCommand.cs`: `Build(channelId, count, commonArgs, phrase = null)`.
2. `UtubeRest/Service/YtService.cs`: `ChannelVideosStreamAsync` takes the phrase.
3. `UtubeRest/Controllers/SearchController.cs`: `channel/stream` takes optional `q`.
4. `UtubeRest.Tests/ChannelCommandTests.cs`, `SearchResultParserTests.cs`, new fixture `Fixtures/channel-search-videos.jsonl` (saved from the container).
5. `UtubeFront/src/app/service/utube.service.ts`: `getChannelVideosStreamUrl(id, count, phrase?)`.
6. `UtubeFront/src/app/channel-search/channel-search-session.ts`: `panelPhrase`, cleared by `open`, used by `reload`.
7. `channel-search.component.html/.ts/.spec.ts`: phrase field beside the panel count.
8. `CLAUDE.md` endpoint and screen text, `domain.md`.

## Manual check

- [ ] Restart the backend; `/swagger` shows `q` on `channel/stream`.
- [ ] Search channels "lofi girl", open Lofi Girl, type `christmas` in Search in channel, press Load: only matching videos, status "Done. Received N".
- [ ] Clear the phrase, search: the full videos tab again.
- [ ] Nonsense phrase: "Done. Received 0", no error.
- [ ] Open another channel: phrase field empty, videos tab listed.
- [ ] Channel search with Videos=20 on a phrase that also hits playlists (e.g. Lofi Girl, `christmas`): "Done. Received 20" when the channel has that many; the container log shows the search stopped, not failed.

## Notes

- Checked in the container (2026-12-08, Lofi Girl `UCSJ4gkVC6NrvII8umztf0Ow`): `yt-dlp --flat-playlist ... 'https://www.youtube.com/channel/<id>/search?query=live'` returns the usual flat video lines (`_type: url`, `channel_id`, `duration: null` for live streams). A nonsense phrase prints nothing and exits 0. A `@handle/search` URL was not needed.
- Live streams appear in channel search results; we keep them (live badge shows).
- The panel keeps one Load button: it loads the videos tab, or the channel search when the phrase is not blank.
- A channel search also returns playlist entries (`PL...`); the parser drops them as for any non-video line.
- `FileQualityPickerComponent should create` already fails on master (no `HttpClient` provider in the scaffold spec), not this slice.
- Review finding (ultrareview): `--playlist-end` counted the dropped playlist hits, so a channel search listed fewer videos than asked. A channel search now runs without `--playlist-end`; `SearchResults(limit:)` counts listed videos and `YtService.ChannelVideosStreamAsync` stops `yt-dlp` once it is full, as a normal end. The videos tab keeps `--playlist-end` (it has no playlists).
