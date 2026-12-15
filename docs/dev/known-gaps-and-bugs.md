# Known gaps & bugs

What is missing today and defects found in code and not fixed yet. Remove an entry once it is done, fixed, or has a slice in [the roadmap](../../.dev-flow/roadmap.md). Ideas for new features are in [ideas.md](ideas.md).

## Known gaps

- **Delete is open to everyone**: limit it to the admin (FILE-10 `admin-only-files`). Deleting whole folders or several files at once is not built either.
- **Locked or read-only file on delete**: `DELETE StreamStorage/files` answers `500` and the page only says "Could not delete". Answer with a reason instead.
- **Failed download leaves its folder behind**: a timed-out or failed download leaves its folder (empty, or with a `merge` subfolder). Its status and progress on the page are FILE-12 `download-progress`.
- **Sign-in timing tells which e-mails exist** (`local` mode): `LocalSignIn.Check` answers an unknown e-mail without checking a password hash, so it is measurably faster than a wrong password, although both get the same 401 (R53). Hash a dummy password for an unknown e-mail. Low risk while sign-up is off; with `LOCAL_SIGNUP` on, a sign-up's 409 tells the same more directly (accepted, slice `local-sign-up`).
- **A session that ends mid-search is not noticed by streams or the player** (`local` mode): `EventSource` and `<video>` cannot see a 401, so a search shows its usual stream error and the player stays empty; the next API call goes to the sign-in page (AUTH-11). Ask `Account/me` when a stream fails and send a 401 there.
- **Initial bundle over the warning budget**: since UI-5 the production build warns that the initial bundle is over the 1 MB budget in `angular.json` (8.35 kB over after UI-5, 19.47 kB after USER-6, 25.42 kB after USER-10); `@material/material-color-utilities` is loaded eagerly from `main.ts`. Raise the budget or load the colour package after the first render.
- **Formats page opened before the profiles are read**: the picker preselects from the current profile's download defaults once, when the formats arrive (R84); if the profile list is not read yet (e.g. `/manifest/<id>` opened from a bookmark and the formats answer first) or its read failed, nothing is preselected and it is not tried again (USER-6 review).
- **Search results dropped silently**: `SearchResultParser` returns nothing for a line it can't read and nothing is logged.
- **A short search doesn't say why**: asking for 2000 or more lists about 400-500 and ends as "Done". YouTube stops paging one search at about 500-600 entries (`ytsearch1000:lofi hip hop` ended at 586 rows, slice `flat-search`), and `SearchResults.Accept` then drops non-videos, duplicates and filtered results without counting them. Idea: count every `yt-dlp` line and each reason for dropping one, send the counts with `done`, and show e.g. "Done: 482 of 2000. YouTube had no more after 586 (95 duplicates, 9 not videos)". Testable on saved output like `SearchResultParserTests`.
- **yt-dlp left running after a write error**: `OsService.RunUnixCommandStreamingAsync` kills the command only on a cancel. If the output callback throws anything else (e.g. an `IOException` writing to a client that went away), `yt-dlp` runs on until it ends or hits the time limit. Kill it in a `finally` when it hasn't exited.
- **Manifest request isn't cancelled**: `GET /api/Search/fetchmanifest/{id}` doesn't pass the request's cancellation token, so leaving `/manifest/...` while it loads leaves `yt-dlp` running until it ends or hits 10 minutes. The streaming search does cancel: checked 2026-12-07, the process is killed within seconds of the client disconnecting.
- **Manifest read has a fixed 10-minute kill**: the manifest read before a download (`SearchService` through `OsService.RunUnixCommandWithResultAsync`) stops at a fixed 10-minute `CommandTimeout` and is killed without an interrupt (R21 does not apply), so it can leave the cookie file damaged. Interrupt first, as the download does (FILE-6 `download-timeout`).
- **Timeout message loses late stderr; finish-at-the-limit race**: on a timeout `OsService.StopAsync` keeps reading stderr during the 5 s grace but drops the lines, so only stderr from before the timeout reaches the message. If `yt-dlp` ends normally just as the limit fires, the run can still report `TimedOut` and a finished download is logged as a timeout. Both unlikely (FILE-6 review).
- **Player guesses audio from the file extension**: only `.mp3`, `.wav` and `.m4a` count as audio, so an audio-only `.webm` (opus) opens in a video element. `StreamStorage/files` already returns a content type the player could use.
- **"Waiting for approval" badge too loud in the dark theme** (Users page, USER-9): `--mat-sys-tertiary-container` comes out as a saturated blue, unlike the muted Owner and Disabled marks. Check the theme's tertiary palette (UI-5 may settle it).
- **"Formats" menu entry not marked active on `/manifest/<id>`**: it links to `/file-quality-picker`, the same page under another route.
- **Pasted Live + length search link**: our own filters refuse the pair, a pasted `sp` keeps it and may page until the time limit listing nothing. Check in the container.

## Bugs

From the code review of 2026-12-08 (`feat/paste-channel-forms`). Line numbers are as of that day.

