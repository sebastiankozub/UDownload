# USER-6: profile-defaults

Status: done
Roadmap: USER-6 `profile-defaults` (split on 2026-12-14: the search pages' defaults went to USER-10 `search-defaults`)

## Goal

The user can set on `/profiles` the download kind, maximum height and container a profile prefers, and the format picker then opens with a video and/or an audio format already selected from them, still changeable.

## Out of scope

- What the search pages start with (order, source filters, list sort): USER-10 `search-defaults`.
- Downloading straight from a search result with the defaults (no format picker): not planned; see `docs/dev/ideas.md` if wanted.
- Codec, frame rate, HDR or audio language as defaults; the audio language follows YouTube's default track.
- Free `yt-dlp` arguments (R4) and the install-wide `yt-dlp` settings (cookies, rate limit, sleeps, retries, user agent, extractor args, timeouts), which stay in `.env`.
- Changing the selection of a picker already open when the profile or its defaults change: the defaults apply when formats are loaded.

## Domain

- **Profile defaults** (narrowed here to the download part): download kind, maximum height, container; each may be unset.
- **Download kind** (new): `audio` (one audio format), `video` (one video format, no audio), `merge` (one of each, merged by `yt-dlp`); the words of the folder kind (R37). Unset: nothing is preselected (as before USER-6).
- **Maximum height** (new): one of 144, 240, 360, 480, 720, 1080, 1440, 2160 pixels, or unset (no limit).
- **Preferred container** (new): `mp4` or `webm`, matched on a format's `ext` (`yt-dlp`'s `container` says `mp4_dash`); an `mp4` video goes with an `m4a` audio. Unset: any.
- **Preselection** (new): the formats the picker selects on opening, from the current profile's defaults.
- New rules: R83 (what may be stored), R84 (how the preselection picks).

## Examples = tests

Formats in examples 6-9 are those of the saved `download/ZKhfKFcL7tg/manifest.json` (stream URLs removed), saved as fixture `manifest-formats-full.json`: video 144-1080p in `mp4` (avc1 and av01) and `webm` (vp9), audio 249/250/251 `webm`, 140 `m4a`, each also as a `-drc` copy.

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | a profile that never set defaults | `GET /api/Profiles` | its `defaults` has kind, maximum height and container all null | `ProfileDefaultsTests.ANewProfile_HasNoDefaults` | [x] |
| 2 | one of the user's profiles | `PUT /api/Profiles/{id}/defaults` with `merge`, 720, `mp4` | 200 with them; a later `GET` shows them; all null clears them again | `ProfileDefaultsTests.Defaults_AreStoredAndCleared` | [x] |
| 3 | one of the user's profiles with defaults | a `PUT` with kind `both`, height 700 or container `avi` | 400 naming the field; the stored defaults are unchanged (R83) | `ProfileDefaultsTests.UnknownValues_AreRefused` (+ `ProfileDefaultsParseTests`) | [x] |
| 4 | a profile of another user, or no such id | `PUT .../defaults` | 404, nothing changes (R46) | `ProfileDefaultsTests.AnotherUsersProfile_IsNotFound` | [x] |
| 5 | the manifest fixture | `fetchmanifest` maps it | each video stream carries its `height`, each stream its `ext` and its bitrate as a number (kbit/s) | `ManifestMapperTests.Streams_carry_height_ext_and_bitrate` | [x] |
| 6 | defaults unset (no kind) | the picker loads formats | nothing is selected, as today | `format-defaults.spec.ts: selects nothing without a download kind` | [x] |
| 7 | `merge`, 720, `mp4` | preselect | video 136 (the highest `mp4` up to 720, highest bitrate: avc1 before av01) and audio 140 (`m4a`, not the `-drc` copy) | `format-defaults.spec.ts: merge picks the best mp4 video up to the height and an m4a audio, not a -drc copy` | [x] |
| 8 | `audio`, `webm`; then `video`, no height, no container | preselect | audio 251 only (highest `webm` bitrate, not `-drc`), no video; then video 137 (1080p, highest bitrate in any container), no audio | `format-defaults.spec.ts: audio picks only an audio, video only a video` | [x] |
| 9 | `merge`, 480, `webm`, on formats that have no `webm` video; and `video`, 144, on formats whose lowest video is 240p | preselect | the best video up to 480 in another container, and an audio that goes with it (`m4a` for `mp4`); the 240p video, the smallest above the limit (R84) | `format-defaults.spec.ts: falls back to another container, then to the smallest height above the maximum` (+ `-drc` only when nothing else is left; default language track) | [x] |
| 10 | the picker opened with a preselection | the user clicks the preselected video row, then another audio row | the video is cleared, the other audio replaces the preselected one; Queue sends what is selected | `file-quality-picker.component.spec.ts: starts with the preselection of the current profile, which stays changeable` | [x] |
| 11 | `/profiles` | the user picks kind, maximum height and container for a profile | they are saved through `PUT .../defaults` and shown again after a reload; a refusal puts the old values back and says why | `profiles.component.spec.ts: the download defaults of each profile (USER-6)`; by hand (manual check) | [x] |

