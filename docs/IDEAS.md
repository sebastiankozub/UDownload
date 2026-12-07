# Ideas and known gaps

What is missing today and what could come next. Move an item out of this file once it's done.

## Known gaps

- **Download job status**: `POST /api/StreamStorage/Import` only queues a job and returns `202` with a `jobId`. There's no endpoint or UI for queued / running / done / failed; failures show up only in the container logs.
- **Frontend deployment**: the frontend isn't containerized, and the API address is hardcoded (`https://localhost:7101/api` in `UtubeFront/src/app/service/utube.service.ts`), so the browser has to run on the Docker host.
- **Development mode only**: the backend runs as `Development` with the Visual Studio dev HTTPS certificate.
- **No authentication**: anyone on the network can search, download and play. Keep it on the LAN / VPN.
- **Unused storage setup**: `TableStorage` (Azurite, `UseDevelopmentStorage=true`) is configured in Development but not used by the product flow; the Azure Functions projects are leftovers of an earlier queue-based design.
- **Search results dropped silently**: `SearchResultParser` returns nothing for a line it can't read and nothing is logged.
- **One scaffold spec fails** (`FileQualityPickerComponent` without `HttpClient`), so `npm test` is never green.
- **yt-dlp left running after a write error**: `OsService.RunUnixCommandStreamingAsync` kills the command only on a cancel. If the output callback throws anything else (e.g. an `IOException` writing to a client that went away), `yt-dlp` runs on until it ends or hits the time limit. Kill it in a `finally` when it hasn't exited.
- **Manifest request isn't cancelled**: `GET /api/Search/fetchmanifest/{id}` (and the plain `GET /api/Search`) don't pass the request's cancellation token, so leaving `/manifest/...` while it loads leaves `yt-dlp` running until it ends or hits 10 minutes. The streaming search does cancel: checked 2026-12-07, the process is killed within seconds of the client disconnecting.
- **Player guesses audio from the file extension**: only `.mp3`, `.wav` and `.m4a` count as audio, so an audio-only `.webm` (opus) opens in a video element. `StreamStorage/files` already returns a content type the player could use.
- **"Formats" menu entry not marked active on `/manifest/<id>`**: it links to `/file-quality-picker`, the same page under another route.
- **Hardcoded container paths**: `/home/app/downloads` is repeated in `YtService`, `StreamStorageController` and `ValuesController` instead of coming from configuration.

## Ideas

### Advanced search

Current priority, planned in [.dev-flow/mvp/mvp.md](../.dev-flow/mvp/mvp.md).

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
