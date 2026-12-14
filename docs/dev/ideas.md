# Ideas

What could come next. Remove an item once it is done or has a slice in [the roadmap](../../.dev-flow/roadmap.md). Known gaps and defects are in [known gaps and bugs](known-gaps-and-bugs.md).

## Ideas

### Advanced search

- Playlist details: flat playlist search gives no video count, description or update date. Show them only if a cheap way turns up (full extraction per playlist is slow).
- Radio mixes (`RD<videoId>`) and channels in a playlist search are dropped (`PlaylistResultParser`), since `/playlist?list=` cannot open them. Check in the container whether a mix can be listed through `watch?v=<id>&list=<mixId>` before showing them.
- Channel panel: Shorts, live streams and playlists of a channel (other tabs than Videos), and the channel's total video count, which the Videos tab does not give. "- Topic" channels often have no Videos tab at all.
- More than ~600 results for one phrase: run several YouTube searches split by source filter (upload period, length) and merge them without duplicates. Try in the container first how many distinct videos the splits really add.
- Pasted channel playlist tabs (`/playlists`, `/releases`, `/podcasts`) are rejected; they could list playlists, as the playlist search page does. Old vanity links without a prefix (`youtube.com/name`) are rejected too.
- Pasted search links filtered to playlists or channels are rejected (`PastedUrl`); they could list those, as the playlist and channel search pages do.
- **Bookmarkable searches** (was MVP S11, moved out 2026-12-08): keep a search page's phrase, filters and count in the page URL, so a search can be bookmarked, shared or reopened after a reload.

### Library management

- Group files by video (the `<title> [<videoId>]/merge|video|audio/<quality>/` folders already allow it).
- Suggest merging an audio and a video file of the same video that were downloaded separately.
- Tags on files.
- Remove stray partial files (`*.part`, `*.ytdl`) left by failed downloads; `clean-empty-folders` keeps any folder holding a file.
- Playlists in a user's library, and seeing who downloaded a file.
- Keep title, channel, date, description and thumbnail with each file, so they survive if the video is taken down. Worth doing early: files downloaded before it will not have them.
- Upload own files (family, club videos) from a phone or computer.
- Name the stored-files code after Storage (from INFRA-2): `LibraryPath`, `LibraryDelete`, library item and library view still say library, which M7 keeps for a user's own library.
- Save a file to this device from the file list, for travel.
- A name filter on Downloaded files, next to the type, size and date filters (left out of `files-sort-filter`).
- Tell audio-only from video files among the old root files (e.g. `ffprobe`), which show only a MIME type such as `video/webm` today.
- "New since your last visit", and a request list for those who only play.
- Serve the download folder through Jellyfin or a NAS share (the nested quality folders may look untidy there).

### Research and following

- Save a video, channel or playlist for later without downloading it.
- Preview before downloading (play it or open it on YouTube); today a result title opens only the formats page.
- Hide or mark videos already seen, rejected or downloaded.
- Follow a channel or playlist and list what is new.

### Downloading

- Download a whole playlist or several selected videos with an audio or video preset (needs download status). Suggested first.
- One-click "audio only", as m4a or mp3 with title, artist and cover.
- Subtitles and chapters.

### Playing and listening

- Audio-first view: a music-player-style list of audio-only downloads with continuous playback.
- Resume where you stopped, and play the next one in order (a course, a playlist); mark watched. Suggested early.
- Loop, playback speed, large skip buttons, for busy hands (kitchen, gym).

### Themes

- Edit an own theme (name, colours) instead of deleting and adding it again (UI-5 left it out).
- Tell a user once that their profile's theme was disabled or deleted, instead of silently showing the default (still true after UI-7).
- A "Default" entry in the top-bar theme menu, so a profile can go back to following the default without `/profiles` (UI-7 offers it only there).
- Download straight from a search result with the current profile's download defaults, without opening the format picker (left out of USER-6).
- More download defaults per profile: codec (e.g. avoid AV1 on old devices), frame rate, audio language (USER-6 follows YouTube's default track).

### Users

- Play-only role limited to chosen libraries, for children.
- Admins rename users and change their e-mail; everyone changes their own password (left out of USER-1).
- Delete a user, once their profiles and data can be handed over or removed (USER-4; left out of USER-1).
- Reject a sign-up waiting for approval, removing it (it has no profiles or data); today it stays waiting until approved (left out of USER-9).
- Tell admins that sign-ups are waiting: a count next to Users in the menu, or a notice on Home (left out of USER-9).

### Several YouTube cookies

Several cookie files, managed and switched by the admin (decision 003 currently rules out cookies per user).

- Experiment first: does another account's cookie add videos? Run the same search, channel and playlist with cookie A, cookie B and none, several times each (results vary anyway), and compare the video ids.
- A cookie file is a login: admin only, never shown or downloadable, only with its owner's consent. Prefer spare accounts, which can get limited or banned.
- `yt-dlp` writes refreshed cookies back, so each file must be writable and parallel jobs on one file need care.

### Access from outside

- Reach the app from work or a cafe through a VPN (Tailscale, WireGuard), not by opening it to the internet. A work computer may not allow a VPN client; a phone usually works. Download status makes a job started away checkable.

### Homelab deployment

Left out of DEPLOY-4 (deploy-docs):

- Prebuilt images in a registry, so an install needs no build.
- Updating `yt-dlp` without rebuilding the image, or on a schedule.
- A test that `.env` and `.env.example` list the same settings.

Left out of DEPLOY-3 (one-command-deploy):

- A certificate the household devices trust without a warning (own certificate authority, or Let's Encrypt with a public name).
- Redirecting HTTP to HTTPS, wanted once there is sign-in (M3).

Left out of DEPLOY-2 (config-folder):

- The `Container (Dockerfile)` launch profile of `ReelNest.Api` has its own mounts and ignores `.env` (no config or data folder, runs as `app`).
- ASP.NET data protection keys stay in memory (warning at start); persist them in the data folder once something uses them (auth, M3).
- The API does not log the `yt-dlp` command it runs, so a setting such as `YtDlp__RateLimit` can only be checked by its effect.
- Change the auth mode from inside the app (admin settings page, test sign-in before switching, a local admin fallback or a reset command), for installs where nobody can edit `.env` (decision 005, Not doing).
