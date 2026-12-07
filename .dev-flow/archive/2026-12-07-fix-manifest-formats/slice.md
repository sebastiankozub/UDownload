# fix-manifest-formats: list audio and video streams again

Status: done
Roadmap: 2a   MVP refs: F2, F3

## Goal

The user can open a video, see its audio and video streams and queue a download.

## Out of scope

- Offering muxed formats such as `18` (audio and video in one stream), as before.
- A shared command builder for search and download.
- Download job status: a failed download still shows only in the log.
- Fixing the scaffold specs.

## Domain

- **Manifest**, **Format**, **Selection**.
- R3: only formats that can really be downloaded are offered.
- R4: the URL reaches the shell only quoted.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | a video URL | the manifest command is built | it has `--js-runtime node`, `--no-playlist`, `--dump-json` and the quoted URL | `ManifestCommandTests.Manifest_command_solves_the_js_challenge` | [x] |
| 2 | a saved manifest with audio-only, video-only, muxed `18` and storyboard `sb0` | mapped | audio-only under audio, video-only under video, `18` and `sb0` in neither | `ManifestMapperTests.Streams_are_split_into_audio_and_video` | [x] |
| 3 | the same manifest with audio format `140-drc` | mapped | it is listed next to `140` | `ManifestMapperTests.Format_id_with_a_suffix_is_listed` | [x] |
| 4 | an audio format without a URL | mapped | it is not offered (R3) | `ManifestMapperTests.Format_without_url_is_not_offered` | [x] |
| 5 | a manifest with only storyboards | the page shows it | "No downloadable formats." instead of two empty headings | by hand (temporary stub) or review | [x] |
| 6 | the running app | open a video, pick one audio and one video stream, queue | streams are listed, the merged file appears in `/downloads` and plays | by hand | [x] |

## Approach

1. `UtubeRest/Service/ManifestCommand.cs` (new, plain, like `SearchCommand`): builds the command; the JS runtime is part of it.
2. `UtubeRest/Service/ManifestMapper.cs` (new, plain): `MapManifest` and its helpers, moved out of `YtService` unchanged.
3. `UtubeRest/Service/YtService.cs`: use both; delete the `-F` call (`BuildListFormatsCommand`, `GetAvailableFormatIdsAsync`, `ParseFormatIdFromListLine`) and the filtering by it.
4. `UtubeRest.Tests/Fixtures/`: a trimmed saved manifest, stream URLs replaced by placeholders, no cookies or personal data.
5. `file-quality-picker.component.html`: the "No downloadable formats." message.
6. Docs: `domain.md` (R3), `copilot-instructions.md` if the manifest text changes.

## Manual check

- [x] `dotnet test UtubeRest.Tests` green, `npx ng build --configuration development` clean.
- [x] Example 6, after restarting the backend. Also an audio-only download. (Confirmed by the user.)

## Notes

Checked 2026-12-07 in the running container, `yt-dlp 2026.12.06`, with a temporary copy of the cookies, videos `C4c3akN2ZdE` and `ATbZrD-OhUM`:

- The bug: the second call (`-F`) lacks `--js-runtime node`, lists only storyboards, and `FetchManifestAsync` drops every format not in that list.
- With the runtime, `--dump-json` and `-F` list exactly the same format ids, and every format has a URL. The second call adds nothing.
- Without the runtime, `--dump-json` fails ("Requested format is not available").
- The `-F` parser only accepts letters and digits, so it also dropped `-drc` formats.
- Implemented. Examples 3 and 4 describe behaviour the mapper already had once the `-F` filter was gone; they have no red step of their own.
- Found by the new tests: `ParseUploadDate` threw on a host outside UTC (the container runs in UTC). Fixed with `AdjustToUniversal`.
- Fixture: trimmed from real output of `ATbZrD-OhUM`; the video-only `136` entry was added by hand.
