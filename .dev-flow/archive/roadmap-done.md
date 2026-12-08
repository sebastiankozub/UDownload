# Roadmap: done

Moved out of `../roadmap.md` on 2026-12-08. Details of each slice are in the folders beside this file; they use the ids in the "Was" column.

## M1: MVP (advanced search, one-command deployment)

See `mvp.md`, sections 3 and 3a.

| Id | Was | Slice id | The user can ... | MVP | Status |
|---|---|---|---|---|---|
| SEARCH-1 | 0 | test-harness | (foundation) run `dotnet test` with a first test on saved `yt-dlp` JSON | - | done |
| SEARCH-2 | 1 | flat-search | get results in seconds, up to 600 appearing as they arrive, with date, live badge and description | S1, S2, S6, S12 | done |
| SEARCH-3 | 2 | local-filters | filter by duration, views, title and sort the results | S3, S4 | done |
| SEARCH-4 | 2a | fix-manifest-formats | (bug) pick and download formats again: the manifest page lists no audio or video streams | F2, F3 | done |
| SEARCH-5 | 3 | source-filters | filter by upload period, length, features; order by views | S3, S9 | done |
| SEARCH-6 | 4 | video-search-page | use today's search as the "Video search" page (see `../decisions/001-search-pages.md`) | - | done |
| SEARCH-7 | 4a | search-errors | see when a search failed, timed out or was rejected, instead of an empty or "Done" list (gaps in `../../docs/IDEAS.md`) | - | done |
| SEARCH-8 | 4b | keep-results | switch pages or open a video and come back without losing results; moves the video list into a plain class the playlist and channel panels reuse | - | done |
| SEARCH-9 | 5 | playlist-search | search playlists and see a playlist's videos beside the results | S7 | done |
| SEARCH-10 | 6 | channel-search | search channels and see a channel's videos beside the results | S7 | done |
| SEARCH-11 | 7 | search-in-channel | search inside the opened channel | S8 | done |
| SEARCH-12 | 8 | paste-url | on a page of its own ("Paste URL"), paste a YouTube search, playlist or `/channel/UC...` link and list its videos | S10 | done |
| SEARCH-13 | 8a | paste-video | paste a video, Short, live or `youtu.be` link and open that video (details, formats) | S10 | done |
| SEARCH-14 | 8b | paste-channel-forms | paste a channel as `@handle`, `/c/` or `/user/` (resolved safely to a channel id, R17), or any channel tab | S10 | done |
| DEPLOY-1 | D1 | front-container | open the frontend from its own container (nginx serving the Angular build), with the API address taken from configuration instead of hardcoded | D1 | done |
| DEPLOY-2 | D2 | config-folder | keep every setting in a `.env` file (ports, host folders for downloads, cookies, config and data, `yt-dlp` options); missing folders and default config files are created on first start | D2 | done |
| DEPLOY-3 | D3 | one-command-deploy | start the whole app on a homelab server or a local machine with one `docker compose up -d`, frontend and API under one origin behind a small reverse proxy, HTTP or HTTPS | D3 | done |
| DEPLOY-4 | D4 | deploy-docs | follow step-by-step instructions: change `.env`, what each setting does, where to put cookies, how to update `yt-dlp` | D4 | done |

## M2: better look (finished slices; the rest is in the roadmap)

| Id | Was | Slice id | The user can ... | Status |
|---|---|---|---|---|
| UI-1 | U1 | ui-foundation | use the app with a top bar (menu, dark/light switch), a bottom bar and a right side box, in Material style | done |
| UI-2 | U2 | ui-video-search | read video search easily: tidy filters, nicer results | done |
| UI-3 | U3 | ui-other-pages | get the same look on format picker, downloads, player, and the playlist and channel pages where needed | done |
