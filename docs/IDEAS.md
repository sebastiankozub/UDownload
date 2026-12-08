# Ideas and known gaps

What is missing today and what could come next. Move an item out of this file once it's done. Defects found in code are in [BUGS.md](BUGS.md).

## Known gaps

- **Download job status**: `POST /api/StreamStorage/Import` only queues a job and returns `202` with a `jobId`. There's no endpoint or UI for queued / running / done / failed; failures show up only in the container logs.
- **No authentication**: anyone on the network can search, download and play. Keep it on the LAN / VPN.
- **Leftover projects**: the Azure Functions projects are leftovers of an earlier queue-based design.
- **Search results dropped silently**: `SearchResultParser` returns nothing for a line it can't read and nothing is logged.
- **A short search doesn't say why**: asking for 2000 or more lists about 400-500 and ends as "Done". YouTube stops paging one search at about 500-600 entries (`ytsearch1000:lofi hip hop` ended at 586 rows, slice `flat-search`), and `SearchResults.Accept` then drops non-videos, duplicates and filtered results without counting them. Idea: count every `yt-dlp` line and each reason for dropping one, send the counts with `done`, and show e.g. "Done: 482 of 2000. YouTube had no more after 586 (95 duplicates, 9 not videos)". Testable on saved output like `SearchResultParserTests`.
- **yt-dlp left running after a write error**: `OsService.RunUnixCommandStreamingAsync` kills the command only on a cancel. If the output callback throws anything else (e.g. an `IOException` writing to a client that went away), `yt-dlp` runs on until it ends or hits the time limit. Kill it in a `finally` when it hasn't exited.
- **Manifest request isn't cancelled**: `GET /api/Search/fetchmanifest/{id}` (and the plain `GET /api/Search`) don't pass the request's cancellation token, so leaving `/manifest/...` while it loads leaves `yt-dlp` running until it ends or hits 10 minutes. The streaming search does cancel: checked 2026-12-07, the process is killed within seconds of the client disconnecting.
- **Player guesses audio from the file extension**: only `.mp3`, `.wav` and `.m4a` count as audio, so an audio-only `.webm` (opus) opens in a video element. `StreamStorage/files` already returns a content type the player could use.
- **"Formats" menu entry not marked active on `/manifest/<id>`**: it links to `/file-quality-picker`, the same page under another route.
- **Pasted Live + length search link**: our own filters refuse the pair, a pasted `sp` keeps it and may page until the time limit listing nothing. Check in the container.
- **Old `Values` downloads report success on failure**: no `--js-runtime node`, exit code ignored. Fix or remove them.

## Ideas

### Advanced search

Current priority, planned in [.dev-flow/mvp/mvp.md](../.dev-flow/mvp/mvp.md).

- Playlist details: flat playlist search gives no video count, description or update date. Show them only if a cheap way turns up (full extraction per playlist is slow).
- Radio mixes (`RD<videoId>`) and channels in a playlist search are dropped (`PlaylistResultParser`), since `/playlist?list=` cannot open them. Check in the container whether a mix can be listed through `watch?v=<id>&list=<mixId>` before showing them.
- Channel panel: Shorts, live streams and playlists of a channel (other tabs than Videos), and the channel's total video count, which the Videos tab does not give. "- Topic" channels often have no Videos tab at all.
- More than ~600 results for one phrase: run several YouTube searches split by source filter (upload period, length) and merge them without duplicates. Try in the container first how many distinct videos the splits really add.
- Pasted channel playlist tabs (`/playlists`, `/releases`, `/podcasts`) are rejected; they could list playlists, as the playlist search page does. Old vanity links without a prefix (`youtube.com/name`) are rejected too.
- Pasted search links filtered to playlists or channels are rejected (`PastedUrl`); they could list those, as the playlist and channel search pages do.
- **Bookmarkable searches** (was MVP S11, moved out 2026-12-08): keep a search page's phrase, filters and count in the page URL, so a search can be bookmarked, shared or reopened after a reload.

### Library management

- Delete downloaded files from the UI: planned as admin-only (roadmap M4, `delete-files`). Renaming is per user in the media library (M6, `sort-files`).
- Group files by video (the `<title> [<videoId>]/merge|video|audio/<quality>/` folders already allow it).
- Suggest merging an audio and a video file of the same video that were downloaded separately.

### Listening

- Audio-first view: a music-player-style list of audio-only downloads with continuous playback.

### Homelab deployment

Moved into the MVP on 2026-12-08 (roadmap M1, slices D1-D4; auth modes in M3). Kept here as background.

Left out of D4 (deploy-docs):

- Prebuilt images in a registry, so an install needs no build.
- Updating `yt-dlp` without rebuilding the image, or on a schedule.
- A test that `.env` and `.env.example` list the same settings.

Left out of D3 (one-command-deploy):

- A certificate the household devices trust without a warning (own certificate authority, or Let's Encrypt with a public name).
- Redirecting HTTP to HTTPS, wanted once there is sign-in (M3).

Left out of D2 (config-folder):

- The `Container (Dockerfile)` launch profile of `UtubeRest` has its own mounts and ignores `.env` (no config or data folder, runs as `app`).
- ASP.NET data protection keys stay in memory (warning at start); persist them in the data folder once something uses them (auth, M3).
- The API does not log the `yt-dlp` command it runs, so a setting such as `YtDlp__RateLimit` can only be checked by its effect.

- Frontend in its own container (nginx serving the Angular build).
- Reverse proxy (nginx / Caddy / Traefik) under one hostname, so frontend and API share an origin.
- API URL and download path from configuration / environment variables.
- Production mode with a real (or LAN CA) certificate, or plain HTTP behind the proxy.
- Optional simple authentication.
