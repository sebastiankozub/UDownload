# D2: config-folder

Status: done
Roadmap: D2   MVP refs: D2

## Goal

The user can set everything that differs between installs (ports, host folders for downloads, cookies, config and data, the folder owner, `yt-dlp` options) in one `.env` file next to `docker-compose.yml`, and on first start the missing folders and a default config file are created, writable by the API.

## Out of scope

- One origin behind a reverse proxy, HTTPS for a homelab, `docker compose up -d` without the Visual Studio override (D3). The API stays on 7101/5101 with the dev certificate, the front calls it cross-origin, so CORS stays.
- Explaining every setting, cookies placement, updating `yt-dlp` (D4). D2 ships `.env.example` with the names and one-line comments only.
- Auth mode settings (M3); anything stored in the data folder (it is created and mounted, the API only puts the `yt-dlp` cache there).
- The `Container (Dockerfile)` launch profile of `UtubeRest` (its own `dockerRunArgs` mounts, no `.env`): keeps working with today's defaults, not driven by `.env`.
- Reloading settings while the API runs: a change needs a container restart.

## Domain

New words (add to `domain.md`):

- **Settings file**: `.env` next to `docker-compose.yml`, git-ignored, copied from `.env.example`; every value has a default, so the app also starts without it.
- **Host folder**: a folder on the Docker host mounted into a container at a fixed container path: downloads (`/home/app/downloads`), cookies (`/home/app/cookies`), config (`/home/app/config`), data (`/home/app/data`). `.env` chooses the host side only.
- **Config folder**: host folder with `appsettings.json` for API settings that have no `.env` line (CORS list, timeouts, ...).
- **Folder owner**: user and group (`PUID`, `PGID`) that owns the host folders and runs the API.

New rules:

- **R23** A default config file is written only when it is missing; an existing one is never changed.
- **R24** A setting is taken from, in this order: environment (`.env`), the config folder's `appsettings.json`, the shipped `appsettings.json`.
- **R25** The API reads downloads only under the configured downloads folder, which comes from one setting (`Storage:DownloadsPath`), not from literals.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | empty config folder | the API starts | `appsettings.json` is written there listing the settings (`YtDlp`, `Cors`, `Storage`) with their defaults, all commented out, so the shipped values still apply | `ConfigFolderTests`: "writes the default file when missing" | [x] |
| 2 | config folder already has an edited `appsettings.json` | the API starts | the file is byte-for-byte unchanged (R23) | `ConfigFolderTests`: "never overwrites an existing file" | [x] |
| 3 | shipped `RateLimit` 2M, config folder file `1M`, environment `YtDlp__RateLimit=5M` | settings are read | `RateLimit` is `5M`; without the environment value `1M`; without both `2M` (R24) | `AppSettingsTests`: "environment beats config folder beats shipped" | [x] |
| 4 | config folder `appsettings.json` is not valid JSON | the API starts | it stops with an error naming `/home/app/config/appsettings.json`, no silent fallback | `AppSettingsTests`: "rejects a broken config file by name" | [x] |
| 5 | `Cors:AllowedOrigins` as shipped, `Cors:FrontOrigin` = `http://nas:64300/` | the CORS policy is built | allowed: the shipped list plus `http://nas:64300` (trailing `/` dropped, no duplicate when it is already listed) | `CorsOriginsTests`: "adds the front origin from settings" | [x] |
| 6 | `Storage:DownloadsPath` = `/data/dl` | a download's output template is built | it starts with `/data/dl/`; with the setting unset or blank it is `/home/app/downloads/` (R25) | `StorageOptionsTests` + `YtService` output template test | [x] |
| 7 | no `.env` | `docker compose up --build` | works as today: API 7101/5101, front 64200, `./download`, `./cookies`; new `./config` (with default `appsettings.json`) and `./data` appear, git-ignored | by hand | [x] |
| 8 | `.env` with `API_HTTPS_PORT=7201`, `FRONT_PORT=64300` | `docker compose up --build`, open `http://localhost:64300` | swagger on 7201; the front's `config.json` says `https://localhost:7201/api`; a search works (CORS allows the new origin) | by hand | [x] |
| 9 | Linux host path (Docker VM `/tmp/...`) for all four folders, none existing, `PUID=1000` | `docker compose up` | the init service creates them owned by 1000:1000, the API runs as 1000, writes the default config, a download lands there owned by 1000 | by hand | [x] |
| 10 | `.env` `YtDlp__RateLimit=500K` | download a format | the command in the API log has `--rate-limit 500K` | by hand | [x] |

## Approach

