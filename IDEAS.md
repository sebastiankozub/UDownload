# Ideas and known gaps

What is missing today and what could come next. Move an item out of this file once it's done.

## Known gaps

- **Download job status**: `POST /api/StreamStorage/Import` only queues a job and returns `202` with a `jobId`. There's no endpoint or UI for queued / running / done / failed; failures show up only in the container logs.
- **Frontend deployment**: the frontend isn't containerized, and the API address is hardcoded (`https://localhost:7101/api` in `UtubeFront/src/app/service/utube.service.ts`), so the browser has to run on the Docker host.
- **Development mode only**: the backend runs as `Development` with the Visual Studio dev HTTPS certificate.
- **No authentication**: anyone on the network can search, download and play. Keep it on the LAN / VPN.
- **Unused storage setup**: `TableStorage` (Azurite, `UseDevelopmentStorage=true`) is configured in Development but not used by the product flow; the Azure Functions projects are leftovers of an earlier queue-based design.
- **Hardcoded container paths**: `/home/app/downloads` is repeated in `YtService`, `StreamStorageController` and `ValuesController` instead of coming from configuration.

## Ideas

### Advanced search

Based on [yt-dlp-commands.md](yt-dlp-commands.md):

1. Keep `--dump-json` for search and metadata.
2. Optional "newest first" mode (`ytsearchdateN:`) and "oldest first" (`--playlist-reverse`).
3. Expose filters: date range (`--dateafter` / `--datebefore`), minimum duration, minimum views, title regex (`--match-filters`).
4. Accept a pasted YouTube search URL, to reuse YouTube's own sort/filter state (`sp=`).
5. Sort by rating or size in the app after collecting results (yt-dlp can't sort search results).

### Library management

- Delete and rename downloaded files from the UI.
- Group files by video (the `<title> [<videoId>]/merge|video|audio/<quality>/` folders already allow it).
- Suggest merging an audio and a video file of the same video that were downloaded separately.

### Listening

- Audio-first view: a music-player-style list of audio-only downloads with continuous playback.

### Homelab deployment

- Frontend in its own container (nginx serving the Angular build).
- Reverse proxy (nginx / Caddy / Traefik) under one hostname, so frontend and API share an origin.
- API URL and download path from configuration / environment variables.
- Production mode with a real (or LAN CA) certificate, or plain HTTP behind the proxy.
- Optional simple authentication.
