---
name: night
description: Run the dev-flow unattended as a workflow, a whole milestone at a time - pick the next slice, slice-new, slice-implement, gate, two reviewers, slice-close, one commit per slice on a night branch - until the milestone is done, a slice blocks or the cap is reached. Only when the user types /night.
argument-hint: "[milestone, e.g. M5] [max slices] [branch] | probe"
disable-model-invocation: true
---

# Night run (workflow)

Arguments `$ARGUMENTS`, all optional, in any order: a milestone (`M5`: only its open roadmap rows, until it
is done), a number of slices (default 12 with a milestone, else 4) and a branch name (default:
`night/<m5->yyyy-mm-dd` from `master`, or the current branch if it is not `master`).

The same flow runs from a terminal without this session: `pwsh scripts/night/night.ps1 -Milestone M5`
(it also logs the cost of each step and stops at `-MaxCost`). `.dev-flow/README.md`, "Night run", compares them.

The Workflow tool is missing in `claude -p` unless `CLAUDE_CODE_WORKFLOWS=1` is set. Without it, say so and
stop; never imitate the workflow by hand.

`/night probe` only checks the hooks in this flow: call the Workflow tool with
`scriptPath: ".claude/workflows/night.js"` and `args: { probe: true }`, wait for it, and report `seen`
against `expected` and `ok`. It changes nothing; skip the steps below.

1. Check `git status --porcelain` is empty. If not, list the files and stop: the run needs a clean tree
   (finish or commit the open work first).
2. With a milestone, check it was prepared: its roadmap rows carry "Decided before the night run" notes, or
   the user says it needs none. If not, suggest `/night-prep <milestone>` first and ask once whether to go on.
3. Call the Workflow tool with `scriptPath: ".claude/workflows/night.js"` and
   `args: { milestone: "<M# or empty>", maxSlices: <n or omit>, maxTries: 3, branch: "<branch or empty>" }`.
   Tell the user it runs in the background and that `/workflows` shows it live.
4. When it returns, report from its result and from `.claude/night/night.log`:
   - each slice done: roadmap id, slice id, commit, tries, web and docker gate states, open manual checks,
     reviewers' notes; mark a slice with `addedOvernight` as **added overnight**, so the owner reviews the
     decision that filed it and not only its code,
   - why it stopped; if `.claude/night/BLOCKED.md` exists, quote its question for the owner,
   - the branch, that nothing was pushed or merged, and that it goes into `master` with `git merge --no-ff`
     once the owner has read it and done the manual checks (`docs/dev/manual-checks.md`).
5. If the workflow dies midway, `.claude/night/active` may be left behind: run
   `pwsh -NoProfile -File scripts/night/nightctl.ps1 finish` to switch night mode off, then offer to resume
   the workflow with `resumeFromRunId`.
