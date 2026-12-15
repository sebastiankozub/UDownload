---
name: night-prep
description: Prepare a roadmap milestone for an unattended night run - read its open rows, list only the decisions the docs leave open (including slices too big for one night slice), ask the owner in batches, record the answers in the roadmap rows, domain.md and, for big ones, a decision file, commit, then offer /night. Use for "prepare M5 for the night", "settle M5's decisions", "night prep".
argument-hint: "<milestone, e.g. M5> [max slices]"
---

# Prepare a milestone for a night run

Milestone from the arguments: `$ARGUMENTS` (first word, `M<n>`; an optional number is the slice cap passed
to `/night` later). Without a milestone, take the first one in the roadmap's suggested order (its intro)
that still has open rows, and say so.

This is a day skill: the owner is at the keyboard. Write no code. The goal is that no night agent has to
guess or block (`.claude/autonomous.md`, "Never decide a question that only the owner can answer").

## 1. Read

- `.claude/autonomous.md` and `.dev-flow/lessons.md`.
- The open rows: `pwsh -NoProfile -File scripts/night/nightctl.ps1 next -Milestone <M#>` lists them with the
  roadmap's intro. Read the milestone's intro paragraph in `.dev-flow/roadmap.md` and the rows of open
  dependencies outside the milestone.
- The decisions the rows name (`.dev-flow/decisions/`), `domain.md` by the rows' keywords, `docs/dev/ideas.md`
  and `docs/dev/known-gaps-and-bugs.md` by keyword. Don't read them whole.
- The code and docs the rows touch, only as far as needed to see what existing behaviour already decides.
- `git status --porcelain`: note anything uncommitted; the commit in step 4 takes only the doc files.

## 2. List the gaps

Per open row, list only what the docs don't already answer. Skip a row that answers everything and say so in
one line. Look for:

- "shape first", "decide", "spike first", "or" choices left inside a row,
- who sees or does what in `none`, `local` and `oidc` mode, and as admin or member,
- new endpoints, routes and screens the night would have to name; messages a user reads,
- new `.env` settings, their names and defaults; new packages (any blocks the night) or compose services,
- `yt-dlp` behaviour nobody has tried yet (lessons: try it in the container first); offer to try it now in
  the running container and save the output as a fixture,
- a row too big for one slice (more than about ten examples, or several screens and endpoints): propose a
  split into new rows, with ids (numbers are never reused),
- manual checks that could become automated tests, and which must stay manual,
- the order inside the milestone when the table order and the "after X" notes disagree.

Don't ask about what `slice-new` can settle from an earlier decision: the night does that itself and notes it.

## 3. Ask

Use `AskUserQuestion`, at most 4 questions per batch, 2 to 4 options each. Put the recommended option first
with "(Recommended)" and the reason in its description; give names, messages and defaults verbatim in the
options so the answer can be copied into the docs. When an answer opens a follow-up, ask it in the next
batch. Stop when every gap has an answer.

## 4. Record and commit

Keep the files' encoding and CRLF line endings.

- **Roadmap rows:** append to each affected row "Decided before the night run (<date>): ..." with the answers
  that slice needs; add rows for agreed splits (mark the old row `split into X, Y`), and fix the milestone's
  order in its intro paragraph when it changed.
- **`domain.md`:** new words and rules the answers set.
- **A decision file** (`.dev-flow/templates/decision.md` to `decisions/NNN-title.md`) only for an answer on
  the "Big architecture change" list in `.dev-flow/README.md`; a decision that changes an earlier one adds
  a pointer there rather than rewriting it.
- Check `git diff --stat` touches only those docs, then commit them alone (`git add` the files by name):
  `docs: settle <milestone> decisions before the night run`, with the details in the body.

## 5. Hand over

Show the owner the decision list per row (a few lines each, no repetition of the docs), the commit, and
whether the tree is clean. Ask once whether to start `/night <milestone> <cap>`, or give the terminal
command `pwsh scripts/night/night.ps1 -Milestone <milestone>`. Start it only on a yes; `/night` checks the
clean tree itself.
