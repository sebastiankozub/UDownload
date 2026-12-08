# Lessons

Read before planning a slice. One entry: what happens, and the rule.

- **Old yt-dlp finds nothing** ("n challenge solving failed", "Only images are available"). Rule: rebuild the image first.
- **"Sign in to confirm you're not a bot"** means the cookies are missing or expired, not a code bug. Since `search-errors` the video search page says so ("YouTube asks to sign in ...") and the container log has the `yt-dlp` stderr. Rule: before a manual check, run one search; if it fails, read the status line and `docker compose logs`.
- **Cookies exported from a browser you keep using die within ~30 minutes**: YouTube rotates the session and the exported copy goes stale. Rule: export from a private window, then close it and never use that session again (steps in `docs/COOKIES_SETUP.md`).
- **Visual Studio's Docker mode never runs the Dockerfile.** It mounts `UtubeRest/` into the `utuberest:dev` container and runs the DLL built on the host, so a working app proves nothing about the image. Rule: when a change touches projects, files the image copies, or the Dockerfile, also run `docker compose -f docker-compose.yml build`.
- **yt-dlp writes to the cookies file.** Rule: mount `cookies` read-write.
- **Documented options may not work** (`ytsearchdate`, date filters in flat mode). Rule: try it in the container before designing on it.
- **Ports 7101/5101 are shared** by all launch profiles. Rule: run one backend at a time; a leftover local process wins over Docker on `localhost`.
- **Every `yt-dlp` call that reads formats needs `--js-runtime node`.** Without it only storyboards are listed ("n challenge solving failed", hidden by `--no-warnings`) and the manifest page shows no streams, even with a current image. Rule: build `yt-dlp` commands so the runtime cannot be left out.
- **The frontend reloads itself, the backend does not.** After a change the page shows new controls while the old backend silently ignores their query parameters, which looks like a broken filter. Rule: restart the backend before a manual check; `/swagger/v1/swagger.json` shows which parameters the running one knows. Likewise `ng serve` keeps the old app after new packages or an `angular.json` change: restart it too.
- **A CDK virtual scroll viewport created together with its page measures itself as 0 px high** and then draws only its buffer rows, leaving most of the table empty (found in `keep-results`, coming back to a page with results). Rule: when a viewport can appear with data already in it (a page or panel opened again), call `checkViewportSize()` once the layout is done, as `VideoListComponent` does.
- **A container check with other flags than the real command proves little.** In `paste-url` a playlist-filtered search was tried with `--playlist-end 3` and "lists nothing"; the real command had no limit and would have kept paging. Rule: check `yt-dlp` behaviour with the exact flags the code builds.
- **Killing `yt-dlp` can damage `youtube.txt`**: it rewrites the cookie file in place as it exits, and a kill then leaves it empty or cut. Rule: do not stop a command that ends by itself; stop others with an interrupt first (R21).
