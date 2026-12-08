# paste-video: open the video of a pasted link

Status: done
Roadmap: M1 #8a   MVP refs: S10

## Goal

The user can paste a video, Short, live or `youtu.be` link on the Paste URL page and get that video's details and formats.

## Out of scope

- Channel forms (`@handle`, `/c/`, `/user/`, other tabs): `paste-channel-forms`. Mixes and YouTube Music (also `music.youtube.com/watch`): `paste-mix-music`.
- A start time (`t=`) and other extra parameters: ignored.
- Listing the playlist of a `watch?v=...&list=...` link (proposed: the video wins).
- Special handling of upcoming or running live videos: the format page shows what it shows today.
- The "Video id or URL" field of the format page: not part of this slice (see Notes).

## Domain

- **Pasted link** gains a fourth part: a video id (11 characters: letters, digits, `-`, `_`). A video link opens the video, it lists nothing.
- R19 holds: only the checked video id leaves the parser; the link itself never reaches `yt-dlp`.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | `https://www.youtube.com/watch?v=dQw4w9WgXcQ`, also `m.youtube.com`, no scheme, `&t=42s` | parse | kind `video`, id `dQw4w9WgXcQ` | `PastedUrlTests.Watch_link_gives_its_video_id` | [x] |
| 2 | `youtu.be/dQw4w9WgXcQ?si=abc`, `/shorts/<id>`, `/live/<id>` | parse | kind `video`, that id | `PastedUrlTests.Short_forms_give_the_video_id` | [x] |
| 3 | `watch?v=<id>&list=PL...`, also `&list=RD...` | parse | kind `video`; the list is ignored | `PastedUrlTests.Watch_link_with_a_list_opens_the_video` | [x] |
| 4 | `watch` without `v`, `youtu.be/` alone, id too short, too long or `x';rm -rf` | parse | rejected: a video link needs a video id | `PastedUrlTests.Bad_video_link_is_rejected` | [x] |
| 5 | `youtu.be.evil.net/<id>`, `youtu.be@evil.net/<id>`, `youtu.be:8080/<id>` | parse | rejected as not a YouTube link | `PastedUrlTests.Foreign_links_are_rejected` | [x] |
| 6 | a video link | `GET Search/url/stream` | a `link` event (`kind`, `id`), then `done`; `yt-dlp` does not run | by hand | [x] |
| 7 | Paste URL page | Load a video link | the app goes to `/manifest/<id>`; the stream is closed | `paste-url.component.spec.ts` "opens the video of a video link" | [x] |
| 8 | a listing is on the page | load a video link, then go back | the link field keeps the video link; the old list is cleared; status says "Opened video <id>."; coming back does not open the video again | `paste-url.component.spec.ts` "does not reopen the video on return" | [x] |
| 9 | a video link is loading | leave the page before the answer | no jump to the video; status says it was not opened | `paste-url.component.spec.ts` "does not jump to the video when the page was left before the answer" | [x] |

## Approach

1. `UtubeRest.Tests/PastedUrlTests.cs`: move the video forms out of `Later_forms_are_rejected_as_not_yet`, add examples 1-5.
2. `UtubeRest/Service/PastedUrl.cs`: kind `video`; `youtu.be` leaves `LaterHosts`; messages name video links.
3. `UtubeRest/Controllers/SearchController.cs`: after the `link` event of a video, send `done` and stop.
4. `UtubeFront/src/app/service/utube.service.ts` (`PastedLink.kind`), `paste-url/paste-url-session.ts` (navigate with `Router`), `.spec.ts`, `.html` (hint).
5. `CLAUDE.md` endpoint and screen text, `domain.md`.

## Manual check

- [x] Restart the backend.
- [x] Paste a share-button link (`youtu.be/...?si=`): the format page with title and formats.
- [x] Paste a Short and a `watch?v=...&list=...` link: that video opens.
- [x] Browser back: Paste URL page, no jump to the video again.
- [x] Paste an `@handle` link: still "not supported yet".

## Notes

- No new `yt-dlp` behaviour: the format page reads the video by id as it does from search results. Checked 2026-12-08 in `utuberest:dev` (`yt-dlp 2026.12.06`): a full extraction without cookies is refused ("Sign in to confirm you're not a bot"), so the manual check needs fresh cookies.
- Seen while shaping: any text containing `youtube.com` or `youtu.be` reached `yt-dlp`. Fixed apart from this slice (`VideoLink`, R20), so the format page field now takes only a video id or video link.
- Review (code-review, max): 10 findings. Fixed here: no jump to the video after leaving the page (example 9), stale docs. The embed link gap and the old format picker spec were fixed on `docs/claude-instructions`. The rest are in `docs/IDEAS.md`.
- Closed 2026-12-08: the user confirmed the manual checks passed. Example 6 was seen on a temporary local backend. 265 backend tests pass; 68 of 69 frontend specs. Left open on purpose (the user chose not to merge first): this branch lacks the embed link fix and the spec fix of `docs/claude-instructions`.
