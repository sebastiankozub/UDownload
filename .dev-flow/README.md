# dev-flow

A small, file-based workflow. The files carry the context between sessions, not the chat history.

## Artifacts

| File | Answers | Changes when |
|---|---|---|
| `mvp/mvp.md` | What are we building and why | scope changes |
| `roadmap.md` | In what order, what is next | a slice starts or ends |
| `domain.md` | What do the words mean, which rules must always hold | we learn something about the domain |
| `lessons.md` | What bit us and must not happen again | a mistake costs real time |
| `slices/<id>/slice.md` | What this one change does, which tests prove it | while working on it |
| `archive/<date>-<id>/` | What was done | never (read-only) |

## Loop for one slice

Start a fresh chat session for each slice.

1. **Pick** the next slice in `roadmap.md`, copy `templates/slice.md` to `slices/<id>/slice.md`.
2. **Shape**: goal, out of scope, domain words and rules (add new ones to `domain.md`), list of examples. Agree on it before any code.
3. **TDD**, one example at a time:
   - red: write one test, run it, see it fail for the expected reason,
   - green: the simplest code that passes,
   - refactor: tidy up with tests green.
   Commit per green step or small group (`test:` / `feat:` / `refactor:`).
4. **Check by hand** in the running app (the "Manual check" list).
5. **Review** the diff (`/code-review`).
6. **Close**: tick the slice in `roadmap.md`, record lessons, move the folder to `archive/`.

## TDD: what gets a test

- **Test first**: domain rules, parsing of `yt-dlp` output (from saved JSON), building of `yt-dlp` arguments, filtering and sorting.
- **Test after, or by hand**: controllers wiring, Angular templates, Docker.
- **Never in tests**: calls to YouTube. Save real output once as a fixture.

## DDD: only as much as pays off

- Use the words from `domain.md` in code, API and UI.
- Put rules in plain C# types without `Process`, files or HTTP, so they can be tested directly.
- `yt-dlp` is an external system: its field names and flags stay inside an adapter (anti-corruption layer) and don't leak into the domain or the frontend.
- No aggregates, repositories or events until a slice actually needs them.

## Later, only when it hurts

- `slices/<id>/research.md` for slices that need investigation first.
- `decisions/NNN-title.md` for choices we keep re-discussing.
- Claude Code commands (`/slice-new`, `/slice-close`) once the loop has been run by hand a few times.
- CI that runs the tests on push.
