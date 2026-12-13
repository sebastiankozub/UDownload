# What yt-dlp search can really do

Verified on 2026-12-07 in the backend image, `yt-dlp 2026.12.06`, without cookies.
YouTube changes often: re-check when something stops working.

## Works

| Capability | How | Notes |
|---|---|---|
| Fast result list | `--flat-playlist` | about 1.5 s for 5-20 results; no cookies needed in the test (full extraction was refused without them) |
| Results as they arrive | `--flat-playlist --lazy-playlist` | 200 results: first after 1.4 s, all after 7.4 s, in batches of 20-40 (one YouTube page each). Without `--lazy-playlist` all 200 came at once after 6.2 s. Measured 2026-12-07. |
| Fields in flat mode | `--dump-json` | id, title, duration, view_count, channel, channel_url, channel_is_verified, description, live_status, thumbnails |
| Approximate upload date | `--extractor-args youtubetab:approximate_date` | rounded ("2 years ago"); missing for some entries |
| Filter by duration, views, title | `--match-filters` | regex with `~=` |
| Paging / slicing | `ytsearch{N}:` with `-I from:to` | |
| Uploaded this week / this year | search URL with `sp=` | YouTube-side filter |
| Duration under 4 min / over 20 min | `sp=` | |
| Live now, 4K | `sp=` | live entries have no duration or views |
| Result type: channel, playlist | `sp=` | entries have `ie_key=YoutubeTab` |
| Sort by view count | `sp=CAM%3D` | roughly sorted, not strict |
| Sort and filter combined | `sp=CAMSAggF` (views + this year) | |
| Search inside a channel | `https://www.youtube.com/@name/search?query=...` | may include playlists |
| YouTube Music search | `https://music.youtube.com/search?q=...` | mixed videos, artists, playlists; the latter two came back without titles |

## Does not work

| Capability | Result of the test | Consequence |
|---|---|---|
| `ytsearchdate:` | `Unsupported url scheme` | do not use |
| `--dateafter`, `--datebefore`, `--match-filters upload_date` in flat mode | old videos still pass | filter dates in our backend, or use the `sp=` upload filter |
| Sort by upload date (`sp=CAI%3D`) | results not in date order | sort in our app on the approximate date |
| Sort by rating (`sp=CAE%3D`) | no visible rating order, no rating field in flat mode | drop |

## Not verified yet

`sp=` value of the movie type; `like_count` filters (needs full extraction); search with cookies in flat mode.

## Rules our search follows

- Main search runs with `--flat-playlist --lazy-playlist`, so lines reach the stream as YouTube pages arrive.
- `count` is capped at 10000 (`SearchCommand.MaxCount`).
- Filter parameters accept only known values; any other user text is quoted with `YtService.ShellQuote`.
