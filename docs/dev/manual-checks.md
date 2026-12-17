# Manual checks waiting for a person

Some slices were closed with their manual checks not yet done: the automated tests pass, but nobody has clicked through the real app. This page lists every check still waiting, grouped by how the app has to run, so you can do them all in one sitting.

All commands are PowerShell 7, run from the repository folder (`E:\repos\udownload`, the main checkout: a worktree has no `download\` or `cookies\`).

When a check passes, tick its box here (`- [x]`). When it fails, write what you saw under it and tell the agent; it goes to [known gaps](known-gaps-and-bugs.md) or a fix. When a whole section is ticked, delete it. A slice closed with open checks adds them here (`slice-close`).

| Waiting from | Slice folder | Checks |
|---|---|---|
| FILE-13 `download-progress-page` | `.dev-flow/archive/2026-12-16-download-progress-page/` | 4 (section 4f) |
| FILE-11 `download-log-lines` | `.dev-flow/archive/2026-12-16-download-log-lines/` | 2 (section 4d) |
| FILE-9 `files-by-video` | `.dev-flow/archive/2026-12-16-files-by-video/` | 5 (section 4c) |
| FILE-6 `download-timeout` | `.dev-flow/archive/2026-12-15-download-timeout/` | 2 (rows 8 and 9, section 3) |
| INFRA-4 `rename` | `.dev-flow/archive/2026-12-14-rename/` | 5 (R1-R3, R5, R6; example 10 among them) |
| USER-10 `search-defaults` | `.dev-flow/archive/2026-12-14-search-defaults/` | 5 |
| AUTH-10 `local-sign-up` | `.dev-flow/archive/2026-12-14-local-sign-up/` | 1 (S6, its HTTPS sign-in only) |
| FILE-4 `files-sort-filter` | `.dev-flow/archive/2026-12-09-files-sort-filter/` | 6 |
| FILE-10 `admin-only-files` | `.dev-flow/archive/2026-12-16-admin-only-files/` | 3 (section 4b, `local` mode) |
| FILE-5 `clean-empty-folders` | `.dev-flow/archive/2026-12-09-clean-empty-folders/` | 4 |
| FILE-3 `download-dir` | `.dev-flow/archive/2026-12-09-download-dir/` | 4 (examples 8 and 9 among them) |
| AUTH-2 `local-sign-in` | `.dev-flow/archive/2026-12-09-local-sign-in/` | 2 (also covered by tests) |

Check ids stay as they were when checks are merged or done, so a reference like "D2's file" still holds.

Older ones not listed here: `deploy-docs` (a fresh install on Windows and Linux, now [install](../user/install.md)) and an optional look into the database from `app-database`.

## 1. Before you start

1. **One backend at a time.** Development and production use the same container names, ports and `data\reelnest.db`. See what runs:
   ```powershell
   docker ps --format '{{.Names}}  {{.Status}}'
   ```
   Stop anything named `reelnest-*`:
   ```powershell
   docker compose down
   ```
   and anything named `udownload-*`, from before the rename:
   ```powershell
   docker compose -p udownload down --remove-orphans
   ```
2. **Back up the database.** The checks create a test user (Ivy) that the app cannot delete. With the backend stopped:
   ```powershell
   Copy-Item data\reelnest.db data\reelnest.db.before-checks
   ```
   Put it back at the end (section 8).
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
Remove-Item Env:AUTH_MODE -ErrorAction SilentlyContinue; docker compose --env-file .env.dev up --build --force-recreate api
```

**B. Development, `local` mode** (sign-in; `LOCAL_SIGNUP` from `.env.dev.local`):

```powershell
$env:AUTH_MODE = 'local'; docker compose --env-file .env.dev up --build --force-recreate api
```

For A and B, the frontend in a second terminal (leave it running across restarts of the API):

```powershell
cd ReelNest.Web; npm start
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
- Logs: `docker compose logs -f api`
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

## 3. Search defaults, downloads and files: development, `none` mode (run A)

Start A and the frontend; open `http://localhost:64100`. Pick a video you have **not** downloaded before and note its id (the 11 characters after `v=`), here `<id>`.

From `search-defaults` (the backend from the image built after USER-10):

- [ ] **P1.** Manage profiles (profile button), on the current profile open **Search defaults** and pick this week, long (over 20 min), most viewed (rough), tick HD, sort Newest first. Open Video search: the Filters header sums up this week, over 20 min, HD, most viewed; Search: results stream in (so the cookies are good) sorted by date, newest first (▼ on Date).
- [ ] **P2.** On Video search set Length to short by hand. Go to Manage profiles, rename any profile, go back to Video search: Length is still short.
- [ ] **P3.** Start a search with a large count (e.g. 200). While it runs, pick a profile without search defaults from the profile button: the filters show any time, any, relevance, no features; the search keeps going (Stop still enabled, the count grows); the list is in arrival order (no ▲/▼).
- [ ] **P4.** Switch back to the profile from P1. Playlist search, open a playlist: its videos are sorted newest first. Then reload the page (F5) on Video search: the P1 filters and sort are on the page again (this was P5).
- [ ] **P6.** Manage profiles, Search defaults of the P1 profile: tick Live (Length is still long). The page shows "Live cannot be combined with a length." above the list, and Live is unticked again; after a reload the stored values are unchanged.

From `download-dir` (D1, one search, is in P1):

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
  docker compose --env-file .env.dev logs --tail 20 api; Test-Path download\<id2>
  ```
  Expected: the log has "Queued download ... failed for <id2>"; `Test-Path` says `False` (or the folder has no `description.md` / `manifest.json`).

From `files-sort-filter`:

- [ ] **F2.** Downloaded files: the Type column shows the folder kind (so the API sends `folderKind`; this was F1) before the type for D2's file (e.g. `audio video/webm`), `merge video/mp4` for a download with both audio and video, and only the type (`video/webm`) for an old top-level file.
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
- [ ] **C3.** Remove empty folders, confirm: `download\<id>\` holds only `description.md` and `manifest.json`; the bottom bar says "Removed n empty folders"; other videos are untouched. Click it again: "No empty folders" (this was C4).

From `download-timeout` (FILE-6):

API settings for these two checks go in `.env.dev.local` (git ignores it; Compose passes it to the API, a variable in your terminal does not reach it). Add a line, Ctrl+C, start A again; afterwards remove the line and start A again. For example:

```powershell
Add-Content .env.dev.local 'YtDlp__DownloadTimeoutSeconds=120'
(Get-Content .env.dev.local) | Where-Object { $_ -notmatch '^YtDlp__DownloadTimeoutSeconds=' } | Set-Content .env.dev.local
```

- [ ] **T1.** (row 8) Pick a video with a format over about 1.2 GB at `2M`, or put `YtDlp__RateLimit=500K` in `.env.dev.local` and pick a few hundred MB. Formats, paste its id, select that row, Queue download. Wait more than 10 minutes, then:
  ```powershell
  docker compose --env-file .env.dev logs --tail 30 api
  ```
  Expected: "Completed queued download", no timeout; the file is complete in Downloaded files and plays to the end. Remove `YtDlp__RateLimit` again if you added it.
- [ ] **T2.** (row 9) Put `YtDlp__DownloadTimeoutSeconds=120` in `.env.dev.local` (first line above), start A again and queue a download that needs longer than 2 minutes. After about 2 minutes the log has "timed out after 2 minutes; raise YtDlp:DownloadTimeoutSeconds or YtDlp:RateLimit". Then:
  ```powershell
  Get-Content cookies\youtube.txt -TotalCount 1
  ```
  Expected: `# Netscape HTTP Cookie File`, and a search lists results. Remove the line (second line above) and start A again.

## 4. The owner's password: development, `local` mode (run B)

Stop A (Ctrl+C). Start B; the frontend keeps running.

From `local-sign-in`:

- [ ] **L1.** Change the owner's password: put a new `ADMIN_PASSWORD` in `.env.dev.local`, Ctrl+C, start B again. Then:
  ```powershell
  $Session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
  Invoke-Api POST /Account/signin @{ email = 'owner@udownload.test'; password = '<the old password>' }   # 401
  Invoke-Api POST /Account/signin (Get-OwnerSignIn)                                                    # 204
  ```
  The old password gets 401, the new one 204. You may keep the new password.

## 4b. Only an admin deletes files: development, `local` mode (run B)

From `admin-only-files` (with run B going, as in section 4):

- [ ] **F1.** Sign in as a member (`user`), open "Downloaded files": files list and play, no Delete and no Remove empty folders, also at phone width.
- [ ] **F2.** Same browser, sign in as the owner: Delete and Remove empty folders are there and work as before (R30, R39).
- [ ] **F3.** Start A (`none` mode): the page looks and works as before, both buttons there.

## 4c. Group by video: development, `none` mode (run A)

From `files-by-video` (run A and the frontend going, some videos already downloaded):

- [ ] **G1.** Open Downloaded files: the list is as before and "Group by video" is unticked.
- [ ] **G2.** Tick it: each video folder becomes a header row (id, file count, size) with its files below; files directly in the downloads folder come last under "Other files". Compare one folder's size with `Get-ChildItem <downloads folder>\<id> -Recurse -File | Measure-Object Length -Sum` (info files included).
- [ ] **G3.** Reload the page: still grouped. Switch to another profile in the top bar: the box follows that profile (unticked). Switch back: grouped again.
- [ ] **G4.** Sort by size and filter by type: groups reorder by their first file, empty ones disappear, header sizes stay the folder's.
- [ ] **G5.** On a phone width the header rows fit.

## 4d. Download log lines: development, `none` mode (run A)

From `download-log-lines` (run A going, a short video not yet downloaded):

- [ ] **L1.** Queue a short download from the format picker, then follow it:
  ```powershell
  docker compose --env-file .env.dev logs -f api
  ```
  Expected: first `Running yt-dlp for download <job id>: yt-dlp --js-runtime node ... --newline ...`; then `yt-dlp <job id>: ...` lines while the download runs (not in one block at the end): `[youtube]` and `[info]` lines, `Destination`, progress at about every 10 % and the `100% ... in ...` line for each file, then `[Merger]`.
- [ ] **L2.** Make a download fail (a format id that no longer exists, or a copy of the cookies made invalid). Expected: its `ERROR:` line appears at error level with the job id, as it comes.

## 4e. Download jobs stream: development, `none` mode (run A)

From `download-progress` (run A going):

- [ ] **P1.** Queue a merge download (video + audio), then `curl -kN -b <session cookie> https://localhost:7101/api/Downloads/stream`. Expected: the jobs first, then the running job's percent moves for file 1, again from 0 for file 2, then `finished`, then `event: done`.
- [ ] **P2.** `GET https://localhost:7101/api/Downloads` afterwards lists the job `finished`; a download made to time out (`YtDlp:DownloadTimeoutSeconds` small) is listed `failed` with the timeout message.
- [x] **P3.** Compare the parser with a real log of a fragment download (HLS-only format or live replay) showing `~` sizes, `Unknown` speed or `(frag N/M)`. Expected: fields null or parsed, never a wrong percent (today such lines give no match, so the percent stays 0).
  Done 2026-12-17 with `--extractor-args youtube:formats=dashy` (DASH fragments; the test video has no HLS formats): no fragment line parses, the closing 100 % lines do. Now automated: `Fixtures/download-output-fragments.txt` in `DownloadProgressTests` and `DownloadLogLinesTests`.

## 4f. Download progress on "Downloaded files": development, `none` mode (run A)

From `download-progress-page` (run A going, real downloads):

- [ ] **J1.** Queue a merge download (video + audio) from Video search, open "Downloaded files". Expected: the job row shows `file 1 of 2 · N% of ... at ... · ... left` moving live, then `file 2 of 2`, then `finished`; the new file appears in the list without Refresh, the disk space in the top bar changes; the bottom bar shows `... · 1 downloading`, then only the file count.
- [ ] **J2.** Queue two downloads. Expected: the second shows `waiting` under the running one.
- [ ] **J3.** A failing download (e.g. `YtDlp:DownloadTimeoutSeconds` small). Expected: the row shows `failed: ...` with the full error in its tooltip; the file list is not read again.
- [ ] **J4.** On a phone: the Downloads section fits (rows wrap, nothing cut).

## 4g. Clear the download queue: development, `none` mode (run A), one check in `local` mode (run B)

From `clear-download-queue` (run A going, real downloads):

- [ ] **Q1.** Queue three short downloads. Expected: Clear queue next to the disk space is enabled; click it, the dialog says "Drop 2 waiting downloads? The one downloading now finishes." (3 if none started yet). Drop: the running one finishes; "Downloaded files" (open in another tab) drops the waiting rows at once and its stream ends after the running one; the button turns disabled.
- [ ] **Q2.** Cancel in the dialog leaves the queue as it was.
- [ ] **Q3.** (run B) Signed in as a member (`user`): no Clear queue button.
- [ ] **Q4.** On a phone width Clear queue is the last item of the page menu (not in the top bar), and the top bar fits without scrolling sideways.

## 5. Back to `none`: development (run A)

From `local-sign-in`:

- [ ] **L2.** Ctrl+C, start A (the command removes `AUTH_MODE`). Reload `http://localhost:64100`: no sign-in page, no Sign out, the same profiles in the profile menu as before the `local` runs; Users is not in the menu.

## 6. Through the production proxy (runs C and D)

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

## 7. Update from UDownload (run E)

From `rename` (INFRA-4). This run starts from the version before the rename, so do it with a clean working tree and with every backend stopped (section 1). The old version is `e7354af`, the last commit before the rename; the new one is `master` (or `feat/rename` until it is merged). Back up first:

```powershell
Copy-Item data data.before-rename -Recurse
```

- [ ] **R1.** Old version, `none` mode: `git checkout e7354af`, then `Remove-Item Env:AUTH_MODE -ErrorAction SilentlyContinue; docker compose up -d --build`. At `http://localhost:64200`, add a second profile, pick it and set a theme on it. Then follow `docs/user/update.md`, "From UDownload to ReelNest", step by step (`docker compose down`, `git checkout master` in place of `git pull`, `docker compose up -d --build`). Reload the page: the tab and top bar say ReelNest; the same profile is picked with its theme; the downloads list is the same. `docker compose logs api` says `Moved the app database ... udownload.db to ... reelnest.db`.
- [ ] **R2.** The same as R1 in `local` mode (`$env:AUTH_MODE = 'local'` before each `up`, owner from `.env.local`): after the update the browser asks for the password once, then shows the same profile as before.
- [ ] **R3.** After R1 or R2:
  ```powershell
  docker ps -a --format '{{.Names}}'   # reelnest-api-1, reelnest-web-1, reelnest-init-1; no udownload-*
  docker images --format '{{.Repository}}' | Select-String 'reelnest|utube'   # reelnest-api, reelnest-web (utuberest, utubefront until removed)
  ```
- [x] **R4.** Production (run C) and development (run A) both start on the new version; `Invoke-RestMethod https://localhost:7101/api/Account/me -SkipCertificateCheck` answers in A.
  2026-12-14: production (run C) and development (run A) confirmed by the owner on the new version.
- [ ] **R5.** Visual Studio: the `Docker Compose` launch profile still starts the API (service `api`) and opens Swagger.
- [ ] **R6.** Downgrade as `docs/user/update.md` says: `docker compose down`, `git checkout e7354af`, put back `data.before-rename` (`Remove-Item data -Recurse -Force; Copy-Item data.before-rename data -Recurse`), `docker compose up -d --build`. The old app starts on its `udownload.db` with the profiles from before R1. Then `docker compose down`, `git checkout master`, and remove the backup when you are done.

## 8. Afterwards

1. Stop everything:
   ```powershell
   docker compose down
   ```
2. To drop the test users, put the database back (this also undoes profile changes made during the checks):
   ```powershell
   Copy-Item data\reelnest.db.before-checks data\reelnest.db -Force; Remove-Item data\reelnest.db.before-checks
   ```
3. The test downloads stay in `download\`; delete them on Downloaded files if you do not want them.
4. Tick what passed above, delete finished sections, and commit this file (`docs: tick manual checks`).
