# INFRA-3: app-database

Status: done
Roadmap: M9, INFRA-3 `app-database`: (foundation, no change for the user) have a SQLite database (a file in the `data` folder) with EF Core migrations applied on start: one `DbContext` per module with its table prefix (decision 006), a test setup on SQLite; `.env` can move the file with `DATA_DIR` as today

## Goal

The user can start the app as today and find `udownload.db` in the data folder, created and brought up to date on every start, ready for the profiles of USER-3; whoever writes the next slice can add a module's tables with one `DbContext`, one migration and a test database.

## Out of scope

- Any table with data: `profiles_profile` comes with USER-3, the Accounts and Identity tables with AUTH-2. Profiles gets only its `DbContext` and an empty first migration here.
- PostgreSQL, `DB_PROVIDER`, a second migration set and the mismatch check (AUTH-9).
- A setting in `.env` for the file: `DATA_DIR` moves the host folder, the container path stays `/home/app/data`. `Storage:DataPath` exists for tests and runs outside the container, like `Storage:DownloadsPath`.
- Backups, `VACUUM`, a downgrade (an older image on a newer database), rolling back a migration.
- Persisting ASP.NET data protection keys in the data folder (AUTH-2, when the session cookie needs them).
- Moving the existing code into modules, the event dispatcher and the architecture tests (INFRA-2).
- The `init` service: a database file left by an earlier `PUID` is not given to the new one (it already `chown`s only the top of the data folder).

## Domain

From `domain.md`: **Host folder** (data, `/home/app/data`), the **Accounts** and **Profiles** contexts; from decision 006: one `DbContext` per module on one database, each module's tables carry its prefix, across modules by id only.

New in `domain.md`:

- **App database**: the SQLite file `udownload.db` in the data folder; every module keeps its tables there, named with the module's prefix (`profiles_`, `accounts_`, ...), and only that module writes them. Not: the `yt-dlp` cache, also in the data folder.
- **Module migration**: a schema change of one module, kept in the module's `Migrations` folder and recorded in the module's own history table (`<prefix>_migrations`); every module's migrations are applied on start.
- Rules:
  - R42: every table of the app database starts with the prefix of the module that owns it, its migration history included.
  - R43: the API starts only with an app database it can open and bring up to date; otherwise it stops with a message naming the file.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | `Storage:DataPath` missing, blank, or `/srv/data/` | reading the database file | `/home/app/data/udownload.db`, or `/srv/data/udownload.db` (spaces and trailing `/` dropped) | `StorageOptionsTests.DatabaseFile_*` | [x] |
