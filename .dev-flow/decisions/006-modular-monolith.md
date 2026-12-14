# 006: a modular monolith, modules by context, layers only where the domain needs them

Status: accepted
Date: 2026-12-09

## Problem

`ReelNest.Api` is one project of about 40 files, cut by technical kind (`Controllers/`, `Service/`, `ViewModel/`). Three contexts are named in `domain.md` (Discovery, Acquisition, Library) but the code does not show them:

- `YtService` (about 600 lines) serves all three: search, manifest and download, plus the cookie and shell plumbing;
- `StreamStorageController` holds Acquisition (`Import`) and Library (`files`, `stream`, `space`, delete);
- every class sits in `Service/`, so nothing stops one context from using another's internals.

M3, M4 and M7 bring a database (decision 005), users and logins, profiles, search history and personal folders. These add data with real rules. Once that data sits in shared tables, wrong boundaries cost a migration to fix. The app runs as one container for one household and is built by one developer.

## Options

| Option | For | Against |
|---|---|---|
| A. Keep the layout by technical kind | nothing to move | contexts stay invisible; auth, profiles and library rules pile into `Service/`; tables get shared by accident |
| B. Modular monolith, Clean Architecture in every module (Domain / Application / Infrastructure / Api projects each) | strict, familiar | ~4 projects per module, mostly pass-through in Discovery and Acquisition, which are wrappers around `yt-dlp`; much wiring for one developer |
| C. Modular monolith, one folder per module, vertical slices inside; a domain model only in modules with rules; boundaries checked by tests | contexts visible; ceremony only where it pays; easy to split into projects later | boundaries enforced by tests, not the compiler, until a module gets its own project |
| D. Services (one container per context) | independent deployment | network, versioning and data consistency for no gain: one host, one household, `yt-dlp` and `ffmpeg` in one image |

## Decision

C.

> Amended 2026-12-14 (INFRA-2): the module called Library below is **Storage** (stored files, playback, deletion, disk space). A user's own library and personal folders (M7) are a different domain and will belong to Profiles or Accounts, depending on access rights; decided with M7. `ValuesController` was removed, not moved to `Host`.

- **Modules** match the contexts in `domain.md`:

  | Module | Owns | Code today |
  |---|---|---|
  | Discovery | searching YouTube, pasted links, manifests; later the search history (USER-2) | `SearchController`, search and manifest parts of `YtService`, `*Command`, `*ResultParser`, `SearchFilter`, `SourceFilter`, `PastedUrl`, `VideoLink`, `ManifestMapper` |
  | Acquisition | turning a selection into files: queue, background download, info files, output location | `Import` of `StreamStorageController`, `StreamDownloadQueue`, `StreamDownloadBackgroundService`, `InfoFiles`, download part of `YtService` |
  | Library | listing, playing, deleting files, disk space; later personal folders (M7) | the rest of `StreamStorageController`, `LibraryPath`, `LibraryDelete`, `FolderKind` |
  | Accounts (M3) | users, logins, auth modes, roles | new |
  | Profiles (M4) | profiles, the theme of a profile, the install-wide theme settings (UI-6) until they grow | new |

- **Shared parts**, owned by no context:
  - `YtDlp`: running `yt-dlp` (`OsService`, `ShellQuote`, the cookies parameter, `YtDlpOptions`). It is the anti-corruption layer: raw `yt-dlp` output is parsed inside the module that asked for it and never leaves it.
  - `Host`: `Program`, `AppSettings`, `ConfigFolder`, `CorsOrigins`, `StorageOptions`, `ValuesController` (smoke test).
- **Layout**: `ReelNest.Api/Modules/<Module>/` and `ReelNest.Api/YtDlp/`, `ReelNest.Api/Host/`; namespaces follow folders (`ReelNest.Api.Discovery`, ...). Tests mirror them in `ReelNest.Api.Tests`. One project for now.
- **Inside a module**:
  - Discovery, Acquisition, Library: vertical slices, a folder per feature (endpoint, command, parser, rules). No Domain / Application / Infrastructure split.
  - Accounts, Profiles and the folder tree of Library: a small domain model (entities, value objects, invariants) without EF Core, HTTP or files, tested like the parsers are today. EF mapping and endpoints sit beside it in the module.
- **Boundaries**:
  - A module exposes a small public interface (e.g. `IProfiles`); everything else is `internal` or at least not used from outside. `YtService` is split: each module gets its own `yt-dlp` operations on top of `YtDlp`.
  - Endpoints and routes do not change while moving: `StreamStorageController` becomes two controllers keeping the `api/StreamStorage/...` routes, so the frontend is untouched.
  - Architecture tests in `ReelNest.Api.Tests` (NetArchTest or ArchUnitNET) check that no module uses another's internals and that only `YtDlp` starts processes.
- **Data** (from INFRA-3 `app-database` on):
  - Each module owns its tables and is the only one writing them: Accounts `app_user`, `user_login` (and Identity tables in `local` mode); Profiles `profile`; Discovery search history; Library folders.
  - One `DbContext` per module on the same database and connection. Tables carry the module's prefix (`accounts_`, `profiles_`, ...), since SQLite has no schemas; the same names on PostgreSQL. Migrations per module.
  - Across modules only by id (`UserId`, `ProfileId`): no EF navigation properties and no foreign keys across modules. Deleting a profile is told to other modules by an event, not by a cascade.
- **Communication**: in-process calls through the public interfaces; in-process domain events (a small dispatcher) when one module reacts to another, e.g. `ProfileDeleted` → Library drops that profile's folders, Discovery its history. No message bus, no outbox.
- **Frontend**: lazy-loaded Angular feature modules per backend module (search pages, downloads, library, account and profiles), root `*Session` services stay per feature.
- **Process**: DDD stays a way of working: `domain.md` keeps the language and gets a context map (who calls whom, who owns which data); decisions go to `decisions/`.
- **Later, if needed**: a module moves to its own `.csproj` when the architecture tests keep catching violations or when it grows large (Accounts is the likely first). Separate services only if a part has to run on another machine.

## Not doing

- One project per layer per module (option B) before a module's rules call for it.
- MediatR or another mediator library: plain interfaces and a small event dispatcher are enough.
- A message bus, outbox or separate containers per context.
- Renaming endpoints as part of the move.

## Risks and how we check them

| Risk | Experiment or test | Result |
|---|---|---|
| A module reaches into another's internals | architecture tests in `ReelNest.Api.Tests` | open |
| Moving files breaks behaviour | the move is a refactor slice: the whole test suite and a smoke test in the container (search, download, play) stay green, no route changes | open |
| One `DbContext` per module complicates migrations on two providers (decision 005) | in AUTH-9 `postgres`, run each module's migrations on SQLite and PostgreSQL in the same database | open |
| A transaction spans two modules (e.g. AUTH-8 adds logins while users exist) | keep such work inside one module (logins belong to Accounts); where it cannot be, the event handler is idempotent and can run again | open |
| The event dispatcher loses an event if the app stops between save and dispatch | acceptable for a home app; handlers check on start (e.g. folders of a missing profile) if it ever matters | open |

## Slices

In `roadmap.md`: INFRA-2 `modules` (M9) moves the existing code at any time; the new modules are created in the module layout from the start, Accounts from AUTH-1 and Profiles from USER-3 (changed 2026-12-09, when profiles came first). When it is done, `CLAUDE.md` changes its rule "new `yt-dlp` functionality goes in `YtService`" to "goes in the module that uses it, through `YtDlp`", and `domain.md` gets the context map. INFRA-3 `app-database` creates the first module database following the data rules above.
