# Manual checks waiting for a person

Some slices were closed with their manual checks not yet done: the automated tests pass, but nobody has clicked through the real app. This page lists every check still waiting, grouped by how the app has to run, so you can do them all in one sitting.

All commands are PowerShell 7, run from the repository folder (`E:\repos\udownload`, the main checkout: a worktree has no `download\` or `cookies\`).

When a check passes, tick its box here (`- [x]`). When it fails, write what you saw under it and tell the agent; it goes to [known gaps](known-gaps-and-bugs.md) or a fix. When a whole section is ticked, delete it. A slice closed with open checks adds them here (`slice-close`).

| Waiting from | Slice folder | Checks |
|---|---|---|
| USER-10 `search-defaults` | `.dev-flow/archive/2026-12-14-search-defaults/` | 6 |
| AUTH-10 `local-sign-up` | `.dev-flow/archive/2026-12-14-local-sign-up/` | 1 (S6, its HTTPS sign-in only) |
| FILE-4 `files-sort-filter` | `.dev-flow/archive/2026-12-09-files-sort-filter/` | 7 |
| FILE-5 `clean-empty-folders` | `.dev-flow/archive/2026-12-09-clean-empty-folders/` | 5 |
| FILE-3 `download-dir` | `.dev-flow/archive/2026-12-09-download-dir/` | 4, and examples 8 and 9 |
| AUTH-2 `local-sign-in` | `.dev-flow/archive/2026-12-09-local-sign-in/` | 2 (also covered by tests) |

Older ones not listed here: `deploy-docs` (a fresh install on Windows and Linux, now [install](../user/install.md)) and an optional look into the database from `app-database`.

## 1. Before you start

1. **One backend at a time.** Development and production use the same container names, ports and `data\udownload.db`. See what runs:
   ```powershell
   docker ps --format '{{.Names}}  {{.Status}}'
   ```
   Stop anything named `udownload-*`:
   ```powershell
   docker compose down
   ```
2. **Back up the database.** The checks create test users (Eve, Fay, ...) that the app cannot delete. With the backend stopped:
   ```powershell
   Copy-Item data\udownload.db data\udownload.db.before-checks
   ```
   Put it back at the end (section 9).
3. **Fresh cookies.** Searches and downloads need `cookies\youtube.txt` exported from a private browser window less than ~30 minutes before you start ([cookies](../user/cookies.md)).
4. **Test accounts.** `local` mode needs the owner's e-mail and password. Development reads them from `.env.dev.local`, production from `.env.local`; git ignores both. They should hold:
   ```
   ADMIN_EMAIL=owner@udownload.test
   ADMIN_PASSWORD=<at least 8 characters>
   LOCAL_SIGNUP=approval
   ```
5. **A private browser window** for every sign-in (cookies from other runs get in the way). Close it and open a new one when a step says "new private window".

## 2. The four ways to run

You switch between these during the checks. Each start command runs the API in this terminal; Ctrl+C stops it. Use a second terminal for the frontend and a third for the API commands.

**A. Development, `none` mode** (no sign-in):

```powershell
Remove-Item Env:AUTH_MODE -ErrorAction SilentlyContinue; docker compose --env-file .env.dev up --build --force-recreate utuberest
```

**B. Development, `local` mode** (sign-in; `LOCAL_SIGNUP` from `.env.dev.local`):

```powershell
$env:AUTH_MODE = 'local'; docker compose --env-file .env.dev up --build --force-recreate utuberest
```

For A and B, the frontend in a second terminal (leave it running across restarts of the API):

```powershell
cd UtubeFront; npm start
```

- App: `http://localhost:64100`
- Swagger: `http://localhost:5101/swagger`
- API for commands: `http://localhost:5101/api`

**C. Production, `none` mode** (the real install: both containers, behind the proxy):

```powershell
Remove-Item Env:AUTH_MODE -ErrorAction SilentlyContinue; docker compose up -d --build --force-recreate
```

**D. Production, `local` mode** (`ADMIN_*` and `LOCAL_SIGNUP` from `.env.local`):

```powershell
$env:AUTH_MODE = 'local'; docker compose up -d --build --force-recreate
```

For C and D:

- App: `http://localhost:64200` and `https://localhost:64243` (self-signed certificate: accept the warning)
- No Swagger
- API for commands: `http://localhost:64200/api`
- Logs: `docker compose logs -f utuberest`
- Stop: `docker compose down`

Stopping development: Ctrl+C, then `docker compose --env-file .env.dev down`.

`AUTH_MODE` is read by Compose from your terminal, so `$env:AUTH_MODE` lasts until you remove it or close the terminal. `LOCAL_SIGNUP` is read by the API from `.env.dev.local` / `.env.local`: edit the file, then run the start command again (`--force-recreate` makes the container pick it up).

Is the API up? In the API terminal:

```powershell
Invoke-RestMethod http://localhost:5101/api/Account/me
```

`none` mode answers the Owner; `local` mode a 401 error (that is fine: nobody is signed in).

### API commands

Paste this once into the third terminal. It defines `Invoke-Api`, which prints the status code and the answer, and keeps the session cookie between calls like a browser:

```powershell
$Api = 'http://localhost:5101/api'   # production: 'http://localhost:64200/api'
$Session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
function Invoke-Api {
  param([string]$Method, [string]$Path, $Body)
  $a = @{ Method = $Method; Uri = "$Api$Path"; WebSession = $Session; SkipHttpErrorCheck = $true }
  if ($null -ne $Body) { $a.ContentType = 'application/json'; $a.Body = $Body | ConvertTo-Json -Compress }
  $r = Invoke-WebRequest @a
  "$($r.StatusCode) $([Text.Encoding]::UTF8.GetString($r.RawContentStream.ToArray()))"
}
function Get-OwnerSignIn {
  param([string]$File = '.env.dev.local')   # production: '.env.local'
  @{ email    = (Select-String -Path $File -Pattern '^ADMIN_EMAIL=(.*)').Matches[0].Groups[1].Value
     password = (Select-String -Path $File -Pattern '^ADMIN_PASSWORD=(.*)').Matches[0].Groups[1].Value }
}
```

Start over as nobody (forget the session): `$Session = New-Object Microsoft.PowerShell.Commands.WebRequestSession`. Sign in as the owner: `Invoke-Api POST /Account/signin (Get-OwnerSignIn)`.

## 3. Downloads and files: development, `none` mode (run A)

Start A and the frontend; open `http://localhost:64100`. Pick a video you have **not** downloaded before and note its id (the 11 characters after `v=`), here `<id>`.

From `download-dir`:

- [ ] **D1.** Run one video search: results stream in (cookies are good).
- [ ] **D2.** Formats (menu), paste `<id>`, select one audio row only, Queue download. When the file shows on Downloaded files (Refresh):
  ```powershell
  Get-ChildItem -Recurse download\<id> | Select-Object FullName
  ```
  Expected: `download\<id>\audio\...\<file>`, `download\<id>\description.md`, `download\<id>\manifest.json`.
- [ ] **D3.** Same video, one video row only, Queue download. The same command shows a `video\...` file next to the audio one, and `description.md` / `manifest.json` have a new modified time.
- [ ] **D4.** Downloaded files: both new media files are listed (no `.md` or `.json` rows). Play each (example 8). Also play one old file at the top of `download\`, named like `Title [id].webm`: it still plays.
- [ ] **D5.** (example 9) A failed download writes no info files. Pick another video you have not downloaded, `<id2>`, and ask for a format that does not exist:
  ```powershell
  Invoke-Api POST /StreamStorage/Import @{ videoId = '<id2>'; audioFormatIds = @('99999'); videoFormatIds = @() }
  ```
  Expected `202`. After a few seconds:
  ```powershell
  docker compose --env-file .env.dev logs --tail 20 utuberest; Test-Path download\<id2>
  ```
  Expected: the log has "Queued download ... failed for <id2>"; `Test-Path` says `False` (or the folder has no `description.md` / `manifest.json`).

From `files-sort-filter`:

- [ ] **F1.** The files list carries the folder kind:
  ```powershell
  (Invoke-WebRequest http://localhost:5101/swagger/v1/swagger.json).Content -match 'folderKind'
  Invoke-Api GET /StreamStorage/files
  ```
  Expected `True`, and items with `"folderKind":"audio"` / `"video"` / `"merge"` for new downloads, `""` for old top-level files.
- [ ] **F2.** Downloaded files: the Type column shows the folder kind before the type for D2's file (e.g. `audio video/webm`), `merge video/mp4` for a download with both audio and video, and only the type (`video/webm`) for an old top-level file.
- [ ] **F3.** Click each header (Name, Type, Size, Modified) three times: ▲ then ▼, and the third click goes back to newest first.
- [ ] **F4.** Pick a type, a size band and a From / To date: the bottom bar says "n of m files". Clear filters shows all again and keeps the sort.
- [ ] **F5.** Set a sort and a filter, go to Video search and back: both are still set. Reload the page (F5): both are gone.
- [ ] **F6.** With a filter set, delete one of the files it shows (confirm), then Refresh: the filter stays.
- [ ] **F7.** Phone width: in Chrome, F12, device toolbar (Ctrl+Shift+M), 375 x 812, then reload. The filter fields wrap two to a row, Name and Size still sort, nothing scrolls sideways. Sort by Type at desktop width, then switch to phone width and reload: the row says "Sorted by type ▲" with a Newest first button. If you can, open `http://<this PC's address>:64200` on a real phone later in run C.

From `clean-empty-folders`:

- [ ] **C1.** Downloaded files: delete the only media file of one downloaded video (e.g. D3's video file, after deleting D2's audio file). `download\<id>\` now holds only `description.md`, `manifest.json` and empty folders:
  ```powershell
  Get-ChildItem -Recurse download\<id> | Select-Object FullName
  ```
- [ ] **C2.** Remove empty folders, then Cancel: the command above shows the same as before. Open the dialog again in the dark theme and in the light theme (switch in the top bar) and at phone width (where the button is called "Clean folders"): it looks right.
- [ ] **C3.** Remove empty folders, confirm: `download\<id>\` holds only `description.md` and `manifest.json`; the bottom bar says "Removed n empty folders"; other videos are untouched.
- [ ] **C4.** Click it again: "No empty folders".

From `search-defaults` (cookies needed for P1, P3, P4; the backend from the image built after USER-10):

- [ ] **P1.** Manage profiles (profile button), on the current profile open **Search defaults** and pick this week, long (over 20 min), most viewed (rough), tick HD, sort Newest first. Open Video search: the Filters header sums up this week, over 20 min, HD, most viewed; Search: results come sorted by date, newest first (▼ on Date).
- [ ] **P2.** On Video search set Length to short by hand. Go to Manage profiles, rename any profile, go back to Video search: Length is still short.
- [ ] **P3.** Start a search with a large count (e.g. 200). While it runs, pick a profile without search defaults from the profile button: the filters show any time, any, relevance, no features; the search keeps going (Stop still enabled, the count grows); the list is in arrival order (no ▲/▼).
- [ ] **P4.** Switch back to the profile from P1. Playlist search, open a playlist: its videos are sorted newest first.
- [ ] **P5.** Reload the page (F5) on Video search: the P1 filters and sort are on the page again.
- [ ] **P6.** Manage profiles, Search defaults of the P1 profile: tick Live (Length is still long). The page shows "Live cannot be combined with a length." above the list, and Live is unticked again; after a reload the stored values are unchanged.

## 4. Sign-up with approval: development, `local` mode (run B)

Stop A (Ctrl+C). `.env.dev.local` says `LOCAL_SIGNUP=approval` (or has no `LOCAL_SIGNUP` line). Start B; the frontend keeps running. New private window: `http://localhost:64100`.

- [x] **S1.** The sign-in page shows "Create an account" under the form. Click it: name, e-mail and password fields, the cursor in the name. Sign up as `Eve`, `eve@udownload.test`, `12345678`. Expected: "Your account was created. An admin has to enable it before you can sign in." Back to sign in, sign in as Eve: "This account is not enabled. Ask an admin.", password field cleared.
- [x] **S2.** New private window, sign in as the owner (`.env.dev.local`). Users (menu) shows Eve with "Disabled". Click Enable. New private window: Eve signs in and lands on Home with her name in the top bar and no Users link.

The same through the API (third terminal, after pasting the helpers):

```powershell
Invoke-Api GET /Account/signup                                  # 200 {"signUp":"approval"}
Invoke-Api POST /Account/signup @{ name = 'Gil'; email = 'gil@udownload.test'; password = '12345678'; role = 'admin' }
                                                                # 201 {"enabled":false}
Invoke-Api POST /Account/signin @{ email = 'gil@udownload.test'; password = '12345678' }
                                                                # 403 ... "This account is not enabled. Ask an admin."
```

From `local-sign-in`:

- [ ] **L1.** Change the owner's password: put a new `ADMIN_PASSWORD` in `.env.dev.local`, Ctrl+C, start B again. Then:
  ```powershell
  $Session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
  Invoke-Api POST /Account/signin @{ email = 'owner@udownload.test'; password = '<the old password>' }   # 401
  Invoke-Api POST /Account/signin (Get-OwnerSignIn)                                                    # 204
  ```
  The old password gets 401, the new one 204. You may keep the new password.

## 5. Sign-up open, off, and a wrong value: development, `local` mode (run B)

- [x] **S3.** Open. Set `LOCAL_SIGNUP=open` in `.env.dev.local`, Ctrl+C, start B again. New private window: Create an account as `Fay`, `fay@udownload.test`, `12345678`. Expected: you land on Home signed in as Fay, no Users link in the menu.
- [x] **S4.** Off. Set `LOCAL_SIGNUP=off`, restart B. New private window: the sign-in page has no "Create an account". Then:
  ```powershell
  $Session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
  Invoke-Api GET /Account/signup                                                                       # 200 {"signUp":"off"}
  Invoke-Api POST /Account/signup @{ name = 'Hal'; email = 'hal@udownload.test'; password = '12345678' } # 403 ... "Sign-up is off"
  ```
- [x] **S5.** A wrong value. Set `LOCAL_SIGNUP=maybe`, start B again. Expected: the API stops at once, its last lines saying `Unknown LOCAL_SIGNUP 'maybe'; use off, approval or open`. Set it back to `LOCAL_SIGNUP=approval`.
  2026-12-14: passes; the container then shows `Exited (139)`, not the usual 134 of an unhandled .NET exception. Harmless, noted only.

## 6. Back to `none`: development (run A)

From `local-sign-in`:

- [ ] **L2.** Ctrl+C, start A (the command removes `AUTH_MODE`). Reload `http://localhost:64100`: no sign-in page, no Sign out, the same profiles in the profile menu as before the `local` runs; Users is not in the menu.

## 7. Through the production proxy (runs C and D)

Stop development: Ctrl+C, `docker compose --env-file .env.dev down`; stop the frontend too (Ctrl+C in its terminal). In the API terminal, point the helpers at production:

```powershell
$Api = 'http://localhost:64200/api'; $Session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
```

- [ ] **C5.** Run C. At `http://localhost:64200`, delete the last media file of some downloaded video, then Remove empty folders works as in C3, and so does `https://localhost:64243`.
- [ ] **S6.** `.env.local` has the owner and `LOCAL_SIGNUP=approval`. `docker compose down`, run D. New private window on `http://localhost:64200`: Create an account as `Ivy`, `ivy@udownload.test`, `12345678` shows the "admin has to enable it" message. Sign in as the owner (`.env.local`), enable Ivy on Users; Ivy signs in (new private window). Do the same sign-in once on `https://localhost:64243`. From the API terminal:
  ```powershell
  Invoke-Api GET /Account/signup                                                                       # 200 {"signUp":"approval"}
  ```
  2026-12-14: done over http on a throwaway `DATA_DIR`: Ivy's sign-up shows the approval message, the owner enables her, she signs in, `signUp` is `approval`. Still open: the sign-in on `https://localhost:64243` (the agent's browser refuses the self-signed certificate).
  Finally `docker compose down` and start C again, so production is back in `none` mode (or leave D if that is how you use it).

## 8. Phone width

In any run with the sign-in page (B or D): Chrome, F12, device toolbar (Ctrl+Shift+M), 375 x 812, reload.

- [x] **S7.** The sign-in form and, after "Create an account", the sign-up form fit without scrolling sideways; the buttons are reachable.

## 9. Afterwards

1. Stop everything:
   ```powershell
   docker compose down
   ```
2. To drop the test users, put the database back (this also undoes profile changes made during the checks):
   ```powershell
   Copy-Item data\udownload.db.before-checks data\udownload.db -Force; Remove-Item data\udownload.db.before-checks
   ```
3. The test downloads stay in `download\`; delete them on Downloaded files if you do not want them.
4. Tick what passed above, delete finished sections, and commit this file (`docs: tick manual checks`).