1. `UtubeRest/Service/ConfigFolder.cs` (new): `EnsureDefaults(folder)` writes the commented-out template (a resource in `UtubeRest`) when the file is missing (R23). Tests in `UtubeRest.Tests/ConfigFolderTests.cs` against a temp folder.
2. `UtubeRest/AppSettings.cs` (new): adds the config folder file (optional, after the shipped files) and the environment last (R24); `Program.cs` calls `ConfigFolder.EnsureDefaults` then this before `Build()`. `AppSettingsTests`.
3. `UtubeRest/Service/CorsOrigins.cs` (new): `From(IConfiguration)` = `Cors:AllowedOrigins` + `Cors:FrontOrigin`; `Program.cs` uses it. `CorsOriginsTests`.
4. `UtubeRest/Options/StorageOptions.cs` (new, `Storage:DownloadsPath`, default `/home/app/downloads`): used by `YtService.BuildOutputTemplate`, `StreamStorageController.MediaRoot`, `ValuesController` (the literals go). `appsettings.json` gets the `Storage` section; `YtDlp:CookiesFilePath` stays `/home/app/cookies/youtube.txt`.
5. `docker-compose.yml`: every value as `${NAME:-default}` (ports, the four host folders, `PUID`/`PGID` default 1654, `API_URL` default from the HTTPS port, `Cors__FrontOrigin` from `FRONT_PORT`, `YtDlp__*` options); service `init` (alpine, one-shot: `mkdir -p` + `chown PUID:PGID` on the four mounts); `utuberest` gets `user: ${PUID}:${PGID}`, `HOME=/home/app`, `XDG_CACHE_HOME=/home/app/data/cache`, `depends_on: init (service_completed_successfully)`. Ports and folder mounts move out of `docker-compose.override.yml`; it keeps only the Visual Studio bits (Development, user secrets, dev cert).
6. `.env.example` (new, every name with a one-line comment and its default), `.gitignore` (`.env`, `config/*`, `data/*` with `.gitkeep`), `config/.gitkeep`, `data/.gitkeep`.
7. Docs: `docs/reference.md` (settings, host folders, init service, R24), `README.md` run section (`.env` optional), `docs/IDEAS.md` "Hardcoded container paths" gap removed; `domain.md` words and R23-R25.

## Manual check

- [x] `docker compose -f docker-compose.yml build` (lesson: VS Docker mode never runs the Dockerfile).
- [x] Without `.env`: `docker compose up --build`, one search, one download, it shows under downloads and plays (example 7); `config/appsettings.json` appeared.
- [x] Edit `config/appsettings.json` (e.g. `SearchTimeoutSeconds`), restart the API: the file is kept and the value used (examples 2, 3 end to end).
- [x] `.env` with other ports (example 8), then delete `.env`.
- [x] Linux path check (example 9): `docker run --rm -v /tmp:/h alpine ls -ln /h/...` shows owner 1000.
- [x] Rate limit from `.env` in the log (example 10).
- [x] Visual Studio `Docker Compose` profile still starts and debugs the API.
- [x] `npm start` on 64100 still works against 7101.

## Notes

- Verified 2026-12-08 with `utuberest:latest` on Docker Desktop (Windows): a missing **Windows** host folder is created by Docker and writable (`drwxrwxrwx`) by the `app` user (1654). A missing **Linux** host path (inside the Docker VM) is created `root:root 755` and `app` gets "Permission denied": hence the init service and `PUID`/`PGID`.
- Verified: the image runs as an arbitrary uid (1000): `yt-dlp` and `node` work, but `HOME` becomes `/` and `~/.cache` is not writable. So compose sets `HOME=/home/app` (the dev certificate and user secrets are looked up under it, read-only is enough) and `XDG_CACHE_HOME` in the data folder for the `yt-dlp` cache. ASP.NET data protection keys then stay in memory (warning only; nothing uses them yet).
- `setpriv` exists in the image (Debian 12), not needed with the init service; kept as a fallback if VS refuses `user:`.
- The default config file is a template with every line commented out (the .NET JSON provider accepts `//` comments), not a copy of the shipped values: a copy would win over the shipped file (R24) and freeze today's defaults in every install.
- Defaults `PUID`/`PGID` 1654 keep today's behaviour on Windows.
- `yt-dlp` options are written in `.env` under the API's own names (`YtDlp__RateLimit`, not `YTDLP_RATE_LIMIT`) and reach the API through `env_file` (`required: false`) only when set. A compose line with a default (`YtDlp__RateLimit=${YTDLP_RATE_LIMIT:-2M}`) would always be set and always beat the config folder file, breaking R24. Verified with compose v5.7: a missing optional `.env` is skipped, nested defaults (`${API_URL:-https://localhost:${API_HTTPS_PORT:-7101}/api}`) resolve; `chown` in the init service works on Windows and Linux host paths.
- Closed 2026-12-08: all examples and manual checks confirmed by the user. Example 10 cannot be read from the log as written (the API logs no `yt-dlp` command; `OsService` prints only "Launch command"). Review: two minor bugs, `docs/BUGS.md` #7 (shorter `AllowedOrigins` list in the config file merges by index) and #8 (`DownloadsPath` `/`).
- Arrays in environment variables (`Cors__AllowedOrigins__<n>`) replace by index, which makes adding the front origin from `.env` fragile; hence the single `Cors:FrontOrigin`.
