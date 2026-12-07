# Roadmap

Milestone M1: advanced search (see `mvp/mvp.md`, section 3). One slice at a time, top to bottom.

| # | Slice id | The user can ... | MVP | Status |
|---|---|---|---|---|
| 0 | test-harness | (foundation) run `dotnet test` with a first test on saved `yt-dlp` JSON | - | done |
| 1 | flat-search | get results in seconds, up to 600 appearing as they arrive, with date, live badge and description | S1, S2, S6, S12 | done |
| 2 | local-filters | filter by duration, views, title and sort the results | S3, S4 | done |
| 2a | fix-manifest-formats | (bug) pick and download formats again: the manifest page lists no audio or video streams | F2, F3 | done |
| 3 | source-filters | filter by upload period, length, features; order by views | S3, S9 | done |
| 4 | video-search-page | use today's search as the "Video search" page (see `decisions/001-search-pages.md`) | - | next |
| 5 | playlist-search | search playlists and see a playlist's videos beside the results | S7 | todo |
| 6 | channel-search | search channels and see a channel's videos beside the results | S7 | todo |
| 7 | search-in-channel | search inside the opened channel | S8 | todo |
| 8 | keep-results | switch pages or open a video and come back without losing results | - | todo |
| 9 | paste-and-bookmark | paste a YouTube URL; bookmark a search | S10, S11 | todo |

Parked ideas: `../IDEAS.md`.
