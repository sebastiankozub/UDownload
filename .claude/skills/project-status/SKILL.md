---
name: project-status
description: Quick project-aware summary of ReelNest (endpoints, screens, YouTube access, open roadmap work, tool versions) before coding. Use for "project status", "where are we", "what's next".
---

# Project status

Use this when you need a quick project-aware summary before coding.

Review the current ReelNest repository and answer using these rules:

1. Treat `ReelNest.Api` as the main backend and `ReelNest.Web` as the main frontend.
2. Treat `yt-dlp` as the preferred YouTube integration path.
3. `YoutubeExplode` has been removed; don't suggest bringing it back.
4. Summarize:
   - implemented endpoints and its usage by frontend,
   - incomplete or placeholder endpoints,
   - frontend screens and what they currently call,
   - the current authentication approach for YouTube access (few words about cookies only if not changed last commits),
   - what comes next, from `.dev-flow/roadmap.md` (the MVP is delivered).
   - used versions of dotnet, Angular, yt-dlp and other tools.
5. Keep the answer practical and implementation-oriented.