| 2 | an empty data folder | the API starts | `udownload.db` exists and no module has a pending migration (Profiles' first migration is applied) | `AppDatabaseStartupTests.EmptyFolder_CreatesTheDatabase` | [x] |
| 3 | a data folder that does not exist (VS `Container (Dockerfile)` profile, tests) | the API starts | the folder and `udownload.db` are created | `AppDatabaseStartupTests.MissingFolder_IsCreated` | [x] |
| 4 | a database from an earlier start, with an extra table and a row in it | the API starts again | the row is still there, and each module's history lists every migration once | `AppDatabaseStartupTests.SecondStart_KeepsTheData` | [x] |
| 5 | the database after start | listing its tables (`sqlite_master`) | every name starts with a module prefix: `profiles_migrations` here, no shared `__EFMigrationsHistory` (R42) | `AppDatabaseTests.EveryTable_HasItsModulePrefix` | [x] |
| 6 | a file where the data folder should be | the API starts | it stops with a message naming `.../udownload.db` (R43) | `AppDatabaseStartupTests.UnusableFolder_StopsTheApi` | [x] |
| 7 | the endpoint tests that start the whole API (`AccountEndpointTests`, `LibraryListingTests`, ...) | they run | each uses its own temporary data folder (`TestApp`), removed afterwards; nothing is written to `/home/app/data` (on Windows `E:\home\app\data`) | `TestAppTests.UsesATemporaryDataFolder` | [x] |
| 8 | a module's `DbContext` | a repository test asks `TestDatabase` for it | it gets the context on an in-memory SQLite database with the module's migrations applied, closed with the test | `TestDatabaseTests.ProfilesContext_IsMigrated` | [x] |
| 9 | the image built from the Dockerfile (`docker compose -f docker-compose.yml build`), `DATA_DIR` default | `docker compose up -d`, then a restart | `data\udownload.db` appears on the host next to `cache\`, and the API logs no migration on the second start; the same with the dev compose file and the VS `Container (Dockerfile)` profile | by hand | [x] |

## Approach

1. `UtubeRest/UtubeRest.csproj`: `Microsoft.EntityFrameworkCore.Sqlite` and `Microsoft.EntityFrameworkCore.Design` (private assets), 8.0.x like the other ASP.NET packages; `.config/dotnet-tools.json` (new) with `dotnet-ef` 8.0.x, so `dotnet tool restore` gives everyone the same tool (none is installed today).
2. `UtubeRest/Options/StorageOptions.cs`: `DataPath`, `DataRoot` (default `/home/app/data`), `DatabaseFile` (example 1); `StorageOptionsTests`.
3. `UtubeRest/Host/AppDatabase.cs` (new, the first file of the `Host` part, decision 006): `AddModuleDatabase<TContext>(prefix)` registers a module's context on the SQLite file with its history table `<prefix>_migrations`; `Migrate(services)` creates the folder, applies each registered module's migrations in order and turns a failure into the R43 message (examples 2-6).
4. `UtubeRest/Modules/Profiles/` (new): `ProfilesDbContext` (no entities yet, prefix `profiles_`), `ProfilesSetup.AddProfiles`, a design-time factory for `dotnet ef`, and `Migrations/` with the empty first migration from `dotnet ef migrations add Initial`.
5. `UtubeRest/Program.cs`: `AddProfiles`, then `AppDatabase.Migrate` after `Build()`, before the pipeline.
6. `UtubeRest.Tests/TestApp.cs` (new): a `WebApplicationFactory<Program>` setting `Storage:DataPath` to a temporary folder and deleting it on dispose; the 7 test files that create `WebApplicationFactory<Program>` use it (example 7). `UtubeRest.Tests/TestDatabase.cs` (new, example 8). New tests in `UtubeRest.Tests/Host/`.
7. `UtubeRest/Service/ConfigFolder.cs`: `DataPath` commented out in the `Storage` section of the template.
8. `UtubeRest/Properties/launchSettings.json`: mount `..\data` at `/home/app/data` in `Container (Dockerfile)` (today it has only cookies and downloads, so the database would die with the container).
9. Docs: `.env.example` (`DATA_DIR`: "the database `udownload.db` and the `yt-dlp` cache"), `README.md` (folder diagram), `docs/reference.md` (host folders), `docs/DOCKER_VOLUME_PATHS.md`, `domain.md` (words, R42, R43, Profiles "Code today"), `CLAUDE.md` (paths table: the data folder).

## Manual check

- [x] `docker compose -f docker-compose.yml build`, then `docker compose up -d`: `data\udownload.db` exists; `docker compose logs utuberest` shows the Profiles migration applied; the app searches and lists files as before.
- [x] `docker compose restart utuberest`: no migration in the logs, the file's date unchanged apart from the open.
- [x] Dev: `docker compose -f docker-compose.yml -f docker-compose.dev.yml up --build utuberest`, `GET https://localhost:7101/api/Values` answers; same file. (Confirmed 2026-12-09 with `Account/me` and `StreamStorage/files`; `Values` returns 500 for a reason unrelated to this slice: see Notes.)
- [x] Visual Studio `Container (Dockerfile)` profile: starts, `data\udownload.db` on the host. (Its log said "No migrations were applied": it opened the host file through the new mount.)
- [ ] Optional, not done: open `udownload.db` in a SQLite browser: only `profiles_migrations`.

## Notes

- Branch: `feat/auth-mode`, kept for this slice on the user's request (2026-12-09), on top of the closed `auth-mode` commits.
- Verified 2026-12-09 in `utuberest:latest` as uid 1654 on a Windows bind mount (Docker Desktop 29.9.3, SQLite 3.40.1 through the image's Python): two connections write and read the same file in both `delete` and `wal` journal modes. EF Core switches a new SQLite database to `wal`; the mount handles it. Then with .NET's bundled SQLite: the image built from the Dockerfile, on a scratch folder bind-mounted from Windows, created `udownload.db` (with `-wal`/`-shm`) and applied `Initial`; a second container on the same file logged "No migrations were applied".
- One shared `__EFMigrationsHistory` for several contexts would mix their migrations; a history table per module keeps them apart and follows the prefix rule (R42).
- Migrations on start run before the first request and before the download background service picks a job; with one container there is no race between instances.
- The Profiles context is created empty so the mechanism is real in production (a file, a history table) without taking USER-3's table.
- Implementation: example 7 went first, so that the endpoint tests ran on temporary folders before the API created a database on start. `TestApp` takes the builder setup in its constructor instead of `WithWebHostBuilder`, because a derived factory never disposes its parent, so the temp folder would be left behind.
- The migration runs in a hosted service (`AppDatabaseStartup`), not after `Build()` in `Program`: hosted services start in registration order (Profiles before the download background service), and a failure stops `WebApplicationFactory` and `app.Run()` alike (example 6).
- No design-time factory: `dotnet ef` builds the host through `Program` and stops at `Build()`, so nothing migrates at design time. Run it with the API as startup project, or it picks the dcproj: `dotnet tool restore`, then `dotnet ef migrations add <Name> --project UtubeRest/UtubeRest.csproj --startup-project UtubeRest/UtubeRest.csproj --context ProfilesDbContext --output-dir Modules/Profiles/Migrations --namespace UtubeRest.Profiles.Migrations`. With `--namespace`, EF writes the model snapshot to `UtubeRest/UtubeRest/Profiles/Migrations/`: move it next to the migration.
- `SqliteConnection.ClearAllPools()` before deleting a test folder: pooled connections keep the file open on Windows.
- `docs/DOCKER_VOLUME_PATHS.md` unchanged: its `/app/data` is a generic mount example, not the app's data folder.
- Manual check: `GET /api/Values` failed with "The input does not contain any JSON tokens" (`ValuesController.cs:45`) while search and download worked: its own `yt-dlp --dump-json` call printed nothing: `yt-dlp` warned "n challenge solving failed", the command has no `--js-runtime node` (stderr is discarded). Not caused by this slice; goes to known gaps at close.
- Manual check confirmed by the user on 2026-12-09 (steps 1-4). The dev compose run first failed on port 5101, held by a Visual Studio container; after that was stopped, the container left by the failed `up` ran without published ports until `--force-recreate`.
- Review at close (nits, not fixed): the config template offers `Storage:DataPath`, which moves the database off the mounted folder if set to another path; `CLAUDE.md` still says the paths of its table are hardcoded in `YtService` / `StreamStorageController`; `AddModuleDatabase` does not check the prefix form (`accounts` instead of `accounts_` would pass R42's test).
