# Ideas and known gaps

What is missing today and what could come next. Move an item out of this file once it's done.

## Known gaps

- **Download job status**: `POST /api/StreamStorage/Import` only queues a job and returns `202` with a `jobId`. There's no endpoint or UI for queued / running / done / failed; failures show up only in the container logs.
- **Frontend deployment**: the frontend isn't containerized, and the API address is hardcoded (`https://localhost:7101/api` in `UtubeFront/src/app/service/utube.service.ts`), so the browser has to run on the Docker host.
- **Development mode only**: the backend runs as `Development` with the Visual Studio dev HTTPS certificate.
- **No authentication**: anyone on the network can search, download and play. Keep it on the LAN / VPN.
- **Unused storage setup**: `TableStorage` (Azurite, `UseDevelopmentStorage=true`) is configured in Development but not used by the product flow; the Azure Functions projects are leftovers of an earlier queue-based design.
- **Search results dropped silently**: `SearchResultParser` returns nothing for a line it can't read and nothing is logged.
- **Search errors look like "no results"**: when `yt-dlp` fails (expired cookies, old version) the search endpoints return an empty list, and yt-dlp's stderr isn't logged. Log stderr and report the error to the UI.
- **Timeout looks like success**: `OsService.RunUnixCommandStreamingAsync` kills `yt-dlp` after 10 minutes and swallows the exception, so `Search/stream` still sends `event: done` and the UI shows "Done" for a cut-off search. Report the timeout instead.
- **Rejected search filter is not explained**: a bad title regex or number gives 400, but `/video-search` only shows "Search stream failed." A fractional "Min views" is rejected too; round it before sending. A result count outside 1-10000 is sent as typed (only an empty one becomes 20); clamp it first.
- **One scaffold spec fails** (`FileQualityPickerComponent` without `HttpClient`), so `npm test` is never green.
- **Manifest request isn't cancelled**: `GET /api/Search/fetchmanifest/{id}` (and the plain `GET /api/Search`) don't pass the request's cancellation token, so leaving `/manifest/...` while it loads leaves `yt-dlp` running until it ends or hits 10 minutes. The streaming search does cancel: checked 2026-12-07, the process is killed within seconds of the client disconnecting.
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
