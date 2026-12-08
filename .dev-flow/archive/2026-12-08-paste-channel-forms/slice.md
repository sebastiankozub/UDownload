# paste-channel-forms: paste any form of channel link

Status: done
Roadmap: M1 #8b   MVP refs: S10

## Goal

The user can paste a channel link as `@handle`, `/c/`, `/user/` or `/channel/UC...`, on its videos, Shorts, live or search tab, on the Paste URL page and see those videos.

## Out of scope

- Tabs that list playlists, not videos (`/playlists`, `/releases`, `/podcasts`), and `/community`, `/posts`, `/store`, `/about`, `/courses`: rejected as "not supported yet".
- The old vanity form without a prefix (`youtube.com/lofigirl`).
- Mixes and `music.youtube.com` (slice `paste-mix-music`).
- Opening the channel on the channel search page; `Search/channel/stream` still takes only a channel id (R17).
- Showing the `UC...` id of a handle: the bottom bar names the link as pasted (`Channel @lofigirl`).

## Domain

- New word **Channel tab**: the part of a channel a link points at. `videos`, `shorts`, `streams` and `search` list videos; a bare channel link and `featured` mean `videos`.
- **Pasted link** now also takes apart into a channel handle, `/c/` name or `/user/` name, with a channel tab.
- R19 grows: a handle or name is letters (any script), marks, digits, `_`, `-`, `.`, `·`, at least one letter or digit, at most 100 characters; it is URL-encoded when the channel URL is rebuilt.
- R17 holds unchanged: it is about `Search/channel/stream`.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | `youtube.com/@lofigirl`, also with `/`, `/videos`, `/featured`, `?si=abc` | parse, build | channel `@lofigirl`; videos tab URL rebuilt, `--playlist-end` | `PastedUrlTests.Handle_link_lists_the_videos_tab` | [x] |
| 2 | `/c/LofiGirl`, `/user/GoogleDevelopers/videos` | parse, build | channel `c/LofiGirl`, `user/GoogleDevelopers`; their videos tab | `PastedUrlTests.Custom_and_user_links_list_the_videos_tab` | [x] |
| 3 | `/@ハイサイ`, typed or percent-encoded | parse, build | same handle; URL percent-encoded once | `PastedUrlTests.Handle_in_any_script_is_encoded` | [x] |
| 4 | `/@lofigirl/shorts`, `/channel/UC.../streams` | parse, build | that tab's URL | `PastedUrlTests.Shorts_and_live_tabs_are_listed` | [x] |
| 5 | `/@lofigirl/search?query=christmas`; blank `query` | parse, build | channel search with the phrase, no `--playlist-end`; blank lists the videos tab (R18) | `PastedUrlTests.Handle_search_link_gives_its_phrase` | [x] |
| 6 | `/@`, `/@...`, `/@x%2Fy`, `/@x%27%3Brm`, `/c`, `/user/`, 101 characters | parse | rejected, `yt-dlp` never runs (R19) | `PastedUrlTests.Bad_channel_name_is_rejected` | [x] |
| 7 | `/@lofigirl/playlists`, `/releases`, `/community`, `/channel/UC.../playlists`, `youtube.com/lofigirl` | parse | "not supported yet" | `PastedUrlTests.Later_forms_are_rejected_as_not_yet` | [x] |
| 8 | a `link` event for a channel with tab `shorts` | page shows it | bottom bar says `Channel @lofigirl, Shorts` | `paste-url.component.spec.ts` | [x] |
| 9 | running backend | paste a handle that does not exist, or a tab the channel lacks | a `failed` event, not an empty "Done" (R12) | by hand | [x] |

## Approach

1. `UtubeRest.Tests/PastedUrlTests.cs`: the examples; drop the now supported rows from the "not yet" test.
2. `UtubeRest/Service/PastedUrl.cs`: channel segments (`@handle`, `c/x`, `user/x`, `channel/UC...`) plus tab; add `Tab`; new "not yet" message.
3. `UtubeRest/Service/ChannelCommand.cs`: build from a checked channel path and tab; the id overload stays for `channel/stream`.
4. `UtubeFront`: `service/utube.service.ts` (`PastedLink.tab`), `paste-url/paste-url-session.ts` (`describeLink`), the page hint, spec.
5. `CLAUDE.md` (endpoint text), `domain.md` R19 "Enforced in" / "Tested".

## Manual check

- [x] Restart the backend.
- [x] Paste `youtube.com/@lofigirl`: videos arrive, status "Channel @lofigirl: received N".
- [x] Paste its `/shorts`, `/streams` and `/search?query=christmas` links: the matching videos.
- [x] Paste a `/c/` and a `/user/` link.
- [x] Paste `@zzqx-no-such-handle-81723`: a failure message.
- [x] Paste `/@lofigirl/playlists`: "not supported yet", container log quiet.

## Notes

- Checked in the container (2026-12-08, `utuberest:dev`, yt-dlp 2026.12.06, no cookies, the flags of `SearchCommand.Flat`):
  - `@lofigirl/videos`, `c/LofiGirl/videos`, `user/GoogleDevelopers/videos` list videos directly; every entry carries `playlist_channel_id` (the `UC...` id).
  - A percent-encoded Japanese handle works.
  - `/shorts` entries have no duration or date; `/streams` entries may be live without duration. Both parse as videos.
  - `/playlists` and `/releases` give only `YoutubeTab` lines, which the video parser drops.
  - Bare `@lofigirl` mixes tabs and `/featured` gives shelves without ids, so both are rebuilt as `/videos`.
  - `@lofigirl/search?query=christmas` works, with playlist hits mixed in, as the `UC...` search does.
  - A handle that does not exist: HTTP 404 after retries, exit code 1.
- No separate step resolves a handle to a channel id (the roadmap says "resolved safely"): the URL rebuilt from the checked handle lists the videos by itself, so a second `yt-dlp` run would add time and nothing else.
- Example 7 passed without new code: unknown tabs already fell through to "not supported yet".
- Examples 3 and 4 went green in one step.
- Checked at the API on 2026-12-08 (built image on port 5199, no cookies): handle, Shorts, live, handle search, `/c/`, `/user/` and a Japanese handle list videos; an unknown handle (404) and a missing tab ("does not have a streams tab") end as `failed`; `/playlists` is rejected. The page itself is still to be checked by hand.
- Review (2026-12-08, max): fixed here, though older than this slice: listings that end by themselves are no longer stopped at the count (it could damage the cookie file), a stop interrupts `yt-dlp` before killing it, and Shorts-filtered search links are rejected. The other findings are in `docs/BUGS.md`.
- Closed 2026-12-08: the user ran the five page checks and all passed. 300 backend tests and 70 frontend specs pass.
