# CLAUDE.md

ReelNest (UDownload before INFRA-4): self-hosted YouTube helper (search, inspect formats, download with `yt-dlp`, list and play files). Experimental / educational use only.

- `ReelNest.Api`: ASP.NET Core 8 API, runs only in its Linux container (`yt-dlp`, `ffmpeg`, Node.js). Modules in `Modules/<Module>/` (decision 006).
- `ReelNest.Web`: Angular 19, NgModule-based (not standalone), Angular Material 19.
- `ReelNest.Api.Tests`: xUnit; `TestApp` / `TestDatabase`, fixtures in `Fixtures/`.

## Read when needed

| Need | Where |
|---|---|
| run, test, migrations, Visual Studio | `docs/dev/development.md` |
| endpoints, routes, screens, running details | `docs/dev/reference.md` (read the section you need) |
| known defects | `docs/dev/known-gaps-and-bugs.md` |
| manual checks waiting for a person; how to run each mode | `docs/dev/manual-checks.md` |
| what `yt-dlp` search can do; tried commands | `docs/dev/yt-dlp/search.md`, `docs/dev/yt-dlp/commands.md`; `upstream-readme.md` is large: search it |
| how users install, configure, update | `docs/user/` (only when a change touches it) |
| the open slice; workflow | `.dev-flow/slices/*/slice.md`; `.dev-flow/README.md` |
| before writing code | `.dev-flow/lessons.md` (short) |
| domain words and rules; plans | `.dev-flow/domain.md`, `.dev-flow/roadmap.md`, `docs/dev/ideas.md`: search by keyword, don't read whole. Read `ideas.md` and `roadmap.md` before proposing features |

Work follows `.dev-flow/README.md` (slices, TDD, light DDD) via the `slice-new`, `slice-implement`, `slice-close` skills. A whole milestone runs unattended with `/night-prep M5`, then `/night M5` or `pwsh scripts/night/night.ps1 -Milestone M5` (`.dev-flow/README.md`, "Night run"; rules in `.claude/autonomous.md`). Doc upkeep table: `docs/dev/README.md`.

## Technical rules

- `yt-dlp` for everything YouTube. Don't bring back `YoutubeExplode`. Manifest work uses `AvYtManifest` / `AvYtFormatManifest`.
- Backend modules (decision 006): `Modules/Discovery`, `Acquisition`, `Storage`, `Accounts`, `Profiles`; shared `YtDlp/` and `Host/`. A module uses another only through its `Contracts` namespace; `ReelNest.Api.Tests/Architecture` checks it (context map in `.dev-flow/domain.md`).
- New `yt-dlp` functionality goes in the module that uses it (e.g. `SearchService`, `DownloadService`), not in controllers, through `YtDlp`: `OsService` runs commands (the only place a process starts), `YtDlpArgs` builds the common arguments. Options from the `YtDlp` section (`YtDlpOptions`).
- Quote shell arguments built from user input with `YtDlpArgs.ShellQuote`: commands run through a shell.
- Parsing of `yt-dlp` output and domain rules live in plain classes without `Process`, files or HTTP, tested against saved output in `ReelNest.Api.Tests/Fixtures/`. Tests never call YouTube.
- Database: SQLite `data/reelnest.db`, one `DbContext` per module, tables prefixed by module (`Host/AppDatabase.cs`); tests never touch the real file.
- Frontend: a page puts status and buttons in the bottom bar via `<ng-template cdkPortal>` (see `VideoSearchComponent`); search state in root `*Session` services; streams through `SearchStream`; specs use `testing/fake-stream.ts`; formatters in `formatting.ts`.
- Prefer surgical changes; reuse existing patterns before adding helpers.

## Commands

```powershell
docker compose --env-file .env.dev up --build api   # backend: https://localhost:7101/swagger
cd ReelNest.Web; npm install; npm start                     # frontend: http://localhost:64100
dotnet test ReelNest.Api.Tests                               # with the path; bare `dotnet test` builds the dcproj
cd ReelNest.Web; npm test
```

- Backend only in Docker, never `dotnet run`. One backend at a time. Smoke test: `GET https://localhost:7101/api/Account/me`.
- Restart `ng serve` after adding packages or changing `angular.json`.
- Container paths (`/home/app/downloads`, `/home/app/cookies/youtube.txt`, `/home/app/config`, `/home/app/data`) map to `download\`, `cookies\`, `config\`, `data\`.

## Troubleshooting `yt-dlp`

- Empty searches, "Signature solving failed" / "n challenge solving failed" / "Only images are available": `yt-dlp` outdated, rebuild the image.
- "Sign in to confirm you're not a bot": cookies expired, re-export them.

## Working rules

- Never commit anything from `download/` or `cookies/`; no secrets in `.env` / `.env.dev` (they are committed).
- Don't run `yt-dlp` against YouTube on the host: it runs in the container, with the user's cookies.
- Endpoints or screens change: update `docs/dev/reference.md`, and `docs/user/using.md` if users see it.
- Commits: Conventional Commits, `<type>(<scope>): <summary>`, lowercase, imperative, no trailing period. Types `feat fix chore docs refactor test perf build ci`; scopes `rest`, `front`, `docker`, `yt-dlp`. Don't rewrite older history.
- A finished branch goes into `master` with `git merge --no-ff` (a merge commit, never a fast-forward).
