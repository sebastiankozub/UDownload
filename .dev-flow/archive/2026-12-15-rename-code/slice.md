# INFRA-5: rename-code

Status: done
Roadmap: INFRA-5 `rename-code` (M9), after INFRA-4 `rename`

## Goal

A developer finds the code under the app's name: `ReelNest.sln` with `ReelNest.Api`, `ReelNest.Api.Tests` and `ReelNest.Web`. Users notice no change, and an install keeps working through the update.

## Out of scope

- The old names that INFRA-4 still reads stay: `udownload.db` (R87), `udownload_session`, `udownload_profile` (R88), and the history lines in `docs/user/update.md`, `.env`, `.env.example`, `settings.md`.
- Archived slices (`.dev-flow/archive/`) and history rows in the roadmap keep the old names.
- Routes, JSON, OpenAPI schema names, database tables and migration ids stay the same. No new migration.
- The GitHub repository and the local folder `E:\repos\udownload` are renamed by hand.
- Sessions surviving a restart: the API does not persist its data-protection keys, so a new container already signs `local` users out (see Notes).

## Domain

- **App name**: already ReelNest. After this slice the code's names follow it: `ReelNest.Api` (namespaces `ReelNest.Api.<Module>`, `ReelNest.Api.<Module>.Contracts`, assembly `ReelNest.Api.dll`), `ReelNest.Api.Tests`, `ReelNest.Web` (npm package and build output `reelnest-web`). Update the App name row and the context map at close.
- **R27** moves to `docker/40-reelnest.sh`.
- **New R89** (added to `domain.md`): the web container reads its certificate from `/etc/reelnest/tls`. When `/etc/udownload/tls` exists (the image never creates it, only a user's mount does) and `/etc/reelnest/tls` holds neither file, it uses the old folder and logs a line asking for the mount to move. R27 then applies to whichever folder is used.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | the API assembly | its types are loaded | the assembly is `ReelNest.Api` and every type that is not compiler-generated has a namespace starting `ReelNest.Api.` (a leftover `UtubeRest.X` turns it red: see it red once, lesson "vacuous rule") | `ArchitectureTests.Every_type_is_under_ReelNest_Api` (new); `Every_type_lives_in_a_module_or_a_shared_part` and the module rules use `ReelNest.Api` | [x] |
| 2 | the OpenAPI document | it is generated | it equals the saved snapshot. The only line that differs from before is `info.title`, `ReelNest.Api`; routes and schema names are unchanged | `ApiSnapshotTests` (fixture `openapi.json`: title only) | [x] |
| 3 | the migrations and model snapshots with the new namespaces | EF compares model and snapshot | no pending model change; migration ids are unchanged, so a database from before the rename has nothing to apply | `dotnet ef migrations has-pending-model-changes` for both contexts (by command); `TestDatabaseTests`, `AppDatabaseStartupTests` (existing) | [x] |
| 4 | the INFRA-4 moves | the old database file or old cookies arrive | they are handled as before (R87, R88): the constants `OldDatabaseFileName`, `OldName` keep the old values | `AppDatabaseMoveTests`, `AppDatabaseStartupTests`, `SignInEndpointTests`, `ProfilesEndpointTests` (existing, unchanged values) | [x] |
| 5 | the frontend | its specs run | `ReelNestApiService` (`service/reelnest-api.service.ts`) replaces `UtubeApiService`, every page uses it, and `npm test` passes; `ng build` writes `dist/reelnest-web` | existing specs, renamed imports; `npm run build` (by command) | [x] |
| 6 | the live tree | `git grep` for `UtubeRest`, `UtubeFront`, `UtubeApi`, `utube.service`, `UDownload`, `udownload` (not `youtube`) outside `.dev-flow/archive` | only the names under "Out of scope" are left | by command | [x] |
| 7 | a fresh checkout with empty `config/tls` | `docker compose up -d --build` (production), then the dev mode `--env-file .env.dev up --build api` | both images build from `ReelNest.Api/Dockerfile` and `ReelNest.Web`. The API answers `GET /api/Account/me`, and the web container generates `config/tls/server.crt` through `/etc/reelnest/tls` (CN `reelnest`), served on 64243 | by hand | [x] |
| 8 | an install run without compose, its certificate in `config/tls` mounted at `/etc/udownload/tls` | the new web image starts with the same `docker run` | it serves that certificate and logs the hint to mount at `/etc/reelnest/tls`; with only `server.crt` in the old folder it stops with R27's message; with the old folder empty it generates the pair there | by hand | [x] |
| 9 | a developer with the old dev certificate `UtubeRest.pfx` | the dev API starts | Kestrel looks for `ReelNest.Api.pfx` (named after the assembly), so HTTPS on 7101 fails until the developer exports it as `development.md` says; the user-secrets password still works (`UserSecretsId` kept). After that, Swagger opens | by hand | [x] |
| 10 | Visual Studio | it opens `ReelNest.sln` and runs Docker Compose (F5) | the API runs in `reelnest-api:dev` and Swagger opens; Test Explorer finds `ReelNest.Api.Tests` | by hand | [x] |

## Approach

1. `git mv`: `UtubeRest` → `ReelNest.Api` (`ReelNest.Api.csproj`, `ReelNest.Api.http` with `@ReelNest_HostAddress`), `UtubeRest.Tests` → `ReelNest.Api.Tests` (`ReelNest.Api.Tests.csproj`), `UtubeFront` → `ReelNest.Web`, `UDownload.sln` → `ReelNest.sln` (paths and names; GUIDs kept). Fix `ProjectReference`, `InternalsVisibleTo`. The untracked `UtubeRest.csproj.user` and `obj`/`bin` get moved or deleted by hand.
2. Namespaces and usings: `UtubeRest` → `ReelNest.Api` in every `.cs`, including the type-name strings in the migration `*.Designer.cs` and `*ModelSnapshot.cs` files (example 3).
3. Tests: `ArchitectureTests` (prefix, new test, seen red), `openapi.json` title, temp folder prefixes `udownload-*` → `reelnest-*` where they are not R87 data.
4. API image: `ReelNest.Api/Dockerfile` paths, `ENTRYPOINT ["dotnet", "ReelNest.Api.dll"]`; `docker-compose.yml` `dockerfile:`/`context:`, TLS mount `/etc/reelnest/tls`; check `.dockerignore` files.
5. Web: `angular.json` (project `reelnest-web`, `outputPath`), `package.json`/`package-lock.json` name, `Dockerfile`, `docker/40-udownload.sh` → `40-reelnest.sh` with R89, `/etc/reelnest/nginx.conf.template`, `nginx.conf.template` cert paths, CN `reelnest`.
6. `UtubeApiService` → `ReelNestApiService` (`service/reelnest-api.service.ts` + spec), field `utubeService` → `api` in components.
7. Tooling and docs: `.claude/launch.json`, `.claude/settings.json`, `.claude/skills/*`, `CLAUDE.md`, `README.md`, `docs/dev/*` (paths, `ReelNest.Api.pfx`, `--project ReelNest.Api`), `docs/user/without-compose.md` (new mount, old one still works), live `.dev-flow` docs (`README.md`, `domain.md`, `lessons.md`, decisions where they name code). Remove "the code keeps the old names" from `CLAUDE.md` and the App name row.
8. `dotnet test ReelNest.Api.Tests`, `npm test`, `docker compose -f docker-compose.yml build` (lesson: VS never runs the Dockerfile).

## Manual check

- [x] Example 7: fresh `config/tls` (move the folder aside), production `up`, `https://localhost:64243` shows the self-signed `reelnest` certificate, sign-in works; then dev mode with `npm start` from `ReelNest.Web`.
- [x] Example 8: `docker run ... -v "${PWD}/config/tls:/etc/udownload/tls" reelnest-web`: old cert served and hint logged; then with only `server.crt`, and with an empty folder.
- [x] Example 9: dev certificate re-exported as `ReelNest.Api.pfx`; Swagger at `https://localhost:7101/swagger`.
- [x] Example 10: Visual Studio, F5 on Docker Compose, Test Explorer.
- [x] An existing install (`data/reelnest.db` from INFRA-4) after `up --build`: users, profiles and themes kept, no migration applied in the log.

## Notes

- 2026-12-14: chose `ReelNest.Api` / `ReelNest.Api.Tests` / `ReelNest.Web` to match the compose services `api` and `web` and the images `reelnest-api` / `reelnest-web`. Chose `/etc/reelnest/tls` with the old mount still read (R89) so that installs run without compose need no change.
- Data protection keys: neither `PersistKeys*` nor `SetApplicationName` is used, so keys live in the container and the discriminator is the content root (`/app`, unchanged). Renaming the assembly signs nobody out beyond what a new container already does.
- Kestrel's dev certificate is looked up as `<ApplicationName>.pfx`, and `ApplicationName` is the assembly name: hence example 9.
- Swashbuckle's default title is the assembly name, and schema ids are type names without namespace: hence example 2.
- Nothing about `yt-dlp` changes; no container check needed for it.
- 2026-12-14, implementing: the regex source generator puts `GeneratedCode` types in `System.Text.RegularExpressions.Generated`, so example 1's test skips `GeneratedCodeAttribute` as well as `CompilerGenerated`. It was seen red on the assembly name and on a stray `UtubeRest.Host.Stray` type.
- R89 needs nginx to point at the chosen folder: `nginx.conf.template` now has `__TLS__`, filled by `40-reelnest.sh`.
- Pre-check of example 8 on the built `reelnest-web` image with temporary folders: a new empty mount generates a `CN=reelnest` pair; an old mount with a pair is used (hint logged, `nginx -t` passes); an old mount with only `server.crt` stops with R27's message; an empty old mount gets a generated pair. The hand check on a real install is still open.
- 2026-12-15, manual checks passed. Fresh install: `CN=reelnest`. Old mount: an empty folder gets a generated pair, and an old mount holding a pair is used (the certificate served on 443 has the same SHA-256 as `config/tls/server.crt`, and the files are not rewritten). Existing database: "No migrations were applied". Visual Studio: Swagger opens. The dev certificate first failed with "could not be found or is out of date" even with `ReelNest.Api.pfx` present: its export password did not match the user secret. A copy of `UtubeRest.pfx` worked; `development.md` already says to use the user-secrets password.

