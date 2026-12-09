# Lessons

Read before planning a slice. One entry: what happens, and the rule.

- **"n challenge solving failed" / "Only images are available"**: an old `yt-dlp` or a missing `--js-runtime node` (only storyboards listed, hidden by `--no-warnings`). Rule: rebuild the image first; build every format-reading command so the runtime cannot be left out.
- **"Sign in to confirm you're not a bot"**: missing or expired cookies, not a code bug. Cookies from a browser you keep using die within ~30 minutes. Rule: run one search before a manual check; export cookies from a private window and close it (`docs/COOKIES_SETUP.md`).
- **Visual Studio's Docker mode never runs the Dockerfile**: it runs the DLL built on the host in `utuberest:dev`. Rule: when a change touches projects, files the image copies, or the Dockerfile, also run `docker compose -f docker-compose.yml build`.
- **Documented `yt-dlp` options may not work** (`ytsearchdate`, date filters in flat mode). Rule: try it in the container, with the exact flags the code builds, before designing on it.
- **One backend at a time**: ports 7101/5101 are shared by every launch profile, so a leftover VS container or local process wins, or blocks `up` ("port is already allocated"); the container left by that failed `up` later runs without published ports (`app-database`). The frontend reloads itself, the backend does not. Rule: before a manual check stop other backends (`docker ps`), use `--force-recreate` after a failed `up`, restart the backend (`/swagger/v1/swagger.json` lists the parameters it knows), and restart `ng serve` after new packages or an `angular.json` change.
- **A CDK virtual scroll viewport created with its page measures 0 px** (`keep-results`). Rule: when a viewport can appear with data in it, call `checkViewportSize()` after layout, as `VideoListComponent` does.
- **Killing `yt-dlp` can damage `youtube.txt`**: it rewrites the cookie file as it exits. Rule: do not stop a command that ends by itself; stop others with an interrupt first (R21).
- **Production and development compose behave differently** (`one-command-deploy`: the dev HTTPS port broke every proxied call). Rule: after changing compose, the proxy or the API pipeline, check both modes.
- **`yt-dlp` skips a file that already exists and still exits 0** (`download-dir`). Rule: an output path must be unique per selection (R35).
- **The browser pane's size emulation fires no `matchMedia` events and has no mobile address bar** (`ui-responsive`). Rule: check screen-size changes after a reload, and on a real phone; use `dvh` for full-height frames.
- **A rule checked on what was just read races** (`profiles`: two deletes removed the last two profiles, two creates of one name gave a 500). Rule: read and write a rule's data in one transaction (`BEGIN IMMEDIATE` on SQLite) and test it with parallel requests.
- **A worktree has no `download\`, `cookies\` or `node_modules`, and Docker runs the main checkout's build** (`clean-empty-folders`). Rule: merge into the main checkout for the manual check; run `npm ci` in the worktree.
