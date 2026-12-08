# D4: deploy-docs

Status: done
Roadmap: D4   MVP refs: D4

## Goal

The user can install, configure and update the app on a machine with only Docker by following one step-by-step guide, and start production (`.env`) or development (`.env.dev`) with Docker Compose or plain `docker`.

## Out of scope

- Prebuilt images in a registry, install scripts: the guide builds the images from the source.
- Trusted certificates, access from the internet, authentication (M3).
- Updating `yt-dlp` without rebuilding the image, or on a schedule.
- Fixing `BUGS.md` #9 (`BASE_PATH=..`) and the `Container (Dockerfile)` launch profile.
- Development workflow beyond starting the containers (`ng serve`, tests): stays in `README.md` and `docs/reference.md`.

## Domain

Settings file, Host folder, Config folder, Proxy, base path, server certificate (`domain.md`).

New rule:

- **R29** Every setting a user can change in `.env` (compose variables and `YtDlp__*`) has an explained line in `.env.example`.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | the variables used in `docker-compose.yml` and `docker-compose.dev.yml` (not `APPDATA`, `DOCKER_REGISTRY`) | compared with `.env.example` | each has a line (R29) | `EnvExampleTests`: "lists every compose variable" | [x] |
| 2 | the properties of `YtDlpOptions` | compared with `.env.example` | each has a `YtDlp__<name>` line with an explanation; today `CookiesFilePath` and `MaxSleepIntervalSeconds` are missing (R29) | `EnvExampleTests`: "lists every yt-dlp option" | [x] |
| 3 | a Linux host (only Docker and git) and Windows with Docker Desktop, no `.env` | follow the guide from clone to first start | the app opens over HTTP and HTTPS, `/api/Values` answers; commands work as written (PowerShell on Windows) | by hand | [ ] |
| 4 | the running app, `.env` copied from `.env.example` | change `FRONT_PORT`, `DOWNLOADS_DIR` and (Linux) `PUID`/`PGID` as the guide says | new port and folder are used, files belong to the user | by hand | [ ] |
| 5 | no cookies | export them and put `youtube.txt` where the guide says | a search works, no restart needed | by hand | [ ] |
| 6 | search says "YouTube asks to sign in" or finds nothing | look it up in the guide's troubleshooting | it names the log command and the fix (re-export cookies, or rebuild) | by hand | [ ] |
| 7 | an installed app, newer `yt-dlp` released | follow "Update" | `yt-dlp --version` in the container shows the new release; `.env`, downloads, cookies and config are kept | by hand | [ ] |
| 8 | `.env` with the production defaults (committed) | `docker compose up -d --build` | production starts as without a file | by hand | [ ] |
| 9 | `.env.dev` (committed) with the development defaults, and a `.env` with other values | `docker compose --env-file .env.dev up --build utuberest` | development starts (Swagger on 7101); the API gets the settings of `.env.dev`, none from `.env` | by hand | [x] |
| 10 | Docker without Compose | run the guide's `docker` commands for production, then for development | the same two setups work, and the commands to stop and remove them are given | by hand | [x] |

## Approach

1. `UtubeRest.Tests/EnvExampleTests.cs` (new): reads the repo's compose files and `.env.example` (examples 1, 2).
2. `.env.example`: add the two missing lines (`MaxSleepIntervalSeconds` marked as not used today, see Notes).
   - `.env.dev` (new, committed, no secrets): `COMPOSE_FILE` with both compose files, `ENV_FILE=.env.dev`, development ports.
   - `.env`: created locally from `.env.example` with the production defaults.
   - `docker-compose.yml`: `env_file` path becomes `${ENV_FILE:-.env}`.
3. `docs/INSTALL.md` (new): requirements, get the code, `.env`, cookies, start (Compose, and plain `docker` for production and development), check, day to day, update, back up, troubleshooting. Settings are explained in `.env.example`; the guide does not repeat the list.
4. `docs/COOKIES_SETUP.md`: rewrite short (export steps, where the file goes); drop stale paths, broken characters and the "empty result list" advice.
5. `README.md`: "As a user" shrinks to the quick start and a link to the guide.
6. `domain.md` (R29), `docs/reference.md` only if it repeats what moved.

## Manual check

- [ ] Fresh clone in a new folder, follow `docs/INSTALL.md` on Windows (example 4), other ports if the app already runs.
- [ ] The same on the Linux server (examples 3, 5).
- [ ] Examples 6-8.

## Notes

- Verified with Compose v5.7.0: `--env-file .env.dev` honours `COMPOSE_FILE` and `COMPOSE_PATH_SEPARATOR` from that file (ports and the dev file apply), but the container still gets `YtDlp__*` from `.env`, because `env_file` names it. Hence `ENV_FILE`.
- `.env` is committed (user's decision, replaces the plan to keep it git-ignored); a `git pull` can collide with local changes, so the guide's "Update" says what to do.

- `MaxSleepIntervalSeconds` is read from settings but unused: its flag is commented out in `YtService.cs:351`.
- `README.md` today gives no `git pull` before `docker compose up -d --build`, so its update step gets a new `yt-dlp` but not a new app.
- Checked 2026-12-08: a rebuilt image had `yt-dlp` 2026.12.06, the newest on PyPI; the change from an older to a newer release was not observed (example 7).
- To verify before relying on "Update": `docker compose up -d --build` picks up a newer `yt-dlp` (the `ADD` of the PyPI release data in `UtubeRest/Dockerfile`).
- Closed on 2026-12-08 at the user's request with checks unconfirmed: examples 3-8 and all three items under Manual check. Nothing was run on Linux.
- Examples 9 and 10 were run on Windows in a throwaway copy, on other ports (the plain `docker` development container in the background).
- The diff was reviewed in the session, without `/code-review`.
