# D3: one-command-deploy

Status: done
Roadmap: D3   MVP refs: D3

## Goal

The user can start the whole app on a homelab server or a local machine with one `docker compose up -d`, and use it from any device on the network at `http://<server-ip>:64200` or `https://<server-ip>:64243`, optionally under a path such as `/udownload`.

## Out of scope

- Publicly trusted certificates (Let's Encrypt), a certificate authority of our own, redirecting HTTP to HTTPS.
- Authentication (M3). The app stays open to anyone who reaches it.
- Step-by-step install instructions (D4); `README.md` and `docs/reference.md` only get the new commands and settings.
- Sharing port 80 with other apps through someone else's proxy (works through `BASE_PATH`, not set up or tested here).
- The `Container (Dockerfile)` launch profile.

## Domain

New words (add to `domain.md`):

- **Proxy**: the nginx in the frontend container; serves the page and forwards `<base path>/api` to the API, so the browser sees one origin.
- **Base path**: the path prefix the app is served under, `BASE_PATH`; empty (default) means the root.
- **Server certificate**: `tls/server.crt` and `tls/server.key` in the config folder; self-signed unless the user puts their own there.

New rules:

- **R26** The browser reaches the API only through the proxy at `<base path>/api`; a plain `docker compose up` publishes no API port.
- **R27** A server certificate is generated only when both files are missing; existing files are never changed.
- **R28** The base path is written with one leading and no trailing `/`, whatever form was typed.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | no `TableStorage` settings | the API starts in Production | it starts and `GET /api/StreamStorage/files` answers 200 | `ProductionStartupTests`: "starts without development settings" | [x] |
| 2 | no `.env`, Linux-like shell (no `APPDATA`) | `docker compose up -d --build` | no warnings; API in Production; only 64200 and 64243 published | by hand | [x] |
| 3 | app as in 2 | open `http://<server-ip>:64200` on another device, search, download, play with seeking | all work; every call goes to the same address under `/api` | by hand | [x] |
| 4 | a search with many results | it streams through the proxy | results appear while it runs, not all at the end; Stop ends `yt-dlp` | by hand | [x] |
| 5 | no `config/tls` | first start, open `https://<server-ip>:64243` | certificate files appear; after accepting the browser warning, 3 works | by hand | [x] |
| 6 | own `server.crt` / `server.key` in `config/tls` | restart | files unchanged, that certificate is served (R27); only one of the two present: the front stops and names the missing file | by hand (`curl`) | [x] |
| 7 | `CERT_HOSTS=192.168.1.10,nas.local`, no certificate | start | the generated certificate names them, plus `localhost` and `127.0.0.1` | by hand (`curl`) | [x] |
| 8 | `BASE_PATH=udownload/` | open `/udownload/`, reload `/udownload/video-search`, search | page, deep link and API work under `/udownload` (R28); `/udownload` without slash redirects | by hand | [x] |
| 9 | dev compose file added | `docker compose -f docker-compose.yml -f docker-compose.dev.yml up --build utuberest`, then `npm start` | as before: swagger on 7101, dev server on 64100 works | by hand | [x] |
| 10 | Visual Studio | start the `Docker Compose` profile | it uses the dev file; API debugs on 7101 | by hand | [x] |

## Approach

1. `UtubeRest.Tests/ProductionStartupTests.cs` (new, `Microsoft.AspNetCore.Mvc.Testing`); `UtubeRest/Program.cs`: remove the unused Azure Table wiring that stops Production (`Data/`, `Options/TableStorageOptions.cs`, the two Azure packages, `TableStorage` in `appsettings.Development.json`), after checking nothing else uses them.
2. `UtubeFront/docker/`: `nginx.conf` becomes a template with the base path, `<base path>/api/` forwarded to `utuberest:8080` (long read timeout, no buffering of streams and media), listening on 80 and 443; entrypoint scripts set the base path (`<base href>`, `config.json` `apiUrl` = `<base path>/api`) and create the certificate. `Dockerfile` adds `openssl`.
3. `docker-compose.yml`: front publishes `FRONT_PORT` 64200 and `HTTPS_PORT` 64243, mounts `config/tls`, gets `BASE_PATH`, `CERT_HOSTS`; API publishes no port; `restart: unless-stopped`; `init` creates `config/tls`.
4. `docker-compose.override.yml` renamed to `docker-compose.dev.yml` (plus API ports 5101/7101); `docker-compose.dcproj` points Visual Studio at it.
5. `.env.example`, `README.md`, `docs/reference.md`, `CLAUDE.md` run commands, `docs/IDEAS.md` ("Development mode only", "Unused storage setup"), `domain.md`.

## Manual check

- [x] `docker compose -f docker-compose.yml build`.
- [x] Examples 2-5 and 8 from a phone or second computer.
- [x] Examples 6, 7 with `curl -kv`.
- [x] Examples 9, 10.

## Notes

- Verified 2026-12-08: `utuberest:latest` without Development settings exits at start (`OptionsValidationException` for `TableStorageOptions`).
- Verified: without `APPDATA` the override still applies on a plain `up` (Development, mounts from `/Microsoft/UserSecrets`), hence the rename.
- Verified: `nginx:alpine` (1.31) has the TLS module but no `openssl` command; with `apk add openssl`, `-addext subjectAltName=` takes DNS and IP names.
- The API already sends `X-Accel-Buffering: no` on search streams, which nginx honours.
- The container cannot know the server's LAN IP, so the generated certificate names it only through `CERT_HOSTS`; the browser warns for a self-signed certificate either way.
- Visual Studio with a renamed override file is not verified (example 10): `docker-compose.dcproj` uses `AdditionalComposeFilePaths`.
- The site is copied under the base path at container start instead of using nginx `alias` with `try_files`, so files on disk match addresses.
- BusyBox `sed` rejects `/` inside brackets when `/` is the delimiter (found by the smoke test).
- Smoke test 2026-12-08 (ports 64300/64343, Linux paths, no YouTube calls): API in Production with no published port; list, range request, empty POST (400) through the proxy; certificate with the `CERT_HOSTS` names, unchanged after recreate; one certificate file missing stops the front with its name; under `BASE_PATH=udownload/` redirect, deep link, `config.json`, API and JS work.
- Review: `UseHttpsRedirection` redirected the proxy's plain-HTTP calls in development (HTTPS port configured); removed, test `ProductionStartupTests.PlainHttpRequestIsNotRedirected`, dev stack checked through the proxy and on the API ports. Open nit: `BASE_PATH=..` is accepted.
- Closed 2026-12-08: all examples and manual checks confirmed by the user. Follow-ups: `docs/IDEAS.md` (trusted certificate), `docs/BUGS.md` #9.
