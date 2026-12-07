# Lessons

Read before planning a slice. One entry: what happens, and the rule.

- **Old yt-dlp finds nothing** ("n challenge solving failed", "Only images are available"). Rule: rebuild the image first.
- **"Sign in to confirm you're not a bot"** means the cookies are missing or expired, not a code bug.
- **yt-dlp writes to the cookies file.** Rule: mount `cookies` read-write.
- **Documented options may not work** (`ytsearchdate`, date filters in flat mode). Rule: try it in the container before designing on it.
- **Ports 7101/5101 are shared** by all launch profiles. Rule: run one backend at a time; a leftover local process wins over Docker on `localhost`.
