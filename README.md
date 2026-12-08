# udownload

A self-hosted YouTube helper for a **homelab**: search YouTube, pick the audio/video formats you want, download them with [`yt-dlp`](https://github.com/yt-dlp/yt-dlp) onto a local disk, then browse and play them from your own server in the browser.

> **Experimental and educational use only.** Respect YouTube's terms and copyright.
> Delete files from Azurite storage and the mounted volumes after experiments.

## Homelab idea

One Docker host on your local network (a mini PC, NAS or home server) runs the backend container. The container already includes `yt-dlp`, `ffmpeg` and Node.js (needed by `yt-dlp` for YouTube's JS challenge). Two folders on the host are mounted into it:

```
host                         container
./download   ── rw ──►  /home/app/downloads     downloaded media library
./cookies    ── rw ──►  /home/app/cookies       youtube.txt (your browser cookies; yt-dlp writes refreshed cookies back)
```

The Angular frontend talks to the backend API, and every device in the house uses it through a browser. Media is streamed from the backend with HTTP range requests, so you can seek in long videos without downloading them again.

The app has **no authentication** and uses your personal YouTube cookies. Keep it on the LAN or behind a VPN (WireGuard, Tailscale). Don't expose it to the internet.

## Components

| Folder | What | Status |
|---|---|---|
| `UtubeRest` | ASP.NET Core 8 API, wraps `yt-dlp` / `ffmpeg`, runs in a Linux container | main backend |
| `UtubeFront` | Angular 19 web UI (Angular Material, dark and light theme) | main frontend |
| `UtubeFunctionApp`, `NewFunctionAppCsproj` | Azure Functions (queue-triggered download experiments with Azurite) | legacy, not used |

## What works today

- **Video search** (`/video-search`, old `/search` links redirect there): fast (flat) YouTube search through `yt-dlp`, up to 10000 videos streamed live to the page (Server-Sent Events), with thumbnail, channel, duration, views, approximate upload date, live badge and short description. Let YouTube filter by upload period, length and features or order by views, filter the results by duration, views and title (text or `/regex/`), and sort by clicking column headers. Filters sit in a folded panel that sums up what is set; only the visible result rows are drawn, so thousands of results stay smooth.
- **Playlist search** (`/playlist-search`): search YouTube playlists by phrase, count and title (text or `/regex/`); click a playlist to stream its videos into a panel on the right, sortable like the video search, with its own count and Stop. Results and the open playlist stay when you switch pages.
- **Channel search** (`/channel-search`): search YouTube channels by phrase, count and name (text or `/regex/`), with avatar, handle, subscribers and verified mark; click a channel to stream its Videos tab into a panel on the right, as on the playlist page; the panel's "Search in channel" field searches inside that channel.
- **Paste URL** (`/paste-url`): paste a YouTube search (with its filters), playlist or channel link (`/channel/`, `@handle`, `/c/`, `/user/`; also its Shorts, Live and search tabs) and list its videos, or a video, Short, live or `youtu.be` link to open that video's formats. Playlist tabs of a channel, searches filtered to Shorts, playlists or channels, mixes and YouTube Music are not supported yet.
- **Formats** (`/manifest/:videoId`, or the menu entry with an id field): lists only the downloadable audio and video streams of a video with their quality, codec and size; click a row to pick it, click again to clear it.
- **Download**: pick one video stream, one audio stream, or both (merged with `ffmpeg`). The request is queued and downloaded in the background.
- **Downloaded files** (`/downloads`): lists every file in the download folder, newest first, with a Play button.
- **Player** (`/video-display`, opened from Downloaded files): plays video or audio from the server in the browser, with seeking.
- **Look**: Angular Material with a dark and a light theme (switch in the top bar); each page keeps its status and buttons in the bottom bar.
- **Cookies**: if `cookies/youtube.txt` exists, `yt-dlp` uses it (restricted / rate-limited content).
- **Diagnostics**: `GET /api/Values` checks that `ffmpeg` and `yt-dlp` work in the container. Swagger UI is at `/swagger`.

Downloads from the format picker are organised as:

```
download/<title> [<videoId>]/<merge|video|audio>/<quality>/<title>.[<videoId>].<ext>
```

## Not there yet

No download progress/status, frontend and API on separate origins (no single-command deployment yet), Development mode only, no authentication. Details and plans: [docs/IDEAS.md](docs/IDEAS.md).

## Running it

Requirements: Docker, Node.js 20+ (for the frontend), and for HTTPS the ASP.NET dev certificate exported to `%APPDATA%\ASP.NET\Https\UtubeRest.pfx` (Visual Studio does this, or see [docs/reference.md](docs/reference.md#running-details)).

1. Optional: export YouTube cookies to `cookies/youtube.txt` (see [docs/COOKIES_SETUP.md](docs/COOKIES_SETUP.md)).
   Optional: copy `.env.example` to `.env` to change ports, host folders (downloads, cookies, config, data), their owner on Linux (`PUID`, `PGID`) or `yt-dlp` options. Missing folders and `config/appsettings.json` are created on first start.
2. Start the backend and the frontend container:
   ```powershell
   docker compose up --build
   ```
   API: `https://localhost:7101` (and `http://localhost:5101`). Smoke test: `https://localhost:7101/api/Values`.
   UI: `http://localhost:64200/video-search`. The API address the browser uses is `API_URL` (in `.env`; default `https://localhost:7101/api`).
3. Or, while working on the frontend, run the dev server instead:
   ```powershell
   cd UtubeFront; npm install; npm start
   ```
   UI: `http://localhost:64100/video-search` (API address in `UtubeFront/public/config.json`).
4. Downloaded files appear in `./download` on the host (or `DOWNLOADS_DIR`).

In Visual Studio, use the `Docker Compose` launch profile or the `Container (Dockerfile)` profile of `UtubeRest`. Troubleshooting volumes: [docs/TROUBLESHOOTING_VOLUME_MOUNT.md](docs/TROUBLESHOOTING_VOLUME_MOUNT.md), [docs/DOCKER_VOLUME_PATHS.md](docs/DOCKER_VOLUME_PATHS.md).

## Documentation

- [docs/IDEAS.md](docs/IDEAS.md): known gaps and ideas (advanced search, library management, audio player, homelab deployment).
- [docs/yt-dlp-commands.md](docs/yt-dlp-commands.md): tried-out `yt-dlp` commands for search, filtering, formats and downloads.
- [docs/yt-dlp-help.txt](docs/yt-dlp-help.txt), [docs/yt-dlp-README.md](docs/yt-dlp-README.md): `yt-dlp` reference.
- [docs/VISUAL_STUDIO_DOCKER_SETUP.md](docs/VISUAL_STUDIO_DOCKER_SETUP.md): running the backend from Visual Studio with cookies.

## Working with AI agents

Project context, conventions and build/run notes for Claude Code live in [CLAUDE.md](CLAUDE.md), endpoints and screens in [docs/reference.md](docs/reference.md); dev-flow skills are in `.claude/skills/`.
