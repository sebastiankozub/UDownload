# dev-flow

A small, file-based workflow. The files carry the context between sessions, not the chat history.

## Artifacts

| File | Answers | Changes when |
|---|---|---|
| `archive/mvp.md` | What the delivered MVP required | never (read-only) |
| `roadmap.md` | In what order, what is next | a slice starts or ends |
| `domain.md` | What do the words mean, which rules must always hold | we learn something about the domain |
| `lessons.md` | What bit us and must not happen again | a mistake costs real time |
| `slices/<id>/slice.md` | What this one change does, which tests prove it | while working on it |
| `decisions/NNN-title.md` | Why the architecture is the way it is | a big change is decided |
| `archive/<date>-<id>/` | What was done | never (read-only) |
| `archive/roadmap-done.md` | Which milestones and slices are finished | a milestone ends: move its rows there |

## Loop for one slice

Start a fresh chat session for each slice. Read lazily: the open `slice.md` and `lessons.md`; from the other files only the parts the slice touches (search by keyword).

Claude Code skills in `.claude/skills/` drive it: `/slice-new` (steps 1-2), `/slice-implement` (step 3), `/slice-close` (steps 4-6).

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

## Big architecture change

Use this path instead of a single slice if any answer is yes:

- Is it hard to undo?
- Does it touch more than one context in `domain.md`?
- Does it change an API contract, the layout of files on disk, or how the app is run?
- Is it unclear what the test examples would be?

1. **Research** (read only): how it works now, what depends on it, what we don't know. Keep it in `decisions/NNN-title.research.md` if it doesn't fit in the decision.
2. **Decide**: copy `templates/decision.md` to `decisions/NNN-title.md`; agree on it before code.
3. **Spike** the biggest unknown. Throw the spike code away, keep the result in the decision.
4. **Protect**: write tests for the *current* behaviour before changing it.
5. **Slice**: add the slices to `roadmap.md`. New next to old, switch over, remove old. No long-lived branch that doesn't build.
6. **Deliver** each slice with the loop above.
7. **Clean up**: the last slice removes the old path; update `domain.md`, `docs/dev/reference.md` and, for new rules, `CLAUDE.md`.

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
- CI that runs the tests on push.
