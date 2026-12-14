# Domain

## Contexts

| Context | Responsibility | Code today |
|---|---|---|
| **Discovery** (current focus) | find videos on YouTube and inspect what can be downloaded | `Modules/Discovery/`: `SearchController` (`api/Search`), `SearchService` (searches and manifests through `yt-dlp`), the `*Command` builders and `*ResultParser`s, `PastedUrl`, `ManifestMapper`; contract `IVideoManifests`, `AvYtManifest`, `ManifestFormat`, `VideoLink` |
| **Acquisition** | turn a chosen format selection into files | `Modules/Acquisition/`: `ImportController` (`api/StreamStorage/Import`), `StreamDownloadQueue`, `StreamDownloadBackgroundService`, `DownloadService` (output layout); contract `InfoFiles`, `FolderKind` |
| **Storage** | list, play and delete the stored files, empty folders, disk space (was called Library; a user's own library, M7, is another context and goes to Profiles or Accounts, decided with M7) | `Modules/Storage/`: `StorageController` (`api/StreamStorage` files, stream, delete, empty folders, space), `LibraryPath`, `LibraryDelete`, `EmptyFolders` |
| **Accounts** (M3) | users, logins, auth modes, roles | `Modules/Accounts/`: auth mode, `none` scheme, `ICurrentUser`, `Account/me`; `local` mode: `AccountsDbContext` (`accounts_*`), `OwnerSeed`, `LocalSignIn`, session cookie checked per request (`SessionCheck`), `Account/signin`, `signout` and `signup` (`SignUpMode`); the family's users: `UserRules`, `UserAdmin`, `Users` |
| **Profiles** (M4) | profiles and their themes; the install's themes (UI-5) | `Modules/Profiles/`: `ProfileName`, `UserProfiles` (rules), `ProfileStore`, `ProfilesController` (`api/Profiles`), table `profiles_profile`; frontend `ProfileList` (the shared list), the profile dropdown in `AppComponent`, `ProfilesComponent` (`/profiles`) |

`yt-dlp` and `ffmpeg` are external systems behind the first three. Each context becomes a module of the backend, owns its tables and refers to others by id only ([decision 006](decisions/006-modular-monolith.md)); 

### Context map

Who uses whom in the backend (INFRA-2). A module uses another only through its contract, `UtubeRest.<Module>.Contracts` (R73); `ArchitectureTests` check it.

| Module | Owns | Uses |
|---|---|---|
| Discovery | search, pasted links, manifests; later the search history (USER-2) | `YtDlp` |
| Acquisition | download queue, background download, info files, output layout | `YtDlp`, `Host` (`StorageOptions`); Discovery's `IVideoManifests`, `VideoLink`, `ManifestFormat` |
| Storage | listing, playing, deleting stored files, empty folders, disk space | `Host` (`StorageOptions`); Acquisition's `InfoFiles`, `FolderKind` |
| Accounts | users, logins, auth modes, roles; tables `accounts_*` | `Host` (`AppDatabase`) |
| Profiles | profiles; table `profiles_profile` | `Host` (`AppDatabase`); Accounts' `ICurrentUser` |
| `YtDlp` (shared) | running `yt-dlp`: `OsService` (the only place a process starts, R74), `YtDlpArgs` (arguments, `ShellQuote`), `YtDlpOptions` | nothing of a module (R75) |
| `Host` (shared) | `Program`, `AppSettings`, `ConfigFolder`, `CorsOrigins`, `StorageOptions`, `AppDatabase`, `BrowserCookie` | each module's setup (`AddDiscovery`, `AddAcquisition`, `AddAccounts`, `AddProfiles`) |

A user's own library and personal folders (M7) are not Storage: they go to Profiles or Accounts, decided with M7 (access rights).

## Language

| Word | Meaning | Not |
|---|---|---|
| Search query | phrase plus filters and order that we ask for | the `yt-dlp` command line |
| Search result | one hit: video, playlist or channel | a manifest |
| Search page | a page that searches one kind of search result: video search (`/video-search`), playlist search (`/playlist-search`), channel search (`/channel-search`) ([decision 001](decisions/001-search-pages.md)) | |
| Playlist | a YouTube list of videos, known by its id (letters, digits, `-`, `_`; `RD...` ids are YouTube Music mixes); a playlist search result shows title, channel (may be missing) and thumbnail, no video count | |
| Channel | a YouTube channel, known by its id (`UC` and 22 letters, digits, `-`, `_`); a channel search result shows avatar, name, handle (`@name`, may be missing), follower count (may be missing), verified mark and short description | a `@handle` or channel URL |
| Channel panel | the right side box of the channel search page: the videos of the opened channel's videos tab (no Shorts, live or playlists), or of its channel search in a video list, with its own count and status; opening another channel replaces it | |
| Channel tab | the part of a channel a pasted link points at: `videos`, `shorts`, `streams` and `search` list videos; a bare channel link and `featured` mean `videos` | the channel panel, which lists the videos tab or a channel search only |
| Channel search phrase | the phrase typed in the channel panel; YouTube's own channel search answers it (`/channel/<id>/search?query=`); empty means the videos tab | a search query on the channel search page |
| Playlist panel | the right side box of the playlist search page: the videos of the opened playlist in a video list, with its own count and status; opening another playlist replaces it | |
| Video list | the sortable list of videos (`VideoList`, drawn by `VideoListComponent`), shared by video search and the playlist and channel panel; owns the sort order, results are added one by one | the results of one search |
| Pasted link | a YouTube address pasted on the Paste URL page; the backend takes it apart into a search phrase (with YouTube's `sp=` filters), a playlist id, or a channel (id, handle, `/c/` or `/user/` name, with a channel tab or a channel search phrase) and lists the videos it points to, or into a video id (11 letters, digits, `-`, `_`) and opens that video | a URL sent to `yt-dlp` |
| Search session | the state of the last search on one search page (one per page; the playlist one includes its panel): search query, video list, received count, status, running or not; kept while the app is open, replaced by a new search, dropped by a reload | search history |
| Source filter | filter YouTube applies (`sp=`): upload period, length (short, medium, long), feature, type | |
| Source order | order YouTube applies: relevance or view count (rough) | Sort order |
| Local filter | filter we apply to received results: duration range, minimum views, title (text, or `/regex/`) | |
| Sort order | order of the received results in the browser: relevance, views, date, duration, title | the `sp=` order YouTube applies |
| Filter summary | short words for each source and local filter that is set, shown on the folded filters panel (`filter-summary.ts`) | the query string |
| Approximate date | upload date derived from "2 years ago" | an exact upload date |
| Live status | live now, upcoming, was live, or none | |
| Search failure | why a search ended before `yt-dlp` finished normally: kind (`cookies`, `outdated`, `timeout`, `rejected`, `failed`) and a message for the user | a search with no results; a search the user stopped |
| Manifest | all details and formats of one video | |
| Format | one downloadable audio or video stream | |
| Selection | at most one video and one audio format of one video; on the format picker a format is picked by clicking its row, picking it again clears it | |
| Download job | a queued selection with a state | |
| Library item | a downloaded media file in the download volume | the info files |
| Video folder | `<downloads>/<video id>/`, holding `audio`, `video`, `merge` and the info files | the older `Title-[id]` folders |
| Info files | `description.md` (title and description) and `manifest.json` (raw `yt-dlp` output) in the video folder | library items |
| Empty folder | a folder under the downloads folder with no file anywhere below it (only empty folders or nothing); the downloads folder itself is never one | a video folder holding only its info files |
| Disk space | total and free bytes of the filesystem holding the downloads folder | the size of the downloaded files |
| Folder kind | `audio`, `video` or `merge`: the folder two levels above a file in a video folder (`<videoId>/<kind>/<quality>/<file>`), also in the older `Title-[id]` folders; other files have none | the MIME type |
| File type | the folder kind and the MIME type from the extension, separated by a space (`audio video/webm`); only the MIME type when there is no folder kind | the extension |
| Library view | the sort and filters (file type, size band, From / To dates) of Downloaded files, kept by a root session service until a reload | the files on disk |
| API address | the base URL the browser uses for every API call and stream (`.../api`), e.g. `https://localhost:7101/api`, later `/api` | the compose service name |
| Frontend config | `config.json` served next to the frontend and read once at start; holds the API address | Angular `environment` files |
| Settings file | `.env` next to `docker-compose.yml`, committed with the defaults of `.env.example`, no secrets; every value has a default, so the app also starts without it | `appsettings.json` |
| Host folder | a folder on the Docker host mounted at a fixed container path: downloads (`/home/app/downloads`), cookies (`/home/app/cookies`), config (`/home/app/config`), data (`/home/app/data`); `.env` chooses only the host side | the container path |
| Config folder | host folder holding `appsettings.json` for API settings without an `.env` line (CORS list, timeouts) | the settings file |
| Folder owner | user and group (`PUID`, `PGID`) owning the host folders and running the API | the image's `app` user |
| App database | the SQLite file `udownload.db` in the data folder; every module keeps its tables there, named with the module's prefix (`profiles_`, `accounts_`, ...), and only that module writes them | the `yt-dlp` cache, also in the data folder |
| Module migration | a schema change of one module, kept in the module's `Migrations` folder and recorded in the module's own history table (`<prefix>_migrations`); every module's migrations are applied on start | a shared `__EFMigrationsHistory` |
| Proxy | the nginx in the frontend container: serves the page and forwards `<base path>/api` to the API, so the browser sees one origin | a separate gateway service |
| Base path | the path prefix the app is served under (`BASE_PATH`); empty means the root | the API address |
| Server certificate | `tls/server.crt` and `tls/server.key` in the config folder; self-signed unless the user puts their own there | the Visual Studio dev certificate |
| Screen size | `phone` (< 600 px), `tablet` (600-1023 px) or `desktop` (>= 1024 px), from the `ScreenSize` service; CSS uses the same numbers. Phone gets the menu button instead of inline links | the device type |
| User | a person in our data (`app_user`): id, name, role `admin` or `user` (a member is a user with the role `user`); has one or more profiles and survives a change of auth mode ([decision 005](decisions/005-users-profiles.md)). One account is one user: "account" is the word on the sign-in side (Identity in `local`, the provider in `oidc`), "user" the word in our data | a profile; the `sub` claim (that is a login key) |
| Login | `(provider, key)` pointing to a user: `local`/Identity id, `oidc`/`sub` (`none` mode has none); at most one per provider; changing the mode adds a login and keeps the old ones | the user, the account |
| Session cookie | the `HttpOnly` cookie the API sets at sign-in in `local` mode, `SameSite=None; Secure` over https (the dev frontend on its own origin, as the profile cookie), `SameSite=Lax` over http (behind the proxy, same origin); carries `app_user_id`, the role and the account's security stamp; checked on every request against the stored user: a disabled user or a password reset ends it, the stored role wins (R58-R60) | the profile cookie; a token the browser reads |
| Disabled user | a user an admin has switched off (`enabled` false on `accounts_user`, in every mode): cannot sign in (told so only with the right password, R70), their sessions end at the next request; enabling them lets them back in | a locked account (R53, ends by itself after 5 minutes) |
| Owner | the admin with the fixed id `OwnerUser.Id`: in `none` mode only in code (no user row), in `local` the admin from `.env` created with that id on first start, in `oidc` the first sign-in matching `ADMIN_EMAIL`; `none`-mode profiles stay theirs. Cannot be deleted, disabled or lose admin | a separate role (an admin that is protected) |
| Auth mode | `none`, `local` or `oidc`, from `AUTH_MODE` in `.env` (`Auth:Mode`); missing or blank is `none`, case and surrounding spaces do not matter ([decision 003](decisions/003-accounts.md)) | a role |
| Current user | who a request is as the code sees it: our user id (`app_user_id` claim) and whether they are admin, read by `ICurrentUser` the same way in every mode | the login key, the current profile |
| Sign-in page | `/sign-in`, the frontend page where a user signs in with e-mail and password in `local` mode; carries the return address (`returnUrl`), the app page opened after signing in; `/sign-in/` is the same page (`isSignInPath`); a sign-in counts once `Account/me` answers, so a browser that refused the session cookie is told so; when the sign-up setting allows, the same page offers "Create an account" | the API's `Account/signin` |
| Sign-up | a person creating their own account on the sign-in page in `local` mode (name, e-mail, password); always a member; allowed by the sign-up setting (R67, R68, R70, R71; AUTH-10) | an admin creating a user on the Users page |
| Module contract | the types of a backend module that other modules may use, in its `UtubeRest.<Module>.Contracts` namespace (e.g. Discovery's manifest reader, Acquisition's download layout); everything else in a module is its own (R73; INFRA-2) | a public C# type (in one assembly every type can be public) |
| Sign-up setting | `LOCAL_SIGNUP` in `.env` (`Auth:SignUp`): `off`, `approval` (default; the new user is a waiting sign-up until an admin approves them) or `open` (signed in at once; trusted networks only) | the auth mode |
| Waiting sign-up | a user created by a sign-up under `approval` and never enabled since: not enabled, like a disabled user, but waiting for an admin's approval rather than switched off by one (R69; USER-9) | a disabled user |
| Profile | one of a user's sets of settings and data (many per user, one user per profile): name, theme, profile defaults, media library, search history; picked per browser, in every mode | a user, an account |
| Current profile | the profile a browser is using now, picked in the top-right profile dropdown and kept in a cookie; always one of the current user's profiles, otherwise that user's first profile | the first profile |
| Profile cookie | `udownload_profile`, set by the API when the user switches profile: one profile id, HttpOnly, kept a year, per browser. A hint, never a permission: checked against the current user's profiles on every request | a login cookie, a setting |
| Profile dropdown | the button in the top bar right of the user's name, showing the current profile's name (on a phone its initial); its menu shows the current profile ticked and "Manage profiles" (`/profiles`) | the page menu on a phone |
| Profile defaults | what a profile's search pages and format picker start with: download kind, maximum height, container, sort order and source filters; named fields, never `yt-dlp` arguments | the install-wide `yt-dlp` settings (`YtDlp` section, `.env`) |
| Theme | a colour look of the whole app: a name and two seed colours, primary and tertiary, from which its dark and light variants are generated (R76; UI-5) | the dark/light switch; fonts or layout |
| Built-in theme | one of the themes the app ships: Azure, Green, Rose, Violet, Orange; can be disabled, never deleted | an own theme |
| Own theme | a theme an admin added from two colours; can be deleted unless it is the default | a built-in theme |
| Default theme | the theme a browser without a pick shows: the admin's stored choice, otherwise the theme setting's, otherwise Azure; always enabled (R77, R78) | the theme a browser picked |
| Theme setting | `DEFAULT_THEME` in `.env` (`Themes:Default`): a theme's name, the default until an admin stores one | the stored default |
| Profile theme | the theme a profile chose (`theme_id` on `profiles_profile`; none follows the default theme), set from the top bar for the current profile or on `/profiles`; applies while it names an enabled theme, otherwise the default theme; disabling a theme keeps the choice (R80-R82; UI-7) | the dark/light switch (per browser); the default theme |

## Rules

| id | Rule | Enforced in | Tested |
|---|---|---|---|
| R1 | A selection has at least one format, at most one audio and one video | `ImportController`; in the browser `FormatSelection` | client only (`format-selection.spec.ts`) |
| R2 | A library path never leaves the download root | `LibraryPath.Resolve` (`StorageController` stream and delete) | yes (`LibraryPathTests`) |
| R3 | Only formats that can really be downloaded are offered | `ManifestCommand.Build` (JS runtime), `ManifestMapper.Map` | yes (`ManifestCommandTests`, `ManifestMapperTests`) |
| R4 | User text reaches the shell only quoted | `YtDlpArgs.ShellQuote` | partly (`SearchCommandTests`: search phrase) |
| R5 | An approximate date is always marked as approximate | `SearchResultParser.Parse`, `~` in `VideoListComponent` | yes (`SearchResultParserTests`) |
| R6 | A search result always has an id and a title; a `yt-dlp` line without them is dropped | `SearchResultParser.Parse`, `PlaylistResultParser.Parse`, `ChannelResultParser.Parse` | yes (`SearchResultParserTests`, `PlaylistResultParserTests`, `ChannelResultParserTests`) |
| R7 | One search lists a video once; a playlist search a playlist once, a channel search a channel once, a playlist or channel panel a video once | `SearchResults.Accept`, `TabResults.Accept` (playlist and channel results) | yes (`SearchResultsTests`, `PlaylistResultsTests`, `ChannelResultsTests`) |
| R8 | An unknown duration or view count never passes a local filter on that value | `SearchFilter.Matches` | yes (`SearchFilterTests`) |
| R9 | A source filter or order always asks for videos only | `SourceFilter.Create` | yes (`SourceFilterTests`) |
| R10 | A length filter never lists a result with unknown duration | `SearchResults.Accept` (for a pasted link, `PastedUrl.Results`) | yes (`SearchResultsTests`, `PastedUrlTests`) |
| R11 | Live is not combined with a length or a local duration filter | `SourceFilter.Create`, `SourceFilter.CheckAgainst`, `VideoSearchComponent` | server only (`SourceFilterTests`) |
| R12 | A search that did not end normally never ends as done: it ends with a search failure; results received before it stay | `SearchFailure.From`, `SearchController.Stream`, `VideoSearchComponent` | yes (`SearchFailureTests`); stream and UI by hand |
| R13 | A search stopped by the user is not a search failure | `OsService.RunUnixCommandStreamingAsync` (a cancel by the caller is thrown, not a timeout) | by hand |
| R14 | Leaving a search page neither stops nor clears its search session; only Stop, a new search or a reload ends it | `VideoSearchSession`, `PlaylistSearchSession`, `ChannelSearchSession`, `PasteUrlSession` (root services; the pages never close their streams) | yes (`video-search.component.spec.ts`, `playlist-search.component.spec.ts`, `channel-search.component.spec.ts`, `paste-url.component.spec.ts`) |
| R15 | The browser sends a playlist id, never a URL; an id that is not letters, digits, `-` or `_` is rejected before `yt-dlp` runs | `PlaylistCommand.CheckId` (controller and command); the browser sends only `id` | yes (`PlaylistCommandTests`) |
| R16 | A playlist search asks YouTube for playlists only, a channel search for channels only; neither takes a source filter, duration or views filter | `SearchKind.CheckAgainst`, `SearchCommand.BuildPlaylistSearch`, `SearchCommand.BuildChannelSearch`; the playlist and channel pages have no such fields | yes (`SearchKindTests`, `SearchCommandTests`) |
| R17 | The browser sends a channel id, never a URL or handle; an id that is not `UC` plus 22 letters, digits, `-` or `_` is rejected before `yt-dlp` runs | `ChannelCommand.CheckId` (controller and command); the browser sends only `id` | yes (`ChannelCommandTests`) |
| R18 | A channel search phrase is sent only with a valid channel id; a blank phrase lists the videos tab, never an empty search | `ChannelCommand.Build`; in the browser `UtubeApiService.getChannelVideosStreamUrl` | yes (`ChannelCommandTests`, `channel-search.component.spec.ts`) |
| R19 | A pasted link reaches `yt-dlp` only as a URL rebuilt from its checked parts (phrase, `sp`, playlist id, channel id, handle or name with its tab; a video id lists nothing); a handle or name is letters of any script, marks, digits, `_`, `-`, `.`, `·`, with at least one letter or digit, at most 100, and is URL-encoded again; its host must be `youtube.com`, `www.youtube.com`, `m.youtube.com` or, for a video link, `youtu.be` (no user info, no port); anything else, or a form not supported yet, is rejected before `yt-dlp` runs | `PastedUrl.Parse`; the browser sends the link only to `Search/url/stream` | yes (`PastedUrlTests`) |
| R20 | A video asked for by id or link reaches `yt-dlp` only as the watch URL rebuilt from its checked id (11 letters, digits, `-`, `_`); a link must be on `youtube.com`, `www.`, `m.`, `music.youtube.com` or `youtu.be` (no user info, no port) | `VideoLink.WatchUrl` (`SearchService`, `DownloadService`), `VideoLink.ParseId` (`Import`) | yes (`VideoLinkTests`); controller answers by hand |
| R21 | `yt-dlp` gets the chance to save its cookies: a listing that ends by itself is never stopped at the count, and a stop interrupts it before killing it | `PastedUrl.Results`, `ChannelCommand.Results`, `OsService.RunUnixCommandStreamingAsync` | which listings are stopped (`PastedUrlTests`); the interrupt by hand |
| R22 | The frontend takes the API address only from the frontend config; when the file is missing, unreadable or has no address it uses `/api`; a trailing `/` is dropped | `AppConfig` (`app-config.ts`) | yes (`app-config.spec.ts`) |
| R23 | A default config file is written only when it is missing; an existing one is never changed | `ConfigFolder.EnsureDefaults` | yes (`ConfigFolderTests`) |
| R24 | A setting is taken from, in this order: environment (`.env`), the config folder's `appsettings.json`, the shipped `appsettings.json` | `AppSettings.AddConfigFolder`; `.env` reaches the API through `env_file` only when set | yes (`AppSettingsTests`); compose by hand |
| R25 | The API reads and writes downloads only under the downloads folder from `Storage:DownloadsPath`, never from literals | `StorageOptions`, `DownloadService`, `StorageController` | yes (`StorageOptionsTests`) |
| R26 | The browser reaches the API only through the proxy at `<base path>/api`; a plain `docker compose up` publishes no API port | `docker-compose.yml`, `docker/nginx.conf.template` | by hand |
| R27 | A server certificate is generated only when both files are missing; existing files are never changed | `docker/40-udownload.sh` | by hand |
| R28 | The base path is written with one leading and no trailing `/`, whatever form was typed | `docker/40-udownload.sh` | by hand |
| R29 | Every setting a user can change in `.env` (compose variables and `YtDlp__*`) has an explained line in `.env.example` | `.env.example` | `EnvExampleTests` |
| R30 | Deleting removes exactly one library item, never a folder; the user confirms first | `LibraryDelete`, `DownloadsListComponent` | yes (`LibraryDeleteTests`, `downloads-list.component.spec.ts`) |
| R31 | Disk space is read for the downloads folder's filesystem; used is total minus free | `StorageController` space, `AppComponent` | partly (`DiskSpaceEndpointTests`, `app.component.spec.ts`); the real drive by hand |
| R32 | The video folder name is the video id, unchanged | `DownloadService.VideoFolder` | yes (`OutputLocationTests`) |
| R33 | A successful download writes both info files, replacing older ones; `manifest.json` is the `yt-dlp` output unchanged | `InfoFiles`, `DownloadService` | partly (`InfoFilesTests`); after a download by hand |
| R34 | Info files are never listed as library items | `InfoFiles.IsInfoFile`, `StorageController` files | yes (`LibraryListingTests`) |
| R35 | Different formats never share a quality folder: it ends with the format id | `DownloadService.OutputLocation` | yes (`OutputLocationTests`) |
| R36 | On a phone the playlist and channel pages show the list or the opened panel, never both; Back returns to the list | `PlaylistSearchComponent`, `ChannelSearchComponent` (`listShown`, `panelShown`) | yes (`playlist-search` / `channel-search` specs) |
| R37 | The folder kind is read only from the place `<folder>/<kind>/<quality>/<file>`; anywhere else a file has none | `FolderKind.FromPath`, `StorageController` files | yes (`FolderKindTests`, `LibraryListingTests`) |
| R38 | A date filter takes whole days in the browser's local time, both ends included; a From after To lists nothing and says so | `LibraryView` (`library-view.ts`), `DownloadsListComponent` | yes (`library-view.spec.ts`, `downloads-list.component.spec.ts`) |
| R39 | Cleaning removes only empty folders, never a file, never the downloads folder, and never follows a link out of it; the user confirms first | `EmptyFolders`, `DownloadsListComponent` | yes (`EmptyFoldersTests`, `EmptyFoldersEndpointTests`, `remove-empty-folders.spec.ts`) |
| R40 | The API starts only with a known auth mode it supports: `none`; `local` only with `ADMIN_EMAIL` and an `ADMIN_PASSWORD` of at least 8 characters (otherwise a message naming the setting); `oidc` stops it with a message naming the slice that brings it, anything else with a message listing the three modes | `AuthModeSetting.Read` (`AddAccounts`) | yes (`AuthModeTests`, `AuthModeStartupTests`) |
| R41 | Every endpoint requires a signed-in user; a request without one gets 401, never a redirect. In `none` mode every request is the Owner | fallback policy in `AddAccounts`, `NoneAuthHandler`, the session cookie's 401 | yes (`FallbackPolicyTests`, `AccountEndpointTests`, `LocalModeTests`) |
| R42 | Every table of the app database starts with the prefix of the module that owns it, its migration history included | `AppDatabase.AddModuleDatabase` (history table), each module's table names | yes (`AppDatabaseTests`) |
| R43 | The API starts only with an app database it can open and bring up to date; otherwise it stops with a message naming the file | `AppDatabase.Migrate` (`AppDatabaseStartup`) | yes (`AppDatabaseStartupTests`) |
| R44 | A profile name is 1 to 40 characters (as the user sees them) after trimming spaces and composing accents (Unicode FormC), and unique among the user's profiles ignoring case | `ProfileName`, `UserProfiles` | yes (`ProfileNameTests`, `UserProfilesTests`) |
| R45 | A user always has at least one profile: reading a user's profiles when they have none creates "Default", once; the last profile cannot be deleted | `UserProfiles`, `ProfileStore` (each write reads and saves in one transaction; unique index on user and name key) | yes (`UserProfilesTests`, `ProfilesEndpointTests`) |
| R46 | A user sees and changes only their own profiles; another user's profile answers 404, as if it did not exist | `ProfileStore` (reads only `ICurrentUser.UserId`'s profiles) | yes (`ProfilesEndpointTests`) |
| R47 | The current profile is the one the profile cookie names when it is one of the current user's profiles; otherwise (no cookie, garbage, a deleted profile, another user's) the user's oldest; deleting the current profile makes the oldest current | `UserProfiles.Current`, `ProfileCookie`, `ProfilesController` | yes (`UserProfilesTests`, `ProfilesEndpointTests`) |
| R48 | A profile is deleted only after the user confirms; the user's only profile offers no Delete (R45) | `ProfilesComponent` | yes (`profiles.component.spec.ts`) |
| R49 | The profiles shown in the top bar and on `/profiles` are the API's: after every change, and every refused one, the list is read again, so the current profile shown follows R47 | `ProfileList` | yes (`profiles.component.spec.ts`, `app.component.spec.ts`) |
| R50 | The profile cookie is set only when switching to one of the user's own profiles (R46); an unknown profile or another user's answers 404 and sets nothing | `ProfilesController` (`PUT current`), `ProfileCookie` | yes (`ProfilesEndpointTests`) |
| R51 | The auth mode is `Auth:Mode` when set, otherwise the `AUTH_MODE` environment variable (plain `docker run`); the owner's e-mail and password likewise `Auth:AdminEmail` / `Auth:AdminPassword`, otherwise `ADMIN_EMAIL` / `ADMIN_PASSWORD` | `AuthModeSetting`, `AuthSettings` | yes (`AuthModeTests`) |
| R52 | In `local` mode every start makes sure the owner exists: the user with `OwnerUser.Id` and the role `admin`, an account with `ADMIN_EMAIL` and `ADMIN_PASSWORD`, and the login `(local, <account id>)`; a changed e-mail or password in `.env` replaces the stored one; nothing else is created or changed, except that a sign-up waiting for approval holding `ADMIN_EMAIL` is removed (R69) | `OwnerSeed` | yes (`OwnerSeedTests`) |
| R53 | Signing in takes an e-mail (case ignored) and a password; every failure answers 401 with the same message; after 5 failures in a row the account is locked for 5 minutes, also for the right password | `LocalSignIn`, `AccountController` (`signin`), Identity lockout | yes (`SignInEndpointTests`) |
| R54 | The `none` scheme exists only in `none` mode; in `local` only the session cookie signs a request in | `AddAccounts` | yes (`LocalModeTests`) |
| R55 | Signing out removes the session cookie; signing in, out and up, and reading the sign-up setting, are the only endpoints open without a session | `AccountController` (`signin`, `signout`, `signup`) | yes (`SignInEndpointTests`, `SignUpEndpointTests`, `LocalModeTests`) |
| R56 | `/api/Users` exists only in `local` mode (404 otherwise) and only for admins: a member gets 403, no session 401 | `UsersController` | yes (`UsersAccessTests`) |
| R57 | Creating a user takes a name (1-100 characters after trimming, also in UTF-16), an e-mail (unique, case ignored, no spaces), a password of at least 8 characters and a role `admin` or `user`; the user, an account and the login `(local, <account id>)` are added in one transaction. A taken e-mail is 409, another invalid field 400 naming it; nothing is created | `UserRules`, `UserAdmin` | yes (`UsersEndpointTests`, `CreateUserTests`) |
| R58 | A disabled user cannot sign in (403 with the right password, R70; otherwise R53's 401) and their sessions end at their next request; enabling lets them sign in again, a session from before stays ended | `LocalSignIn`, `SessionCheck`, `UserAdmin` | yes (`DisableUserTests`, `SignInEndpointTests`) |
| R59 | Resetting a user's password ends their sessions and clears a lockout; the new password follows R57 | `UserAdmin`, `SessionCheck` | yes (`ResetPasswordTests`) |
| R60 | A role change applies from the user's next request, without signing in again | `SessionCheck` | yes (`UserRoleTests`) |
| R61 | The owner cannot be disabled, lose `admin` or get a password from the app: 409, nothing changes; an `ADMIN_EMAIL` another user has stops the start with a message, unless that user is a waiting sign-up (R69) | `UserAdmin`, `OwnerSeed` | yes (`OwnerProtectionTests`, `OwnerSeedTests`) |
| R62 | An API call answered 401 (except `Account/signin`, and while on the sign-in page) sends the browser to the sign-in page with the page it was on as the return address | `unauthorizedInterceptor`, `isSignInPath` | yes (`unauthorized.interceptor.spec.ts`) |
| R63 | The return address is only a path inside the app: one leading `/`, not `//`, not the sign-in page; anything else returns to Home | `safeReturnUrl`, `isSignInPath` | yes (`sign-in-return.spec.ts`, `sign-in.component.spec.ts`) |
| R64 | Signing in or out loads the app afresh, so nothing of the previous user stays on screen | `SignInComponent`, `AppComponent` | yes (`sign-in.component.spec.ts`, `app.component.spec.ts`) |
| R65 | The Users link shows only for an admin in `local` mode; the Users page offers no change the API refuses for the owner (Disable, Remove admin, Reset password), and on the admin's own row neither Disable nor Remove admin | `AppComponent`, `UsersComponent` | yes (`app.component.spec`, `users.component.spec`) |
| R66 | On the Users page Disable and Remove admin ask for confirmation first; Enable, Make admin and Reset password go through directly; after every change, done or refused, the list is read again | `UsersComponent` | yes (`users.component.spec`) |
| R67 | `LOCAL_SIGNUP` is `off`, `approval` or `open`; missing or blank is `approval`; case and surrounding spaces do not matter; anything else stops the start with a message; read only in `local` mode | `AuthSettings` | yes (`SignUpSettingTests`) |
| R68 | A sign-up follows R57 for name, e-mail and password, is always a `user` (a sent role is ignored) and is refused (403) when the setting is `off`; `approval` creates the user disabled with no session, `open` enabled and signed in | `AccountController` (`signup`), `UserAdmin` | yes (`SignUpEndpointTests`, `SignUpTests`) |
| R69 | A sign-up under `approval` creates the user waiting; enabling ends waiting for good, disabling never starts it, an admin's create is never waiting; the user list shows it; signing in with the right password to a waiting account answers 403 "Your account is waiting for an admin's approval." (refines R70); an `ADMIN_EMAIL` held only by a waiting sign-up is taken by the owner's start, which removes that user (refines R52, R61) | `AppUser`, `UserAdmin`, `LocalSignIn`, `OwnerSeed`, `UsersComponent` (USER-9) | yes (`SignUpApprovalTests`, `SignInEndpointTests`, `OwnerSeedTests`, `users.component.spec`, `sign-in.component.spec`) |
| R70 | Signing in with the right password to a disabled account answers 403 "This account is not enabled. Ask an admin." (a waiting sign-up its own message, R69); every other failure stays R53's 401, a locked account too (refines R58) | `LocalSignIn`, `AccountController` (`signin`) | yes (`SignInEndpointTests`, `DisableUserTests`) |
| R71 | The sign-in page offers sign-up only when `Account/signup` answers `approval` or `open` | `SignInComponent` | yes (`sign-in.component.spec`) |
| R72 | Every backend type lives in a module (`UtubeRest.Discovery`, `.Acquisition`, `.Storage`, `.Accounts`, `.Profiles`) or in a shared part (`UtubeRest.YtDlp`, `UtubeRest.Host`) | namespaces (INFRA-2) | yes (`ArchitectureTests`) |
| R73 | A module uses another module only through that module's contract (`UtubeRest.<Module>.Contracts`) | module contracts (INFRA-2) | yes (`ArchitectureTests`) |
| R74 | Only `YtDlp` starts processes | `OsService` (INFRA-2) | yes (`ArchitectureTests`) |
| R75 | `YtDlp` depends on no module; `Host` only wires the modules up and holds no module rule | `YtDlp`, `Host` (INFRA-2) | `YtDlp` part yes (`ArchitectureTests`); `Host` by review |
| R76 | A theme is a name and two seed colours, primary and tertiary (`#rrggbb`). Built-in: Azure, Green, Rose, Violet, Orange, never deleted. An own theme's name is 1 to 40 characters after trimming (as R44) and unique among all themes ignoring case | `ThemeName`, `SeedColour`, `ThemeCatalogue`; unique index `ix_profiles_theme_name` | yes (`ThemesEndpointTests`) |
| R77 | The default theme is always enabled: disabling or deleting it, and making a disabled theme the default, are refused (409) | `ThemeCatalogue`; `ThemesComponent` offers no Disable or Delete on the default | yes (`ThemesEndpointTests`, `themes.component.spec.ts`) |
| R78 | The default theme is the admin's stored choice; without one, the theme the theme setting names (case ignored); otherwise Azure, with a warning when the setting names no enabled theme | `ThemeCatalogue`, `ThemeSetting` | yes (`DefaultThemeTests`, `ThemesEndpointTests`) |
| R79 | Every user reads the themes; only an admin changes them (403 otherwise), in every mode | `ThemesController` (`ICurrentUser.IsAdmin`); the menu entry "Themes" only for admins | yes (`ThemesEndpointTests`, `app.component.spec.ts`) |
| R80 | The current profile's theme applies while it names an enabled theme, otherwise the default theme; the dark/light switch stays separate and per browser (UI-7; was a per-browser pick in UI-5) | `shownTheme` (`theme.ts`), `ColourThemes` (from `ProfileList.current`) | yes (`theme.spec.ts`, `app.component.spec.ts`, `profiles.component.spec.ts`) |
| R81 | A profile's theme is set only on one of the user's own profiles (404 otherwise, R46) and only to an enabled theme (unknown 400, disabled 409); none clears it; nothing changes on a refusal | `UserProfiles.SetTheme`, `ProfileStore.SetThemeAsync` (one transaction with the themes), `ProfilesController` (`PUT {id}/theme`) | yes (`ProfileThemeTests`) |
| R82 | A theme a browser picked before UI-7 (`colourTheme` in `localStorage`) is saved once onto the current profile when that profile has no theme and the pick names an enabled theme; either way the browser forgets the pick | `ColourThemes` | yes (`colour-themes.spec.ts`) |