## Approach

1. `Modules/Profiles/ProfileDefaults.cs` (new): the three named fields, `Parse` refusing unknown values (R83). `Profile.cs`: `DownloadKind`, `MaxHeight`, `Container` (nullable). `UserProfiles.SetDefaults`. `ProfileStore.SetDefaultsAsync` in the one-transaction `WriteAsync`. Migration `ProfileDefaults` on `profiles_profile`.
2. `ProfilesController.cs`: `PUT {id}/defaults`, `ProfileView` gains `Defaults`. Tests in `UtubeRest.Tests/Profiles/ProfileDefaultsTests.cs` (+ parse tests).
3. `Modules/Discovery/AvManifest.cs`, `ManifestMapper.cs`: `Height`, `Ext`, numeric `BitrateKbps` on streams; fixture `UtubeRest.Tests/Fixtures/manifest-formats-full.json` (from the saved manifest, URLs replaced).
4. `UtubeFront/src/app/file-quality-picker/format-defaults.ts` (new, pure): `preselect(streams, defaults)` (R84); `format-selection.ts` gets a way to start with a selection; `file-quality-picker.component.ts` reads `ProfileList.current` when formats arrive.
5. `service/utube.service.ts` (`Profile.defaults`, `setProfileDefaults`), `profiles/profile-list.ts` (`setDefaults`, like `setTheme`), `profiles/profiles.component.*`: three selects per profile.
6. Docs: `docs/dev/reference.md` (route, `/profiles`, picker), `docs/user/using.md`, `domain.md` R83/R84 status.

## Manual check

- [x] On `/profiles`, set `merge`, 720p, `mp4` on the current profile; reload: the values stay.
- [x] Open Formats for a video: a 720p `mp4` video and an `m4a` audio are selected and named in the bottom bar; Queue downloads them into `download\<id>\merge\...`.
- [x] Click the selected video row: it clears; click another: it is selected.
- [x] Switch to a profile without defaults, open Formats again: nothing is selected.
- [x] Set `audio`, `webm`: only an opus audio is selected.

## Notes

- 2026-12-14: examples 1-11 approved by the user.
- 2026-12-14, split: search-page defaults (video search order and source filters, video list sort; the playlist and channel pages have no source filters, R16) moved to USER-10 `search-defaults`.
- 2026-12-14, decided with the user: no video up to the maximum height → the smallest height above it (not nothing); maximum height from a fixed list.
- Checked on real `yt-dlp` output (the saved `download/ZKhfKFcL7tg/manifest.json`, no new call to YouTube): `container` is `mp4_dash` / `webm_dash` / `m4a_dash`, `ext` is `mp4` / `webm` / `m4a`; each height has avc1 and av01 in `mp4` and vp9 in `webm`; each audio has a `-drc` copy. The existing fixture `manifest-formats.json` has no `container` field and only one video-only format, so a fuller fixture is needed. The frontend streams have bitrate only as text and no height, hence step 3.
- Muxed formats (e.g. 18) are not on the picker today (`ManifestMapper` keeps audio-only and video-only), so `video` means video without audio.
- Implementation (2026-12-14): examples 4 and 6 passed when first written (R46's "no such profile" and today's empty selection already did it); the default-language preference in R84 got its own spec, which passed first time because the green step for example 9 already included it. The format picker applies the preselection with `FormatSelection.pick`, so `format-selection.ts` needed no change. The API snapshots (`openapi.json`, `routes.txt`) gained the route and the new fields, with no removals. The frontend's stream fixture `testing/saved-formats.ts` is generated from `manifest-formats-full.json`.
- The production build's initial bundle is now 19.47 kB over the 1 MB warning budget (8.35 kB after UI-5); updated in `known-gaps-and-bugs.md`, left as is.
- Close (2026-12-14): the five manual checks passed (run by the user). Review (`/code-review` medium, `master...feat/profile-defaults`) found three nits, left as they are: the picker preselects nothing when the profile list has not been read yet when the formats arrive (moved to `known-gaps-and-bugs.md`); `FormatBitrate` now rounds the float through a double, which in rare halfway cases might change the audio quality label in a folder name by 0.1; `ProfileDefaults.None` is unused.
