# CLAUDE.md

Rules and pointers for UDownload. Details live elsewhere; open them only when the task needs them:

- endpoints, frontend routes and screens, HTTPS/Visual Studio setup: `docs/reference.md` (read the section you need),
- the open slice: `.dev-flow/slices/*/slice.md`; workflow: `.dev-flow/README.md` (see "Dev flow" below),
- `yt-dlp` notes: `docs/yt-dlp-search.md` (what search can and cannot do), `docs/yt-dlp-commands.md`, `docs/yt-dlp-help.txt`; `docs/yt-dlp-README.md` is large, search it, don't read it whole,
- known gaps and defects: `docs/known gaps & bugs.md`,
- cookies: `docs/COOKIES_SETUP.md`; Docker volumes: `docs/DOCKER_VOLUME_PATHS.md`.

## Project

YouTube helper, experimental / educational use only. MVP: search YouTube, inspect formats, download video/audio (or merge) with `yt-dlp` into the mounted volume, list downloaded files, play them through the frontend.

- `UtubeRest`: ASP.NET Core 8 API, runs only in its Linux container (`yt-dlp`, `ffmpeg`, Node.js for the JS challenge).
- `UtubeFront`: Angular 19, NgModule-based (not standalone), Angular Material 19. API address from `config.json` (`AppConfig`; `public/config.json` says `/api`, which `ng serve` forwards to `http://localhost:5101` via `proxy.conf.json`), dev server `http://localhost:64100`, container `http://localhost:64200` (`API_URL`).

## Technical rules

- `yt-dlp` for everything YouTube. Don't bring back `YoutubeExplode` (removed). Manifest work uses `AvYtManifest` / `AvYtFormatManifest`.
- New `yt-dlp` functionality goes in `YtService` (`UtubeRest/Service/YtService.cs`), not in controllers; shell execution goes through `OsService`. Options come from the `YtDlp` section of `appsettings.json` (`YtDlpOptions`).
- Quote shell arguments built from user input with `YtService.ShellQuote`: commands run through a shell in the container.
- Parsing of `yt-dlp` output and domain rules live in plain classes without `Process`, files or HTTP (e.g. `Service/SearchResultParser.cs`), tested in `UtubeRest.Tests` against saved output in `UtubeRest.Tests/Fixtures/`. Tests never call YouTube.
- Frontend: a page puts status and buttons in the bottom bar via `<ng-template cdkPortal>` (see `VideoSearchComponent`); search state lives in root `*Session` services; streams go through `SearchStream`; specs use `testing/fake-stream.ts`. Shared formatters in `formatting.ts`. Restart `ng serve` after adding packages or changing `angular.json`.
- Prefer surgical changes in `UtubeRest` and `UtubeFront`; reuse existing patterns before adding helpers.

## Dev flow

Work follows `.dev-flow/README.md` (slices, TDD, light DDD), driven by the `slice-new`, `slice-implement` and `slice-close` skills. Read lazily:

- always: the open `slice.md`;
- `lessons.md` before writing code (short);
- `domain.md`, `roadmap.md`, `docs/IDEAS.md`: only the parts the task touches; search them by keyword instead of reading them whole. Read `IDEAS.md` and `roadmap.md` before proposing new features.

## Paths (container vs host)

| Container | Host (repo root) | Purpose |
|---|---|---|
| `/home/app/downloads` | `download\` | downloaded media, mounted **read-write** |
| `/home/app/cookies/youtube.txt` | `cookies\youtube.txt` | Netscape cookies; **read-write** (`yt-dlp` writes refreshed cookies back) |
| `/home/app/data/udownload.db` | `data\udownload.db` | the app database (SQLite), created and migrated on start; one `DbContext` per module, tables prefixed by module (`Host/AppDatabase.cs`); tests use `TestApp` / `TestDatabase`, never this file |

Hardcoded in `YtService` and `StreamStorageController`. `YtService` adds `--cookies` when `YtDlp:UseCookies` is true and the file exists.

## Troubleshooting `yt-dlp`

- Searches empty and logs show "Signature solving failed" / "n challenge solving failed" / "Only images are available": `yt-dlp` is outdated, rebuild the image.
- "Sign in to confirm you're not a bot": cookies expired, re-export them.

## Build, run, check

```powershell
docker compose --env-file .env.dev up --build utuberest   # backend: https://localhost:7101/swagger (.env.dev picks both compose files)
cd UtubeFront; npm install; npm start        # frontend: http://localhost:64100
```

- Run the backend only in Docker, never `dotnet run`. Smoke test: `GET https://localhost:7101/api/Account/me` (`api/Values` calls YouTube and is broken, see known gaps). Plain `docker compose up -d` is the user setup: production, app and API at `http://localhost:64200`.
- Backend build: `dotnet build UtubeRest/UtubeRest.csproj`.
- New migration (after `dotnet tool restore`): `dotnet ef migrations add <Name> --project UtubeRest/UtubeRest.csproj --startup-project UtubeRest/UtubeRest.csproj --context <Module>DbContext --output-dir Modules/<Module>/Migrations --namespace UtubeRest.<Module>.Migrations`; without `--startup-project` it picks the dcproj; for a module's first migration the model snapshot lands in `UtubeRest/UtubeRest/<Module>/Migrations/`: move it next to the migration.
- Backend tests: `dotnet test UtubeRest.Tests` (with the path; a bare `dotnet test` also builds the dcproj). Use `--filter` and quiet verbosity when only part matters.
- Frontend build: `cd UtubeFront; npx ng build --configuration development`. Karma specs: `npm test`.

## Working rules

- Never commit anything from `download/` or `cookies/`.
- Don't run `yt-dlp` against YouTube on the host to test changes: it runs in the container, with the user's cookies.
- When endpoints or screens change, update `docs/reference.md` (and `README.md` if user-facing).
- Commit messages: [Conventional Commits](https://www.conventionalcommits.org/), `<type>(<scope>): <summary>`, lowercase, imperative, no trailing period. Types `feat fix chore docs refactor test perf build ci`; scopes `rest`, `front`, `docker`, `yt-dlp`. E.g. `feat(rest): add download job status endpoint`. Don't rewrite older free-form history.
