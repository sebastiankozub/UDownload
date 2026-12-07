# Roadmap

Milestone M1: advanced search (see `mvp/mvp.md`, section 3). One slice at a time, top to bottom.

| # | Slice id | The user can ... | MVP | Status |
|---|---|---|---|---|
| 0 | test-harness | (foundation) run `dotnet test` with a first test on saved `yt-dlp` JSON | - | done |
| 1 | flat-search | get results in seconds, up to 600 appearing as they arrive, with date, live badge and description | S1, S2, S6, S12 | done |
| 2 | local-filters | filter by duration, views, title and sort the results | S3, S4 | done |
| 2a | fix-manifest-formats | (bug) pick and download formats again: the manifest page lists no audio or video streams | F2, F3 | next |
| 3 | source-filters | filter by upload period, length, features; order by views | S3, S9 | todo |
| 4 | load-more | page through results | S5 | todo |
| 5 | types-and-channels | search playlists and channels, search in a channel, paste a URL | S7, S8, S10, S11 | todo |

## Notes for fix-manifest-formats

Investigated 2026-12-07 in the running container, `yt-dlp 2026.12.06`, video `C4c3akN2ZdE`.

- Symptom: `GET /api/Search/fetchmanifest/{id}` answers 200 with title and description but 0 audio and 0 video streams, so "Queue download" stays disabled.
- Cause: `YtService.BuildListFormatsCommand` (the `-F` call) lacks `--js-runtime node`. Without it the n challenge fails and only storyboards (`sb0`-`sb3`) are listed. `FetchManifestAsync` keeps only manifest formats found in that list, which removes every audio and video stream.
- With `--js-runtime node` added to the same command, audio and video formats are listed. The fix itself is not yet tried in the app.
- Also for the slice: build the command in a plain, tested class (like `SearchCommand`); consider whether the second `yt-dlp` call is needed at all (R3), and report "no downloadable formats" instead of an empty page.

Parked ideas: `../IDEAS.md`.
