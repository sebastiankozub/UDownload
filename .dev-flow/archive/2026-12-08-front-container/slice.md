# D1: front-container

Status: done
Roadmap: D1   MVP refs: D1

## Goal

The user can open the frontend from its own container (nginx serving the Angular build) and point it at the API by setting one address in configuration, without rebuilding or editing code.

## Out of scope

- `.env` file, configurable host ports and folders (D2). The front port and `API_URL` are plain values in `docker-compose.yml` here.
- One origin behind a reverse proxy, HTTPS for the frontend (D3). The frontend stays on plain HTTP and calls the API on its own origin (`https://localhost:7101/api`), so CORS is still needed.
- Install / update instructions (D4); only `docs/reference.md` gets the new container and setting.
- Moving the hardcoded download / cookies paths to configuration (`docs/IDEAS.md`, D2).
- Changing how the backend runs in Visual Studio's Docker mode.

## Domain

New words (added to `domain.md`):

- **API address**: the base URL the browser uses for every API call and stream (`.../api`), e.g. `https://localhost:7101/api` or, later, `/api`.
- **Frontend config**: `config.json` served next to the app and read once at start; today it holds only the API address.

New rule:

- **R22** The frontend takes the API address only from the frontend config; when the file is missing, unreadable or has no address, it uses `/api`. A trailing `/` is dropped.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | `config.json` is `{"apiUrl":"http://nas:7101/api"}` | the app starts and lists downloaded files | the request goes to `http://nas:7101/api/StreamStorage/files` | `app-config.spec.ts`: "uses the configured API address" | [x] |
| 2 | `apiUrl` is `http://nas:7101/api/` | any call is built | no double slash: `http://nas:7101/api/StreamStorage/files` | `app-config.spec.ts`: "drops a trailing slash" | [x] |
| 3 | config as in 1 | a video search stream URL is built | it starts with `http://nas:7101/api/Search/stream?` (streams use the same address) | `utube.service.spec.ts`: "builds stream URLs on the API address" | [x] |
| 4 | `config.json` answers 404 or is not JSON | the app starts | it starts anyway and uses `/api` | `app-config.spec.ts`: "falls back to /api when the config cannot be read" | [x] |
| 5 | `config.json` is `{}` or `apiUrl` is blank | the app starts | it uses `/api` | `app-config.spec.ts`: "falls back to /api without an address" | [x] |
| 6 | `ng serve` with the shipped `public/config.json` (`https://localhost:7101/api`) | search and download | works as before | by hand | [x] |
| 7 | front container started with `API_URL=http://nas:7101/api` | open `http://localhost:<front port>/config.json` | it shows `{"apiUrl":"http://nas:7101/api"}`; without `API_URL` it shows the shipped default | by hand | [x] |
| 8 | front container running | reload `http://localhost:<front port>/video-search` (a deep link) | the page loads, not an nginx 404 | by hand | [x] |
| 9 | API's `Cors:AllowedOrigins` lists the front container origin | search from the container's page | results arrive; from an origin not listed the browser blocks the call | by hand | [x] |
| 10 | `API_URL` changed and the front container restarted | reload the page (no hard refresh) | the new address is used (`config.json` is sent with `Cache-Control: no-store`) | by hand | [x] |

## Approach

1. `UtubeFront/src/app/app-config.ts` (new): `AppConfig` with `apiUrl`, a pure `apiAddressFrom(raw)` (R22) and a loader that fetches `/config.json` once; registered with `provideAppInitializer` in `app.module.ts`.
2. `UtubeFront/src/app/service/utube.service.ts`: `baseUrl` comes from `AppConfig` instead of the literal; drop `src/environments/environment.ts` if nothing else uses it (today nothing imports it).
3. `UtubeFront/public/config.json` (new): `{"apiUrl":"https://localhost:7101/api"}` for `ng serve` and as the image default.
4. `UtubeFront/Dockerfile` (new, multi-stage: `node` build with `npm ci` + `ng build`, then `nginx:alpine`), `UtubeFront/nginx.conf` (SPA fallback `try_files $uri /index.html`, `no-store` on `/config.json`), `UtubeFront/docker/40-api-config.sh` in `/docker-entrypoint.d/` writing `config.json` from `API_URL` when set, `UtubeFront/.dockerignore` (`node_modules`, `dist`, `obj`).
5. `docker-compose.yml`: service `utubefront` (build `UtubeFront`, `API_URL=https://localhost:7101/api`, port `64200:80`).
6. `UtubeRest/Program.cs` + `appsettings.json`: CORS origins from `Cors:AllowedOrigins` (today's four dev origins plus `http://localhost:64200`), instead of the literals.
7. `docs/reference.md` (frontend container, `config.json`, `API_URL`, CORS setting), `README.md` run section, `docs/IDEAS.md` "Frontend deployment" gap removed; `domain.md` words and R22.

## Manual check

- [x] `docker compose -f docker-compose.yml build` builds both images (lesson: VS Docker mode never runs the Dockerfile).
- [x] `docker compose up --build`, open `http://localhost:64200`: run one video search (results arrive), open a video's formats, start a download, see it under downloads and play it.
- [x] Reload `http://localhost:64200/video-search`: page loads (example 8).
- [x] `http://localhost:64200/config.json` shows the address; change `API_URL` in compose to a wrong host, `docker compose up -d utubefront`, reload: calls go to the wrong host (DevTools Network), then set it back (examples 7, 10).
- [x] Remove `http://localhost:64200` from `Cors:AllowedOrigins`, restart the API: the search is blocked by CORS in the console; put it back (example 9).
- [x] `npm start` on `http://localhost:64100` still works (example 6).

## Notes

- Runtime config (`config.json` + `API_URL` at container start) chosen over a build-time Angular environment: one image works for any API address, and D2 can feed `API_URL` from `.env`. D3 will set it to `/api` (same origin), which is also the fallback.
- The browser, not the container, calls the API, so `API_URL` must be an address reachable from the browser (`https://localhost:7101/api` on the Docker host), never the compose service name.
- HTTP page calling the HTTPS API is not mixed content, so the dev certificate setup stays as is.
- Verified 2026-12-08 in `nginx:alpine`: the entrypoint runs executable `/docker-entrypoint.d/*.sh` before nginx starts, with the container's env vars. The script must be executable (`COPY --chmod=755`) and LF (`*.sh text eol=lf` in `.gitattributes`, since `* text=auto` would check it out CRLF on Windows).
- Checked with curl against the built `utubefront` image (no API, no YouTube): with `API_URL` `config.json` holds it, without it the shipped default; `config.json` has `Cache-Control: no-store`; `/video-search` answers 200 with `index.html`. The browser parts of examples 6-10 remain for the manual check.
- Example 3 passed on first run: example 1 already routed every URL through the `baseUrl` getter. Kept as a guard for stream URLs.
- Existing playlist, channel and paste-url specs parsed stream URLs with `new URL(url)`, which needs an absolute address; with the `/api` default they now resolve against `location.href`. What they assert (query parameters) is unchanged.
- An unknown path (also a missing `.js`) gets `index.html` with 200: the usual SPA fallback.
- `src/environments/environment.ts` removed: nothing imported it.
- Front port 64200 is next to the dev server's 64100; D2 moves it to `.env`.
- Closed 2026-12-08: all examples and manual checks confirmed by the user. Review found no bugs; noted: an `API_URL` with `"` or `\` would write invalid JSON (the app then uses `/api`), and Visual Studio's Docker Compose profile now also builds and starts `utubefront`.
