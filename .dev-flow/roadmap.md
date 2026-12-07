# Roadmap

Milestone M1: advanced search (see `mvp/mvp.md`, section 3). One slice at a time, top to bottom.

| # | Slice id | The user can ... | MVP | Status |
|---|---|---|---|---|
| 0 | test-harness | (foundation) run `dotnet test` with a first test on saved `yt-dlp` JSON | - | done |
| 1 | flat-search | get results in seconds, up to 600 appearing as they arrive, with date, live badge and description | S1, S2, S6, S12 | done |
| 2 | local-filters | filter by duration, views, title and sort the results | S3, S4 | done |
| 2a | fix-manifest-formats | (bug) pick and download formats again: the manifest page lists no audio or video streams | F2, F3 | in progress |
| 3 | source-filters | filter by upload period, length, features; order by views | S3, S9 | todo |
| 4 | load-more | page through results | S5 | todo |
| 5 | types-and-channels | search playlists and channels, search in a channel, paste a URL | S7, S8, S10, S11 | todo |

Parked ideas: `../IDEAS.md`.
