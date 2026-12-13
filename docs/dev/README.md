# Developer and agent docs

How the code works and how to work on it. For running and using the app, see the [user guide](../user/README.md); read it when a change touches installation, settings, updates or what a user sees.

| Doc | Read when |
|---|---|
| [development.md](development.md) | running, testing, migrations, Visual Studio |
| [reference.md](reference.md) | endpoints, frontend routes and screens, running details (read the section you need) |
| [known-gaps-and-bugs.md](known-gaps-and-bugs.md) | known defects and missing pieces |
| [manual-checks.md](manual-checks.md) | manual checks of closed slices still waiting for a person, with the commands for each run (dev or production, `none` or `local`) |
| [ideas.md](ideas.md) | before proposing new features (with `.dev-flow/roadmap.md`) |
| [yt-dlp/search.md](yt-dlp/search.md) | what YouTube search through `yt-dlp` can and cannot do |
| [yt-dlp/commands.md](yt-dlp/commands.md) | tried-out `yt-dlp` commands |
| [yt-dlp/help.txt](yt-dlp/help.txt), [yt-dlp/upstream-readme.md](yt-dlp/upstream-readme.md) | `yt-dlp` options (the README is large: search it) |

The workflow (slices, TDD, decisions) is in [`.dev-flow/README.md`](../../.dev-flow/README.md); architecture decisions in `.dev-flow/decisions/`.

## Keeping docs current

| When this changes | Update |
|---|---|
| an endpoint or a screen | `reference.md`; `../user/using.md` if users see it |
| a setting in `.env` | `.env.example` (a test checks it lists every setting), `.env`, `../user/settings.md` |
| install, update or a database migration users must know about | `../user/install.md` or `../user/update.md` |
| a new error a user can hit | `../user/troubleshooting.md` |
| a rule or command agents must follow | `CLAUDE.md`, one line |
