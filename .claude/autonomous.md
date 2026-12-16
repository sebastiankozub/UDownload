# Night run: owner stand-in rules

These rules apply while `.claude/night/active` exists: a night run is going (`scripts/night/night.ps1` or
the `/night` workflow) and nobody is at the keyboard. They replace every "ask the user" and "wait for
approval" step in `slice-new`, `slice-implement` and `slice-close`. Everything else in those skills, in
`CLAUDE.md` and in `.dev-flow/README.md` still holds.

## Who does what

- **The runner** (the script or the workflow) owns git, through `scripts/night/nightctl.ps1`: it creates
  the night branch, commits each slice, and parks a failed attempt on a `failed/...` branch. Agents never
  commit, switch branches, stash, merge, reset, clean or push (a hook refuses those commands). Any agent
  may run `pwsh -NoProfile -File scripts/night/nightctl.ps1 gate` to check the build and tests the way the
  runner will (allow it up to 10 minutes); its other verbs are the runner's. The gate fails on a backend
  warning that was not there when the run started, on a red test, and, when `ReelNest.Web` changed, on a
  red `ng build` or `ng test`.
- **The agents** do one phase each and hand over through files: `.dev-flow/slices/<id>/slice.md` (the slice
  itself, as in a day run) and `.claude/night/` (the runner's scratch folder, not in git).

## Deciding in the owner's place

- Approve the examples yourself once they follow the roadmap row, `domain.md`, the decisions in
  `.dev-flow/decisions/` and `CLAUDE.md`.
- An open question that changes the examples: if the roadmap row (including a "Decided before the night
  run" note from `/night-prep`), `domain.md`, a decision or `docs/dev/ideas.md` already points to an answer,
  take it. Write it under **Notes** in `slice.md` as `Decided overnight: <decision>, because <source>.` so the
  owner can check it in the morning.
- Check each example's expected result against `domain.md` and the decisions before approving it. An example
  that expects what a rule rules out costs a whole night (it can only fail): fix the example or block.
- A slice with more than about ten examples: go on only if its roadmap row already accepts the size or names
  the split. Otherwise block; do not split it yourself.
- Never decide a question that only the owner can answer. Block instead:
  - a new NuGet or npm package, a new container or compose service,
  - a new `.env` setting the row doesn't name, or a changed default,
  - who may see or do what (roles, `none` / `local` / `oidc` differences) when the row or decision 003 doesn't say,
  - anything on the "Big architecture change" list in `.dev-flow/README.md` (hard to undo, more than one
    context, an API contract, the layout of files on disk or the database, how the app is run),
  - dropping something the roadmap row promises, or a row that says "shape first" / "decide" / "spike first"
    without the answer.

## Reading

- Search with Grep first, then read only the lines you need. Do not `cat` whole files; read `domain.md`,
  `roadmap.md`, `reference.md` and `upstream-readme.md` by keyword only.
- Send independent reads and searches in one turn.
- Do not print a diff again if you have just made the change; the reviewers start from `.claude/night/diff.patch`.
- Run one test class while working (`dotnet test ReelNest.Api.Tests --filter "FullyQualifiedName~<Class>"`),
  the whole gate once at the end.

## `yt-dlp`, Docker and the running app

- Never run `yt-dlp` on the host, and never start, stop or recreate containers (`docker compose up/down`,
  `docker stop/rm/run`): one backend at a time, and it may be the owner's.
- If `docker ps` shows the `reelnest-api` container running, `slice-new` may check `yt-dlp` behaviour there
  with `docker exec`, read-only commands only (no downloads, except the one a roadmap row's "Decided before the
  night run" note allows, as it says; `--js-runtime node`, never kill a command:
  lessons). Otherwise base the examples on saved fixtures in `ReelNest.Api.Tests/Fixtures/`; block only when
  an example depends on `yt-dlp` behaviour nobody has seen yet.
- Never read or write `cookies/`, `download/` or `data/`.

## Manual checks

- What needs a running app (a screen, a click, a real download): implement it, do not fake it with a test,
  and list it under **Notes** as `Open manual check (overnight): <what to look at>`. `slice-close` closes
  the slice anyway and adds the checks to `docs/dev/manual-checks.md`; the owner does them in the morning.

## Blocking

When you cannot go on without the owner, write `.claude/night/BLOCKED.md` and stop the phase:

```markdown
# Blocked: <slice id>
Phase: <slice-new | slice-implement | review | slice-close>
Why: <one or two sentences>
Owner decides: <the question, with the options you see>
```

The runner sees the file, parks the work on a `failed/...` branch and ends the night. Do not block for
something you can fix: a red test, a warning, a review finding.

## Never, even to get green

- Change a test only to make it pass, delete a test, or switch one off (`Skip =` in xUnit, `xit`,
  `xdescribe`, `fit`, `fdescribe` in specs).
- Edit `.claude/` (skills, hooks, settings, agents, workflows, these rules), `.github/` or `scripts/night/`.
  Only `.claude/night/` is yours to write.
- Do anything the slice lists under **Out of scope**, or that the slice doesn't mention.