| # | Problem | Where | How to reproduce | Fix |
|---|---|---|---|---|
| 1 | A search phrase with `%00` fails as "yt-dlp stopped with exit code 2" instead of being rejected. The NUL cuts the shell command short; nothing extra runs. Older than the review's changes. | `ReelNest.Api/Modules/Discovery/SearchCommand.cs:22` | `GET /api/Search?q=a%00b`, or paste `youtube.com/results?search_query=a%00b` | Reject control characters in the phrase at both entry points. |
| 2 | Videos listed from a channel tab show `-` in the Channel column: those lines carry `playlist_channel`, not `channel`. Accepted for the channel panel (its header names the channel), not for Paste URL. | `ReelNest.Api/Modules/Discovery/SearchResultParser.cs:40` | Paste `youtube.com/@lofigirl` | For channel tabs only, fall back to `playlist_channel`. Not for playlists, where it is the playlist's owner. |
| 3 | Paste URL rejects an embed link that the Formats page accepts. | `ReelNest.Api/Modules/Discovery/PastedUrl.cs`, the switch in `Parse` | Paste `youtube.com/embed/dQw4w9WgXcQ` | Add `embed` beside `shorts` and `live`, with a test and the docs. |
| 4 | A handle link written with `%40` instead of `@` is rejected as not supported. Only tools that re-encode links write it so. | `ReelNest.Api/Modules/Discovery/PastedUrl.cs`, the switch in `Parse` | Paste `youtube.com/%40lofigirl` | Turn a leading `%40` of the first segment into `@`; do not decode whole segments. |
| 5 | Possible: handles with letters outside the Basic Multilingual Plane, or with `〇`, are refused although R19 says any script. No live channel with such a handle was confirmed. | `ReelNest.Api/Modules/Discovery/PastedUrl.cs`, `ChannelName` | Paste `youtube.com/@𠮷野家` | Confirm a real handle first, then check the name rune by rune. |

From the code review of 2026-12-08 (`feat/config-folder`, slice D2).

| # | Problem | Where | How to reproduce | Fix |
|---|---|---|---|---|
| 7 | A shorter `Cors:AllowedOrigins` list in `config/appsettings.json` does not replace the shipped one: .NET merges arrays by index, so the shipped entries past its length stay allowed. The template's "uncomment to change" suggests a replacement. | `ReelNest.Api/Host/ConfigFolder.cs:18` (template), `ReelNest.Api/appsettings.json` | Uncomment the two-entry list in `config/appsettings.json`, restart, call the API with `Origin: http://localhost:4200`: still allowed | Say in the template (and `docs/dev/reference.md`) that the list overrides by position, or list all shipped entries there. |
| 8 | `Storage:DownloadsPath` set to `/` trims to an empty string: the file list throws and the download template becomes relative. | `ReelNest.Api/Host/StorageOptions.cs:12` | Set `"Storage": { "DownloadsPath": "/" }` in `config/appsettings.json`, `GET /api/StreamStorage/files`: 500 | Fall back to the default (or keep `/`) when trimming leaves nothing. |

From the code review of 2026-12-08 (`feat/one-command-deploy`, slice D3).

| # | Problem | Where | How to reproduce | Fix |
|---|---|---|---|---|
| 9 | `BASE_PATH` accepts `.` and `..` segments: the site is copied outside the web root and every page fails. | `ReelNest.Web/docker/40-reelnest.sh:9` | `BASE_PATH=..` in `.env`, `docker compose up -d` | Reject segments equal to `.` or `..`. |

From the code review of 2026-12-09 (`feat/clean-empty-folders`, FILE-5).

| # | Problem | Where | How to reproduce | Fix |
|---|---|---|---|---|
| 10 | The unreadable-folder test fails when the tests run as root on Linux: root ignores mode `000`, so the folder is cleaned. | `ReelNest.Api.Tests/EmptyFoldersTests.cs`, `AFolderThatCannotBeRead_Stays_AndTheRestIsCleaned` | `dotnet test ReelNest.Api.Tests` as root in a Linux SDK container | Skip the check when the folder can still be listed after the mode change. |
| 11 | The link test passes without checking anything where neither a symbolic link nor a junction can be made. | `ReelNest.Api.Tests/EmptyFoldersTests.cs`, `Links_AreNotFollowed` | Run it on Unix without symlink rights | Report the skip (`ITestOutputHelper`), or fail on Windows, where junctions need no rights. |
| 12 | On `/profiles` the add field keeps its refusal message ("There is already a profile named Kids") after other actions such as a rename or delete, until the next add. | `ReelNest.Web/src/app/profiles/profiles.component.ts` (`addError`) | Add a name that exists, then rename another profile | Clear `addError` when the text changes. |
| 13 | A disabled user who signs in with the right password resets their failed-attempt count, though the sign-in is refused. Harmless: the lockout only slows guessing. | `ReelNest.Api/Modules/Accounts/LocalSignIn.cs` (`Check`) | Disable Ann, fail 4 times, sign in with her right password: `AccessFailedCount` is 0 | Check `Enabled` before `ResetAccessFailedCountAsync`. |

From the code review of 2026-12-14 (`feat/user-theme`, UI-7).

| # | Problem | Where | How to reproduce | Fix |
|---|---|---|---|---|
| 14 | Two quick theme changes of one profile (top bar or `/profiles`) send two `PUT Profiles/{id}/theme` at once; the server may commit them in either order, so the profile can end on the first choice. The re-read shows what was stored. Same pattern as switching profile. | `ReelNest.Web/src/app/profiles/profile-list.ts` (`setTheme`, `switchTo`) | Choose Green then Rose quickly on one row with a slow API | Chain the changes of one profile (`concatMap`), or ignore choices while one is in flight. |
