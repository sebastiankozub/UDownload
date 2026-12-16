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

## Night run: a whole milestone unattended

The same loop, run by agents with nobody at the keyboard, one slice after another until a milestone is done. Each step is a fresh agent; they hand over through `slices/<id>/slice.md` and `.claude/night/` (scratch, not in git). `.claude/autonomous.md` replaces every "ask the owner" step: what an agent may decide (and notes as `Decided overnight`), when it blocks (`.claude/night/BLOCKED.md`), and what it never does.

1. **Prepare** (day, with the owner): `/night-prep M5` asks only the questions the docs leave open (shape-first rows, roles, settings, too-big rows to split) and commits the answers into the roadmap rows.
2. **Run**, one of two ways; both do the same steps:

   | | `/night M5` | `pwsh scripts/night/night.ps1 -Milestone M5` |
   |---|---|---|
   | Loop | `.claude/workflows/night.js` in this Claude session | PowerShell, a fresh `claude -p` per step |
   | Routine steps (start, next, gate, commit) | a Haiku agent runs `nightctl.ps1` | run directly, no tokens |
   | Cost | read the session's usage afterwards | per step in `.claude/night/cost.csv`; stops at `-MaxCost` (default $60) |
   | Extra limits | max slices, tries | also `-Until 07:00`, `-MaxTurns`, `-ShortCache`, `-Push` |
   | Watch | `/workflows` | `.claude/night/night.log`, `report.md` |

   The workflow is also the command `/night-slices M5 [max slices] [branch]` (or `all`, or `probe`): the same run (`nightctl start` still refuses a dirty tree and `master`) without `/night`'s check that the milestone was prepared and its morning report, so prefer `/night`. Bare `/night-slices` starts nothing. The model can start `/night-slices` but not `/night`. From a terminal (`claude -p "/night M5"`), a workflow needs `CLAUDE_CODE_WORKFLOWS=1` in the environment: without it `claude -p` has no Workflow tool, and the model imitates the workflow by hand instead.

   Per slice: `nightctl next` lists the open rows (a planner agent picks one only when it is not obvious) → `slice-new` → `slice-implement all` → gate → two reviewers (correctness, scope and conventions) → back to implement with their findings, up to 3 tries → `slice-close` → gate → one commit. A failed or blocked slice is parked on `failed/<id>-<stamp>` and the run stops.
3. **Morning**: read the report, the `Decided overnight` notes and anything **added overnight**; do the manual checks (`docs/dev/manual-checks.md`); merge the night branch into `master` with `git merge --no-ff`. Nothing is pushed unless `-Push`.

`scripts/night/nightctl.ps1` owns git and the gate: `start` (clean tree, branch `night/m5-<date>`, the backend's warnings as baseline), `next`, `gate` (no new backend warning, `dotnet test`; `ng build` and `ng test` in ChromeHeadless when `ReelNest.Web` changed; `docker compose build` when a Dockerfile or compose file changed and Docker runs; a green result is reused while nothing but docs changed), `commit`, `fail`, `finish`. The hooks live in the frontmatter of the `night-*` agents (`.claude/agents/`), not in `.claude/settings.json`, so ordinary sessions never run them (each one starts `pwsh`, about 0.6 s per tool call). They act only while `.claude/night/active` exists. Every night agent has `night-guard.ps1`, which refuses git, starting or stopping containers, `yt-dlp` on the host, the owner's files, switched-off tests and edits to the run's own setup. `night-builder` also has `night-stop-gate.ps1`, which keeps it working until the gate is green. No night agent has a SessionStart hook: it would fire only where the agent is the session's main agent (`night.ps1`), never for a workflow subagent, so what an agent needs goes in its prompt or its agent body, and hooks only refuse or check. Night agents have no Agent tool, since a subagent would not carry the guard. `pwsh scripts/night/test-hooks.ps1` checks where the hooks are and what the guard refuses; with `-Live` (a few cents) the `night-hook-probe` test agent shows that Claude Code still runs frontmatter hooks both ways. `/night probe` (or `/night-slices probe`) runs the same check through the workflow and changes nothing. Run them after a Claude Code update. The ways to start a run, how they differ and what was tested: [`night-run-entry-points.md`](night-run-entry-points.md).

Cost choices (from the first milestone runs in another project, about $9 a slice; none measured here yet):

- A red gate after close runs once more before the slice is parked, and every red gate is kept as `gate-red-<stamp>.txt` (one flaky test ended a night there).
- One full gate per slice: `nightctl gate` reuses its last green result while HEAD and every change outside `.dev-flow`, `docs` and `*.md` are the same, so the builder's own gate, its Stop hook, the runner's gate and the gate after close don't each run the tests again (the trial ran 4 full gates for one slice).
- One agent type per role (`.claude/agents/night-*.md`) with only the tools it needs; no MCP servers in `night.ps1`.
- Models per step: Haiku for routine steps, Sonnet for the planner, `slice-close` and the scope reviewer, Opus for `slice-new`, implement and the correctness reviewer. A row the planner marks low risk (docs, settings, names) is implemented on Sonnet first, Opus on a retry. Effort: low for routine steps and the planner, medium for implement and close, high for `slice-new` and reviews.
- The planner reads `nightctl next`'s short list, not the whole roadmap; the reviewers read one `diff.patch` written by the green gate; a retry review checks only the earlier findings and the code changed for them.
- Agents search before reading and run single test classes while working (`autonomous.md`, "Reading").
- Not done: resuming the builder's session on a retry (carries the old context, may cost more), `--bare` (skips the guard hook).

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
