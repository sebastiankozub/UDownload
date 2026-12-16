# Using the app

Open `http://<server>:64200` in any browser on your network. The top bar has the pages, your name, the current profile, the free disk space (in wide windows), the dark/light switch and, with sign-in on, Sign out. Each page keeps its status and buttons in the bottom bar.

## Find something

| Page | What it does |
|---|---|
| **Video search** | Search YouTube for videos. Results stream in as they arrive (up to 10000). Open the filter panel to let YouTube filter by upload date, length and features or order by views, and to filter the results by duration, views and title (text, or `/regex/`). Click a column header to sort. |
| **Playlist search** | Search for playlists, then click one to list its videos in the panel on the right. |
| **Channel search** | Search for channels, then click one to list its videos. "Search in channel" in the panel searches inside that channel. |
| **Paste URL** | Paste a YouTube link: a search, playlist or channel lists its videos; a video, Short, live or `youtu.be` link opens that video's formats. Not supported yet: a channel's Playlists tab, searches filtered to Shorts, playlists or channels, mixes, YouTube Music. |

Results stay when you switch pages; a reload clears them. Stop ends a running search.

## Download

1. Click a video's title in any result list, or open **Formats** and paste a video id or link.
2. The Formats page lists the video's downloadable audio and video streams with quality, codec and size. Click a row to pick it, click again to clear it. Pick one video stream, one audio stream, or one of each (they are merged into one file). If the current profile has download defaults (see Profiles), some rows are already picked when the page opens; change them as you like.
3. **Queue download** in the bottom bar. The download runs in the background on the server; you can leave the page.

Open **Downloaded files** to follow your downloads: a Downloads section lists each queued, running, finished or failed download, with the running one's percent, size, speed and time left (for a video + audio download, `file 1 of 2` is the video and `file 2 of 2` the audio). A failed download shows the first line of its error; hover it for the whole error. When a download finishes, the file list refreshes by itself. A download queued in another tab while the page is open shows after **Refresh**.

An admin can drop every waiting download at once with **Clear queue** in the top bar, next to the disk space (on a phone, at the end of the page menu). It asks first ("Drop 2 waiting downloads? The one downloading now finishes."); the download running now still finishes, and the dropped ones leave the Downloads section. The button is greyed out while nothing waits.

Files land in the download folder as:

```
<videoId>/<merge|video|audio>/<quality>-<formatId>/<title>.[<videoId>].<ext>
<videoId>/description.md
<videoId>/manifest.json
```

## Play and manage files

- **Downloaded files** lists every file in the download folder, newest first. Sort by clicking a header; filter by type, size and download dates. **Play** opens the player, **Delete** removes one file after asking. **Remove empty folders** (bottom bar) cleans up folders left empty by deletes. Only an admin sees Delete and Remove empty folders; every user lists and plays. Tick **Group by video** to see the files under each video folder, with the size of the whole folder (info files included); files outside a video folder come last under "Other files". The choice is saved on your current profile.
- **Player** plays video or audio from the server in the browser, with seeking.

Only an admin can delete files or remove empty folders.

## Profiles

A profile is a named set of preferences for one person or use (e.g. "Kids"). Pick the current one from the profile button in the top bar; the browser remembers it. **Manage profiles** in the same menu adds, renames and deletes them. Each profile has its own colour theme (see below), its own download defaults and its own search defaults.

On **Manage profiles** each profile can say what the Formats page picks for you: **Audio only**, **Video only** or **Video + audio**; a maximum height (e.g. 720p: the best video up to 720p, or the smallest one above if the video has nothing that low); and **MP4** or **WebM** (an MP4 video comes with an M4A audio, which plays almost everywhere). **No preselection** picks nothing, as before.

Under **Search defaults** each profile can also say what Video search starts with: when uploaded, the length, the order and the features (Live, HD, Subtitles, 4K), and how the video lists are sorted (also the videos of a playlist or a channel), e.g. newest first. They are put on the page when you open the app and when you switch profile; filters you change by hand stay until then. Live cannot go together with a length.

## Themes

The coloured dot in the top bar picks a colour theme for the current profile (Azure, Green, Rose, Violet, Orange, and any an admin added); switching profile switches the colours too, in every browser. On **Manage profiles** each profile has a theme choice, where **Default** follows the install's default theme. The ☀/☾ button next to the dot still switches between dark and light, per browser. A theme picked in a browser before profiles had themes moves onto the current profile once.

**Themes** (menu, admins only, also without sign-in): enable and disable themes, make one the default for everyone, add an own theme from a name and two colours, delete own themes. The default theme can be neither disabled nor deleted. A profile whose theme was disabled or deleted shows the default; enabling the theme again brings it back.

## Sign-in and users

Only with `AUTH_MODE=local` (see [settings](settings.md#sign-in)).

- **Sign in** with e-mail and password. Five wrong passwords in a row lock the account for five minutes.
- **Create an account** on the sign-in page, when `LOCAL_SIGNUP` allows it. With `approval` the account waits for an admin to approve it; signing in before says so.
- **Users** (menu, admins only): add users and admins, approve accounts marked "Waiting for approval", enable and disable users, reset passwords, make or unmake admins. A disabled user or a reset password signs the user out at once. The owner always stays an enabled admin; an admin cannot disable themselves or remove their own admin role.
- Forgot the owner's password? Change `ADMIN_PASSWORD` in `.env.local` and run `docker compose up -d`. Other users: an admin resets it on the Users page.
