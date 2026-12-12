# udownload

A self-hosted YouTube helper for a **homelab**: search YouTube, pick the audio/video formats you want, download them with [`yt-dlp`](https://github.com/yt-dlp/yt-dlp) onto a local disk, then browse and play them from your own server in the browser.

> **Experimental and educational use only.** Respect YouTube's terms and copyright.
> Delete files from Azurite storage and the mounted volumes after experiments.

## Homelab idea

One Docker host on your local network (a mini PC, NAS or home server) runs the backend and frontend containers. The backend container already includes `yt-dlp`, `ffmpeg` and Node.js (needed by `yt-dlp` for YouTube's JS challenge). Four folders on the host are mounted into it, each movable in `.env`:

```
host                         container
./download   ── rw ──►  /home/app/downloads     downloaded media library
./cookies    ── rw ──►  /home/app/cookies       youtube.txt (your browser cookies; yt-dlp writes refreshed cookies back)
./config     ── rw ──►  /home/app/config        appsettings.json for this install
./data       ── rw ──►  /home/app/data          app data (the database udownload.db, the yt-dlp cache)
```

The Angular frontend talks to the backend API, and every device in the house uses it through a browser. Media is streamed from the backend with HTTP range requests, so you can seek in long videos without downloading them again.

By default the app has **no sign-in** (`AUTH_MODE=none`: everyone who reaches it is the Owner, an admin) and uses your personal YouTube cookies. `AUTH_MODE=local` asks for an e-mail and password on a sign-in page; the owner's come from `.env` (`ADMIN_EMAIL`, `ADMIN_PASSWORD`), and Sign out is in the top bar. People can also create their own account there, as `LOCAL_SIGNUP` in `.env` says: `approval` (default: an admin enables the new account on the Users page), `open` (at once; trusted networks only) or `off`. On the **Users** page (in the menu for admins) the owner, or another admin, adds family members and admins, disables and enables them, resets their passwords and makes or unmakes admins; the owner always stays an enabled admin, and an admin cannot disable themselves or remove their own admin role there. Keep it on the LAN or behind a VPN (WireGuard, Tailscale). Don't expose it to the internet.

### What it is good for

One instance and one common storage for the household, used from several devices.

- Less effort to find a specific video or piece of music: a plain list you can sort and filter.
- No adverts, feed or recommendations on the search pages, so it is easier to stay focused.
- Easier to find valuable channels and playlists than in YouTube's own apps.

Uses at home:

- Research before watching: repair guides, recipes, courses.
- Music: find a specific version and take only the audio.
- Videos downloaded ahead for weak internet, or for the kitchen, workshop or gym.
- An adult picks and downloads for the children (the app does not restrict what they can open).
- One person collects, others play.

## Components

| Folder | What | Status |
|---|---|---|
| `UtubeRest` | ASP.NET Core 8 API, wraps `yt-dlp` / `ffmpeg`, runs in a Linux container | main backend |
| `UtubeFront` | Angular 19 web UI (Angular Material, dark and light theme) | main frontend |

## What works today

- **Video search** (`/video-search`, old `/search` links redirect there): fast (flat) YouTube search through `yt-dlp`, up to 10000 videos streamed live to the page (Server-Sent Events), with thumbnail, channel, duration, views, approximate upload date, live badge and short description. Let YouTube filter by upload period, length and features or order by views, filter the results by duration, views and title (text or `/regex/`), and sort by clicking column headers. Filters sit in a folded panel that sums up what is set; only the visible result rows are drawn, so thousands of results stay smooth.
- **Playlist search** (`/playlist-search`): search YouTube playlists by phrase, count and title (text or `/regex/`); click a playlist to stream its videos into a panel on the right, sortable like the video search, with its own count and Stop. Results and the open playlist stay when you switch pages.
- **Channel search** (`/channel-search`): search YouTube channels by phrase, count and name (text or `/regex/`), with avatar, handle, subscribers and verified mark; click a channel to stream its Videos tab into a panel on the right, as on the playlist page; the panel's "Search in channel" field searches inside that channel.
- **Paste URL** (`/paste-url`): paste a YouTube search (with its filters), playlist or channel link (`/channel/`, `@handle`, `/c/`, `/user/`; also its Shorts, Live and search tabs) and list its videos, or a video, Short, live or `youtu.be` link to open that video's formats. Playlist tabs of a channel, searches filtered to Shorts, playlists or channels, mixes and YouTube Music are not supported yet.
- **Formats** (`/manifest/:videoId`, or the menu entry with an id field): lists only the downloadable audio and video streams of a video with their quality, codec and size; click a row to pick it, click again to clear it.
- **Download**: pick one video stream, one audio stream, or both (merged with `ffmpeg`). The request is queued and downloaded in the background.
- **Downloaded files** (`/downloads`): lists every file in the download folder, newest first, sortable by name, type, size or date and filterable by type, size and a range of download dates, with a Play button and a Delete button that asks before removing the file. **Remove empty folders** in the bottom bar, after asking, removes the folders left empty by deletes; a video's folder with its `description.md` and `manifest.json` stays.
- **Player** (`/video-display`, opened from Downloaded files): plays video or audio from the server in the browser, with seeking.
- **Profiles**: the top bar shows the current profile next to your name; its menu leads to **Manage profiles** (`/profiles`), where you add, rename and delete profiles (names 1 to 40 characters, unique ignoring case; the last profile cannot be deleted, and deleting asks first). Pick another profile from the same menu: the browser remembers the choice in a cookie, so it is still current after a reload. A browser that has not picked one uses the oldest.
- **Disk space**: the top bar shows the free space on the drive holding the download folder (used space in its tooltip), in windows at least 1200 px wide.
- **Look**: Angular Material with a dark and a light theme (switch in the top bar); each page keeps its status and buttons in the bottom bar.
- **Cookies**: if `cookies/youtube.txt` exists, `yt-dlp` uses it (restricted / rate-limited content).
- **Diagnostics**: `GET /api/Values` checks that `ffmpeg` and `yt-dlp` work in the container. Swagger UI is at `/swagger`.

Downloads from the format picker are organised as:

```
download/<videoId>/<merge|video|audio>/<quality>-<formatId>/<title>.[<videoId>].<ext>
download/<videoId>/description.md
download/<videoId>/manifest.json
```

## Not there yet

No download progress/status, no sign-in by default (`AUTH_MODE=none`: anyone who reaches the address can use the app), no publicly trusted certificate. Plans: [.dev-flow/roadmap.md](.dev-flow/roadmap.md); known gaps and bugs: [docs/known gaps & bugs.md](docs/known%20gaps%20%26%20bugs.md); ideas: [docs/IDEAS.md](docs/IDEAS.md).

## Running it

Two ways: **as a user** (everything in containers, started once and left running) or **for development** (backend in a container, frontend from the Angular dev server with live reload).

**As a user** needs only Docker. **For development** also needs Node.js 20+ and the ASP.NET dev certificate exported to `%APPDATA%\ASP.NET\Https\UtubeRest.pfx` with its password in user secrets (Visual Studio does this, or see [docs/reference.md](docs/reference.md#running-details)).

### As a user

```powershell
docker compose up -d --build
```

Then open `http://<server-ip>:64200` (or `https://<server-ip>:64243`, self-signed certificate) from any device on the network.

The step-by-step guide covers settings, cookies, updating (app and `yt-dlp`), backup, troubleshooting and running without Compose: **[docs/INSTALL.md](docs/INSTALL.md)**.

### All run commands

Run them in the repository folder. Production and development use the same ports and containers, so run one at a time.

**Settings:** `.env` is in the repository, every line a commented-out production default. Change it there; don't put secrets in it if you push your copy.

#### Docker Compose

Production (`http://localhost:64200`, `https://localhost:64243`), start and stop:

```powershell
docker compose up -d --build
```

```powershell
docker compose down
```

Development (Swagger at `https://localhost:7101/swagger`, reads `.env.dev`), start and remove:

```powershell
docker compose --env-file .env.dev up --build utuberest
```

```powershell
docker compose --env-file .env.dev down
```

#### Plain docker

No single image holds the whole app: production runs two containers (API and frontend), development only the API. Ports, folders and the user are written in the commands, not read from `.env`.

Build and prepare, for both:

```powershell
docker build -t utuberest -f UtubeRest/Dockerfile .
```

```powershell
docker build -t utubefront UtubeFront
```

```powershell
docker network create udownload
```

```powershell
docker run --rm -v "${PWD}/download:/mnt/downloads" -v "${PWD}/cookies:/mnt/cookies" -v "${PWD}/config:/mnt/config" -v "${PWD}/data:/mnt/data" alpine:3 sh -c "mkdir -p /mnt/data/cache /mnt/config/tls && chown 1654:1654 /mnt/downloads /mnt/data && chown -R 1654:1654 /mnt/cookies /mnt/config /mnt/data/cache"
```

Production (needs `.env`):

```powershell
docker run -d --name utuberest --network udownload --restart unless-stopped --user 1654:1654 --env-file .env -e HOME=/home/app -e XDG_CACHE_HOME=/home/app/data/cache -v "${PWD}/download:/home/app/downloads" -v "${PWD}/cookies:/home/app/cookies" -v "${PWD}/config:/home/app/config" -v "${PWD}/data:/home/app/data" utuberest
```

```powershell
docker run -d --name utubefront --network udownload --restart unless-stopped -p 64200:80 -p 64243:443 -v "${PWD}/config/tls:/etc/udownload/tls" utubefront
```

Development (PowerShell on Windows, needs the dev certificate; remove the production containers first, Ctrl+C stops it):

```powershell
docker run --rm -it --name utuberest --network udownload --user 1654:1654 --env-file .env.dev -e HOME=/home/app -e XDG_CACHE_HOME=/home/app/data/cache -e ASPNETCORE_ENVIRONMENT=Development -e ASPNETCORE_HTTP_PORTS=8080 -e ASPNETCORE_HTTPS_PORTS=8081 -p 127.0.0.1:5101:8080 -p 127.0.0.1:7101:8081 -v "${PWD}/download:/home/app/downloads" -v "${PWD}/cookies:/home/app/cookies" -v "${PWD}/config:/home/app/config" -v "${PWD}/data:/home/app/data" -v "${env:APPDATA}/Microsoft/UserSecrets:/home/app/.microsoft/usersecrets:ro" -v "${env:APPDATA}/ASP.NET/Https:/home/app/.aspnet/https:ro" utuberest
```

Stop and remove:

```powershell
docker rm -f utubefront utuberest
```

```powershell
docker network rm udownload
```

### For development

Backend in Docker, frontend from `ng serve` (requires Node.js 20+):

1. Backend only (also runs the one-shot `init` service that prepares the folders):
   ```powershell
   docker compose --env-file .env.dev up --build utuberest
   ```
   The terminal shows the API log; Ctrl+C stops it. Swagger: `https://localhost:7101/swagger`. Use `--build` after every backend change: the container runs the built image, not your source.
2. Frontend dev server, in a second terminal:
   ```powershell
   cd UtubeFront; npm install; npm start
   ```
   UI: `http://localhost:64100/video-search`, reloads on every change. Its API address is `/api` (`UtubeFront/public/config.json`): `ng serve` forwards it to the dev backend's http port 5101 (`UtubeFront/proxy.conf.json`), so page and API share an origin and the profile cookie works in every browser, private windows included. Moved the API port in `.env.dev`? Change the target there. Restart `npm start` after adding packages or changing `angular.json`.
3. Checks:
   ```powershell
   dotnet test UtubeRest.Tests
   ```
   ```powershell
   cd UtubeFront; npm test
   ```
   ```powershell
   docker compose -f docker-compose.yml build
   ```
   The last one proves the images still build, which Visual Studio's Docker mode never does.

Never run the backend with `dotnet run`: `yt-dlp`, `ffmpeg` and Node.js live only in the container. Run one backend at a time: all of them use ports 7101/5101.

In Visual Studio, use the `Docker Compose` launch profile (same compose files; it reads `.env`, not `.env.dev`) or the `Container (Dockerfile)` profile of `UtubeRest` (its own mounts, ignores `.env`, runs in `none` auth mode). Troubleshooting volumes: [docs/TROUBLESHOOTING_VOLUME_MOUNT.md](docs/TROUBLESHOOTING_VOLUME_MOUNT.md), [docs/DOCKER_VOLUME_PATHS.md](docs/DOCKER_VOLUME_PATHS.md).

## Documentation

- [docs/INSTALL.md](docs/INSTALL.md): install, configure, update and troubleshoot.
- [docs/known gaps & bugs.md](docs/known%20gaps%20%26%20bugs.md): what is missing and known defects.
- [docs/IDEAS.md](docs/IDEAS.md): ideas (advanced search, library management, audio player, homelab deployment).
- [docs/yt-dlp-commands.md](docs/yt-dlp-commands.md): tried-out `yt-dlp` commands for search, filtering, formats and downloads.
- [docs/yt-dlp-help.txt](docs/yt-dlp-help.txt), [docs/yt-dlp-README.md](docs/yt-dlp-README.md): `yt-dlp` reference.
- [docs/VISUAL_STUDIO_DOCKER_SETUP.md](docs/VISUAL_STUDIO_DOCKER_SETUP.md): running the backend from Visual Studio with cookies.

## Working with AI agents

Project context, conventions and build/run notes for Claude Code live in [CLAUDE.md](CLAUDE.md), endpoints and screens in [docs/reference.md](docs/reference.md); dev-flow skills are in `.claude/skills/`.
