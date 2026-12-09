# USER-3: profiles

Status: done
Roadmap: M4, USER-3 `profiles` (split on 2026-12-09: the API here, the top-right dropdown and the `/profiles` page in USER-7 `profiles-page`)

## Goal

The user can list, create, rename and delete their profiles through `/api/Profiles` (Swagger today, the UI in USER-7), always has at least one ("Default"), and sees which one is current.

## Out of scope

- Any screen: the top-right dropdown, "Manage profiles" and `/profiles` are USER-7 `profiles-page`.
- Picking another profile, the cookie and the per-request check: USER-5 `profile-switch`. Until then the current profile is the oldest.
- A theme column (UI-7), profile defaults (USER-6), handing a profile to another user (USER-4).
- The `ProfileDeleted` event of decision 006: no other module keeps profile data yet (Library folders M7, search history USER-2 add it with their first listener).
- Users and logins (`local` mode, AUTH-2); PostgreSQL (AUTH-9). Profiles carry a user id only, no foreign key (decision 006).
- Ordering profiles by hand.

## Domain

From `domain.md`: **Profile**, **Current profile** (otherwise the user's first profile), **Current user** (`ICurrentUser.UserId`), **Owner** (`OwnerUser.Id` in `none` mode), **App database** (table `profiles_profile`, R42).

New rules in `domain.md`:

- R44: a profile name is 1 to 40 characters after trimming spaces, and unique among the user's profiles ignoring case.
- R45: a user always has at least one profile: reading a user's profiles when they have none creates "Default", once; the last profile cannot be deleted.
- R46: a user sees and changes only their own profiles; another user's profile answers 404, as if it did not exist.
- R47: until USER-5, the current profile is the user's oldest profile; deleting it makes the next oldest current.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | the names `" Kids "`, a 40-character name; `""`, `"   "`, null, a 41-character name | reading them as a profile name | `Kids` and the 40-character name are accepted; the others are refused with "A profile name has 1 to 40 characters" (R44) | `ProfileNameTests` | [x] |
| 2 | profiles `Default`, `Kids` | adding `kids`, then `Music` | `kids` is refused with "There is already a profile named Kids"; `Music` is added last (R44) | `UserProfilesTests.Add_*` | [x] |
| 3 | profiles `Default`, `Kids` | renaming `Kids` to `default`, then to `KIDS` | `default` is refused (another profile's name); `KIDS` is accepted (its own name in another case) (R44) | `UserProfilesTests.Rename_*` | [x] |
| 4 | profiles `Default` (oldest), `Kids`; then only `Kids` | deleting `Default`, then `Kids` | `Default` goes and `Kids` becomes current (R47); deleting `Kids` is refused with "The last profile cannot be deleted" (R45) | `UserProfilesTests.Remove_*` | [x] |
| 5 | an empty app database, `none` mode | `GET /api/Profiles` twice | both answer the same single profile `Default`, `current: true`; its row in `profiles_profile` carries `OwnerUser.Id` (R45) | `ProfilesEndpointTests.FirstRead_CreatesDefault` | [x] |
| 6 | an empty app database | 10 `GET /api/Profiles` at once (the top bar and a page load together) | exactly one `Default` exists afterwards: a unique index on user and name keeps the second insert out (R45) | `ProfilesEndpointTests.ConcurrentFirstReads_CreateOneDefault` | [x] |
| 7 | the Owner with `Default` | `POST {name:"Kids"}`, `PUT /{id} {name:"Children"}`, `DELETE /{id}` | `201` with the profile, then `200`, then `204`; `GET` lists `Default`, `Kids`, ... in creation order, each with `id`, `name`, `current` | `ProfilesEndpointTests.CreateRenameDelete` | [x] |
| 8 | the Owner with only `Default`; an unknown id | `POST {name:""}`, `POST {name:"default"}`, `DELETE` of `Default`, `PUT`/`DELETE` of the unknown id | `400` and `400` with the R44 message as `detail`, `409` with the R45 message, `404` | `ProfilesEndpointTests.Refusals` | [x] |
| 9 | a second user (test scheme) with their own profiles, the Owner's `Default` | the second user lists, renames and deletes the Owner's profile by id | the list shows only theirs; `PUT` and `DELETE` answer `404`, the Owner's profile is unchanged (R46) | `ProfilesEndpointTests.OtherUsersProfile_IsNotFound` | [x] |
| 10 | the image built from the Dockerfile | in Swagger: `GET`, `POST`, `PUT`, `DELETE /api/Profiles`, then `docker compose restart utuberest` | the answers of rows 5, 7 and 8; the profiles are still there after the restart; the logs show the `profiles` migration applied once | by hand | [x] |

## Approach

1. `UtubeRest/Modules/Profiles/ProfileName.cs` (new): the R44 value, no EF (example 1).
2. `UtubeRest/Modules/Profiles/UserProfiles.cs` (new): one user's profiles in creation order, with add, rename, remove and current (R44, R45, R47), no EF (examples 2-4).
3. `UtubeRest/Modules/Profiles/Profile.cs` (new): the entity (id, user id, name, name key for the unique index, created at); `ProfilesDbContext.cs`: `DbSet<Profile>`, table `profiles_profile`, unique index on user id + name key; migration `AddProfile` with `dotnet ef` (command in `CLAUDE.md`).
4. `UtubeRest/Modules/Profiles/ProfileStore.cs` (new): reads a user's profiles into `UserProfiles` (creating `Default` when none, tolerating a lost race on the unique index), saves changes (examples 5, 6).
5. `UtubeRest/Modules/Profiles/ProfilesController.cs` (new): `GET/POST api/Profiles`, `PUT/DELETE api/Profiles/{id}` for `ICurrentUser.UserId`; refusals as `Problem` with the message as `detail` (examples 7-9). `ProfilesSetup.cs`: register the store.
6. Tests: `UtubeRest.Tests/Profiles/` (new folder): `ProfileNameTests`, `UserProfilesTests` (plain), `ProfilesEndpointTests` (`TestApp`, a second-user scheme like `FallbackPolicyTests.NobodyHandler`).
7. Docs: `docs/reference.md` (the endpoints), `domain.md` (R44-R47, Profiles "Code today"), `roadmap.md` (USER-7 row).

## Manual check

- [x] `docker compose -f docker-compose.yml -f docker-compose.dev.yml up --build utuberest` (one backend running, lessons; run with the VS `Container (Dockerfile)` profile instead, see Notes), then Swagger at `https://localhost:7101/swagger`.
- [x] `GET /api/Profiles`: one `Default`, `current: true`. Run it again: the same id.
- [x] `POST {"name":"Kids"}` → 201; `POST {"name":"kids"}` → 400 "There is already a profile named Kids"; `PUT` Kids to `Children` → 200.
- [x] `DELETE` `Default` → 204, `Children` now `current`; `DELETE` `Children` → 409.
- [x] `docker compose restart utuberest`, `GET` again: `Children` still there; the logs apply no migration.

## Notes

- Branch: `feat/auth-mode`, kept for this slice too on the user's request (2026-12-09).
- Decisions (user, 2026-12-09): split into API (here) and UI (USER-7); names 1-40 characters, unique per user ignoring case; the current profile is the oldest until USER-5.
- No `yt-dlp` behaviour involved.
- Case-insensitive uniqueness through a stored name key (`ToLowerInvariant`), not SQLite `NOCASE` (ASCII only) and not provider-specific collations, so AUTH-9 can reuse it on PostgreSQL.
- Creation order by a `created_at` UTC `DateTime` with the id as tie-break: EF Core's SQLite provider cannot order by `DateTimeOffset`.
- Error answers follow `SearchController`: `Problem(detail: message, statusCode: ...)`.
- Example 6 really races: with a temporary log line in the lost-race branch of `ProfileStore.ReadAsync`, 9 of the 10 concurrent first reads hit the unique index and read again (2026-12-09).
- `UserProfiles.Add` keeps creation times strictly increasing per user (one tick after the newest when the clock has not moved), so the order never falls back to the random id.
- `dotnet ef` updated the existing model snapshot in place for `AddProfile`: the stray `UtubeRest/UtubeRest/...` folder appears only for a module's first migration (`CLAUDE.md` says so now).
- The image built from the Dockerfile, on a scratch data folder: both migrations applied, `GET` made `Default`, `POST kids` 201, `POST KIDS` 400 "There is already a profile named kids".
- `README.md` unchanged: nothing a user sees yet (USER-7).
- Manual check 2026-12-09 on the Visual Studio `Container (Dockerfile)` profile (DLL built on the host; it applied `AddProfile` to the real `data\udownload.db`, and the next start applied nothing): the calls of checks 2-4 run with `curl` on the user's request, all as expected; `Default` was deleted before the rename. The database now holds only `Children`; after a restart in Visual Studio, Swagger `GET /api/Profiles` still answered `Children` (`6fadaea0-...`, current), confirmed by the user.
- Review at close found two races, fixed test-first: two creates of one name at once answered 500 (the unique index refused the second), and deleting the last two profiles at once removed both (R45). `ProfileStore` now reads and writes in one transaction (`BEGIN IMMEDIATE` on SQLite takes the write lock before the read); tests `ConcurrentCreates_OfOneName_AddItOnce`, `ConcurrentDeletes_OfTheLastTwo_KeepOne` (10 rounds), stable over 5 repeated runs. On PostgreSQL a default transaction does not serialize this way: AUTH-9 must keep it (row lock or serializable).
- Review nits left open: a name of only invisible characters (zero-width space, control characters) passes R44; `UserProfiles.Current` throws on an empty list (never built today); `PUT` with an invalid name on an unknown id answers 400, not 404.
