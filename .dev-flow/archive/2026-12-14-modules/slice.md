# modules: the backend split into modules

Status: done (2026-12-14)
Roadmap: INFRA-2 `modules` (M9), decision 006

## Goal

A developer finds every backend class in the module of its context (Discovery, Acquisition, Storage, Accounts, Profiles) or in the shared `YtDlp` and `Host` parts, and a test fails when a module reaches into another's internals or something outside `YtDlp` starts a process. Users see no change: same routes, same answers.

## Out of scope

- A `.csproj` per module (decision 006: only once the tests keep catching violations).
- Any route, request or answer change; the frontend is untouched (its lazy-loaded feature modules are a later slice).
- Fixing behaviour while moving (known gaps stay gaps), except removing `ValuesController` if decided below.
- A domain model inside Discovery, Acquisition or Storage (decision 006: vertical slices there); the event dispatcher (comes with the first event, e.g. `ProfileDeleted`).
- Inner restructuring of Accounts and Profiles beyond what the boundary tests require.
- INFRA-1 `cors-from-env` (`CorsOrigins` only moves to `Host`).

## Domain

Contexts and decision 006 in `domain.md`. New: **module contract** (the types of a module that other modules may use), the **context map**, rules R72-R75:

- **R72**: Every backend type lives in a module (`UtubeRest.Discovery`, `.Acquisition`, `.Storage`, `.Accounts`, `.Profiles`) or in a shared part (`UtubeRest.YtDlp`, `UtubeRest.Host`); nothing stays in `Service`, `Controllers`, `ViewModel` or `Options`.
- **R73**: A module uses another module only through that module's contract, the types in `UtubeRest.<Module>.Contracts`.
- **R74**: Only `YtDlp` starts processes (`System.Diagnostics.Process`).
- **R75**: `YtDlp` depends on no module; `Host` only wires modules up (each module's setup), it holds no module rule.

Context map (goes into `domain.md` at close):

| Module | Owns | Uses |
|---|---|---|
| Discovery | search, pasted links, manifests | `YtDlp` |
| Acquisition | download queue, background download, info files, output layout | `YtDlp`; Discovery's manifest reader |
| Storage | listing, playing, deleting files, empty folders, disk space | Acquisition's download layout (info files, folder kinds) |
| Accounts | users, logins, auth modes, roles | - |
| Profiles | profiles | Accounts' `ICurrentUser` |
| `YtDlp` (shared) | running `yt-dlp`: `OsService`, `ShellQuote`, cookies parameter, `YtDlpOptions` | - |
| `Host` (shared) | `Program`, `AppSettings`, `ConfigFolder`, `CorsOrigins`, `StorageOptions`, `AppDatabase`, `BrowserCookie` | every module's setup |

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | the API as it is before the move | listing every endpoint (method and route template) | the list equals a saved fixture `routes.txt` taken before any file moves (written and green first) | `ApiSnapshotTests.Every_route_is_the_one_saved_before_the_move` | [x] |
| 2 | the same | reading the OpenAPI document | it equals a saved `swagger.json` fixture (request and answer shapes unchanged) | `ApiSnapshotTests.The_openapi_document_is_the_one_saved_before_the_move` | [x] |
| 3 | the `UtubeRest` assembly | checking namespaces | every type is in a module or `YtDlp` / `Host` (R72); red today (`UtubeRest.Service`, `.Controllers`, ...) | `ArchitectureTests.Every_type_lives_in_a_module_or_a_shared_part` | [x] |
| 4 | Discovery, Acquisition, Storage, Accounts, Profiles | checking dependencies | no module uses another module's non-contract types (R73); red after the first moves (`StreamStorageController` uses `VideoLink`, the download uses `AvYtManifest`) until contracts exist | `ArchitectureTests.Modules_use_each_other_only_through_contracts` | [x] |
| 5 | every type outside `YtDlp` | checking dependencies | none uses `System.Diagnostics.Process` (R74); `YtService` no longer inherits `OsService` | `ArchitectureTests.Only_YtDlp_starts_processes` | [x] |
| 6 | `YtDlp` | checking dependencies | it uses no module (R75) | `ArchitectureTests.YtDlp_depends_on_no_module` | [x] |
| 7 | a deliberately bad type in the test assembly (a module class using another's internal) | the rule of example 4 runs on it | it fails naming both types (the rules can fail) | `ArchitectureTests.The_module_rule_catches_a_module_using_another_modules_internals` (`ArchitectureSamples.cs`) | [x] |
| 8 | `YtService` split: Discovery's search and manifest service, Acquisition's download service | the existing tests, moved to mirror the folders | all green, unchanged except namespaces and class names | the whole suite | [x] |
| 9 | `StreamStorageController` split into a Storage controller and an Acquisition controller | `api/StreamStorage/Import`, `files`, `stream`, `space`, `empty-folders` | same answers (examples 1-2 and the existing endpoint tests) | `LibraryListingTests`, `DiskSpaceEndpointTests`, `EmptyFoldersEndpointTests`, ... | [x] |
| 10 | `ValuesController` removed | `GET /api/Values` | 404; the known gap and its row 6 closed | `ApiSnapshotTests` (both fixtures drop it in one reviewed step) | [x] |
| 11 | the production image | `docker compose -f docker-compose.yml build` | builds | by hand | [x] |

## Approach

1. Add ArchUnitNET to `UtubeRest.Tests`; write examples 1-2 green against today's code, then 3-7 red.
2. Shared parts first: `UtubeRest/YtDlp/` (`OsService` as a runner class, `ShellQuote`, cookies parameter, `YtDlpOptions`), `UtubeRest/Host/` (`AppSettings`, `ConfigFolder`, `CorsOrigins`, `StorageOptions`, `Program` stays at the root as the entry file but in `Host`'s namespace if possible).
3. `UtubeRest/Modules/Discovery/`: `SearchController`, search and manifest part of `YtService` (`SearchService`), `*Command`, `*ResultParser`, `SearchFilter`, `SourceFilter`, `SearchKind`, `SearchFailure`, `SearchResults`, `TabResults`, `PastedUrl`, `VideoLink`, `ManifestMapper`, `AvYtManifest`, `ViewModel/*`.
4. `UtubeRest/Modules/Acquisition/`: an `ImportController` on `api/StreamStorage` (`Import`), `StreamDownloadQueue`, `StreamDownloadBackgroundService`, download part of `YtService`, `InfoFiles`, output layout (`OutputLocation`, `VideoFolder`).
5. `UtubeRest/Modules/Storage/`: a `StorageController` on `api/StreamStorage` (the rest), `LibraryPath`, `LibraryDelete`, `EmptyFolders`, `FolderKind`.
6. Contracts (`Modules/Discovery/Contracts/`, `Modules/Acquisition/Contracts/`, Accounts' `ICurrentUser` into `Modules/Accounts/Contracts/`) until examples 3-7 are green; remove `ValuesController`.
7. `UtubeRest.Tests`: mirror folders (`Discovery/`, `Acquisition/`, `Storage/`, `YtDlp/`, `Host/`); fixtures stay in `Fixtures/`.
8. Docs: `CLAUDE.md` (the `YtService` rule becomes "in the module that uses it, through `YtDlp`"; `YtService.ShellQuote` path; smoke test), `domain.md` (contexts table "Code today", context map, R72-R75), `docs/dev/reference.md` (class names and paths), `docs/dev/known-gaps-and-bugs.md` (paths; `Values` gap), `.dev-flow/lessons.md` if the move teaches something.
9. `docker compose -f docker-compose.yml build`.

## Manual check

In the main checkout after merging (a worktree has no `download\` or `cookies\`), run A of `docs/dev/manual-checks.md`:

- [x] `GET /api/Account/me` answers the Owner.
- [x] A video search, a playlist search, a channel search and a pasted link stream results.
- [x] Formats loads a manifest; Queue download of audio and video: the merged file lands in `download\<id>\merge\...` with its info files.
- [x] Downloaded files lists it, it plays, delete and Remove empty folders work, disk space shows.

## Notes

- Shaping started 2026-12-14 on `feat/modules` (worktree `E:\repos\udownload-modules`, off `master` at `5b83fef`).
- No `yt-dlp` or container behaviour is relied on beyond what runs today; nothing new to try in the container.

Decided with the user on 2026-12-14:

1. Crossings through contracts: Discovery's contract is a manifest reader (parsed manifest and raw JSON) that Acquisition uses; Acquisition's contract is the download layout (`InfoFiles`, folder kinds, `VideoFolder`) that Storage uses. Context map: Acquisition -> Discovery, Storage -> Acquisition.
2. A contract is the `UtubeRest.<Module>.Contracts` namespace (folder `Contracts/`); example 4 allows cross-module use only of those types.
3. `ValuesController` is removed: `GET /api/Values` becomes 404, the one route change, made in its own reviewed step of the route fixture; its known-gap entries close.
4. The OpenAPI document is snapshotted (example 2).
5. ArchUnitNET (`TngTech.ArchUnitNET.xUnit`).
6. The stored-files module is **Storage**, not Library (asked during implementation): a user's own library (M7, personal folders) is another domain and will belong to Profiles or Accounts, depending on access rights; that is decided with M7. Class names that say library (`LibraryPath`, `LibraryDelete`, library item, library view) keep their names in this slice.

Implementation (2026-12-14):

- Names: Discovery `SearchService` (searches, manifests; implements `IVideoManifests`), Acquisition `DownloadService`, `ImportController`, Storage `StorageController` (both controllers on `[Route("api/StreamStorage")]`), `YtDlp/YtDlpArgs` (common arguments, `ShellQuote`, `LastLines`), `OsService` now a static class. Module setups `AddDiscovery`, `AddAcquisition` like `AddAccounts`. `Program` is in `Host` (namespace `UtubeRest.Host`).
- Contracts: Discovery `IVideoManifests` + `VideoManifest`, `AvYtManifest`, `VideoLink`, `ManifestFormat` (the format-field helpers `IsNone`, `FormatBitrate`, `BuildResolution`, which the download's folder names share with `ManifestMapper`); Acquisition `InfoFiles`, `FolderKind`; Accounts `ICurrentUser` (the rest of the old file is `CurrentUser.cs`). `VideoFolder` stays inside Acquisition: no other module needs it.
- Modules are flat folders plus `Contracts/`: no feature sub-folders at this size.
- The OpenAPI snapshot ignores `tags` and the order of `paths`: both follow the controller an action sits in. With Values gone, the only differences were `/api/Values` and the seven raw-manifest schemas only it returned (checked by comparing both documents).
- `ValuesController` removed with the `OsService` methods only it used (`RunUnixCommand`, both `RunUnixCommandAsync`) and `GetCookiesParameterPublic`; known gap "Old `Values` downloads" and bug row 6 closed.
- The first process rule passed against the old code: `Process` lives in an assembly ArchUnitNET did not load, so a type filter on it matched nothing. Matching the dependency's name (`NotDependOnAnyTypesThat().HaveFullNameMatching`) made it red first (lesson added).
- Production image: built the API's Dockerfile under a separate tag (`utuberest:modules-check`, then removed) so the main checkout's `utuberest` image stayed; the frontend did not change.

Manual check, 2026-12-14, run by the agent on `master` at `376e420` (dev, `none` mode, main checkout):

- `Account/me` answered the Owner. Video, playlist and channel searches, a playlist's videos (`playlistCount` 4749), a channel's videos tab and two pasted links (a channel, a video) streamed results through the API.
- `fetchmanifest/ZKhfKFcL7tg` gave 8 audio and 18 video formats; `Import` of 278 + 249 answered 202, and the file landed in `download/ZKhfKFcL7tg/merge/144p-30fps-vp9-278+low-opus-en-249/` beside `description.md` and `manifest.json`.
- In the browser pane: Downloaded files listed it as `merge video/webm` without the info files, the player played it, Delete (confirmed) removed it, Remove empty folders said "Removed 2 empty folders" (only the test video's), the top bar showed "383 GB free of 485 GB" at 1280 px. The test video's folder keeps its two info files, as R39 says.
- The production image was not rebuilt from the main checkout; the API Dockerfile built in the worktree.
