# Lessons

Read before planning a slice. One entry: what happens, and the rule.

- **`yt-dlp` errors with a fix in CLAUDE.md** (outdated image, expired cookies). Rules beyond it: build every format-reading command so `--js-runtime node` cannot be left out (`--no-warnings` hides the error); export cookies from a private window, one search before a manual check (a browser you keep using kills them in ~30 minutes).
- **Visual Studio's Docker mode never runs the Dockerfile**: it runs the DLL built on the host in `utuberest:dev`. Rule: when a change touches projects, files the image copies, or the Dockerfile, also run `docker compose -f docker-compose.yml build`.
- **Documented `yt-dlp` options may not work** (`ytsearchdate`, date filters in flat mode). Rule: try it in the container, with the exact flags the code builds, before designing on it.
- **One backend at a time**: dev, production and Visual Studio share ports and `data\udownload.db`; a leftover container wins, blocks `up` or publishes no API ports (ECONNREFUSED). Rule: `docker ps` first, `--force-recreate` after a failed `up`.
- **A CDK virtual scroll viewport created with its page measures 0 px** (`keep-results`). Rule: when a viewport can appear with data in it, call `checkViewportSize()` after layout, as `VideoListComponent` does.
- **Killing `yt-dlp` can damage `youtube.txt`**: it rewrites the cookie file as it exits. Rule: do not stop a command that ends by itself; stop others with an interrupt first (R21).
- **Production and development compose differ** (`one-command-deploy`: the dev HTTPS port broke proxied calls; `.env` may set `AUTH_MODE=local`, `.env.dev` not). Rule: after changing compose, a proxy or the API pipeline, check both modes.
- **`yt-dlp` skips a file that already exists and still exits 0** (`download-dir`). Rule: an output path must be unique per selection (R35).
- **The browser pane's size emulation fires no `matchMedia` events and has no mobile address bar** (`ui-responsive`). Rule: check screen-size changes after a reload, and on a real phone; use `dvh` for full-height frames.
- **A rule checked on what was just read races** (`profiles`: two deletes removed the last two profiles, two creates of one name gave a 500). Rule: read and write a rule's data in one transaction (`BEGIN IMMEDIATE` on SQLite) and test it with parallel requests.
- **http and https on localhost are different sites for cookies** (`profile-switch`: an `https` API cookie stuck to the `http` page). Rule: serve the API on the page's origin (nginx, the `ng serve` proxy); test cookies in a private window.
- **A worktree has no `download\`, `cookies\` or `node_modules`; Docker runs the main checkout's build** (`clean-empty-folders`). Rule: manual checks in the main checkout; `npm ci` in a worktree.
- **EF on SQLite stores a Guid as upper-case text; `Guid.ToString()` is lower case** (`family-admin`: a login key joined to an account id in SQL matched nothing, silently). Rule: compare Guids as Guids (`Guid.Parse` the key), never as strings in a query.
- **An architecture rule about a type from an unloaded assembly passes vacuously** (`modules`: "only YtDlp uses `Process`" was green on the old code). Rule: see every boundary rule red once; match outside types by the dependency's name (`NotDependOnAnyTypesThat()`), not with `Types().That()`.
