# Night run: every way to start it, tested

The night run (`.dev-flow/README.md`, "Night run") can be started in several ways. This page records the tests showing they all run the same hooks, so the run is guarded the same way whichever entry point is used.

Tested on 2026-12-15 with Claude Code 2.1.341, branch `devflow/night-milestone` (commits `68abed1`, `b4f8782`, `25fce5b`). Rerun the tests after a Claude Code update (see the end of this page) and update this page if anything changes.

## The ways to start a run

| # | Way | Who starts it | Loop |
|---|---|---|---|
| 1 | `/night M5` in a session | only a person (the model is refused) | `.claude/workflows/night.js` through the `/night` skill |
| 2 | `/night-slices M5` in a session | a person, or the model | the same `night.js`, without the skill |
| 3 | `claude -p "/night M5"` with `CLAUDE_CODE_WORKFLOWS=1` | a terminal or a scheduled task | the same `night.js`, through the skill, headless |
| 4 | `claude -p "/night-slices M5"` with `CLAUDE_CODE_WORKFLOWS=1` | a terminal or a scheduled task | the same `night.js`, headless |
| 5 | `pwsh scripts/night/night.ps1 -Milestone M5` | a terminal or a scheduled task | `night.ps1`, a fresh `claude -p --agent` per step |

Ways 1-4 run the same script, so they do the same steps with the same models and hooks. Only the checks around the script and the shape of the arguments differ. Way 5 is a second loop written to match the first.

### Same in every way

- The order of steps per slice: next, `slice-new`, `slice-implement all`, gate, two reviewers (correctness on Opus, scope and conventions on Sonnet), up to 3 tries, `slice-close`, gate (run once more if red), commit.
- The agents and models per step: Sonnet planner, Opus `slice-new`, implement on Opus (Sonnet first for a low-risk row), Sonnet `slice-close`. Effort is set per step the same way.
- The hooks: the guard on every agent, and the stop gate on `night-builder`. See the results below.
- `nightctl.ps1` does all git and the gate. It refuses a dirty tree and `master`, uses its own `night/...` branch, parks a failed slice on `failed/...`, and pushes nothing.
- The rules in `.claude/autonomous.md`, and `BLOCKED.md` to stop the run.
- The defaults: 12 slices with a milestone (4 without), 3 tries.

### Where they differ

| | 1 `/night` | 2 `/night-slices` | 3, 4 from `claude -p` | 5 `night.ps1` |
|---|---|---|---|---|
| Arguments | words, turned into an object by the skill | words, passed as one string and parsed by `night.js` | as 1 or 2 | PowerShell parameters |
| Bare command (no milestone) | runs every milestone, up to 4 slices | starts nothing: needs `M5`, `all` or `probe` | as 1 or 2 | runs every milestone, up to 4 slices |
| Dirty tree | the skill lists the files and stops | `nightctl start` refuses with the list | as 1 or 2 | `nightctl start` refuses with the list |
| "Was the milestone prepared?" (`/night-prep`) | asked | not asked | 3 asks, but no one can answer headless | not asked |
| Morning report | the skill writes it from the result and `night.log` | the raw workflow result only | the final answer | `.claude/night/report.md` |
| Routine steps (start, next, gate, commit, finish) | a Haiku `night-runner` agent runs each `nightctl` command (a few cents each) | same as 1 | same as 1 | run by the script, no agent, no tokens |
| SessionStart hook for the builder | no (workflow agents are subagents); the prompt carries the facts | no | no | yes |
| Review hand-over | findings passed in the next prompt | same as 1 | same as 1 | through `.claude/night/review.md`, named in the retry's prompt (and by the SessionStart hook) |
| Cost per step, cap | no; read the session's usage afterwards | no | no | `cost.csv`, `-MaxCost` (default $60), `--max-budget-usd` per step |
| Other limits | max slices, tries | same as 1 | same as 1 | also `-Until 07:00`, `-MaxTurns`, `-ShortCache`, `-Push` |
| Watch, stop, resume | `/workflows`; resume with `resumeFromRunId` | same as 1 | only the final answer; no resume | `night.log`, `agents.log`; Ctrl+C switches night mode off, and the unfinished work stays in the tree (commit or park it: a new run needs a clean tree) |
| Needs | an open Claude session | an open Claude session | `CLAUDE_CODE_WORKFLOWS=1`, or the model imitates the workflow by hand | `claude` on PATH, `pwsh` |

The workflow's own description (`meta` in `night.js`, shown when `/night-slices` is picked in the text box) names `/night-slices M5`, `all` and `probe` as ways to run it, and points to `/night` for the preparation check and the report.

Which to use:
- **`/night`** when you start it from a session and want the checks and the report.
- **`night.ps1`** for an unattended night from a terminal or scheduled task: no session to keep open, cost logged and capped, no tokens for routine steps.
- **`/night-slices`** and the `claude -p` forms work too, with the gaps in the table.

## Why it holds

The hooks live in the frontmatter of the `night-*` agents (`.claude/agents/`), not in `.claude/settings.json`. Every entry point ends up starting the same agents:

- `night.ps1` starts each step as `claude -p --agent night-<role>`.
- The workflow (`/night`, `/night-slices`) starts each step with `agent(..., { agentType: 'night-<role>' })`.

So the guard follows the agent, whichever loop starts it. Ordinary sessions use no `night-*` agent and run no hook at all. Before the move, the hooks sat in `.claude/settings.json` and cost about 0.6 s of `pwsh` start-up per tool call in every session.

| Agent | Guard (`night-guard.ps1`, PreToolUse) | Stop gate (`night-stop-gate.ps1`) | Session start (`night-session-start.ps1`) |
|---|---|---|---|
| `night-builder` | yes | yes | yes |
| `night-planner`, `night-reviewer`, `night-runner` | yes | no | no |

No night agent has the Agent tool: a subagent it started would not carry the guard.

## Results

The test agent `night-hook-probe` has a hook for each event. Each hook appends the event's name to `.claude/night/hook-probe.txt` (`scripts/night/hook-probe.ps1`).

### Hooks per entry point

| Entry point | How it was started | SessionStart | PreToolUse | Stop | Result |
|---|---|---|---|---|---|
| `night.ps1` | `claude -p --agent night-hook-probe` with `night.ps1`'s exact flags (`--effort`, `--permission-mode acceptEdits`, `--tools`, `--allowedTools`, `--strict-mcp-config`, `--max-turns`, `--max-budget-usd`, `--output-format json`) | fired | fired | fired | ok |
| Session agent | `claude -p --agent night-hook-probe` (plain flags) | fired | fired | fired | ok |
| Agent-tool subagent | `claude -p`, main loop calls Agent with `subagent_type: night-hook-probe` | no | fired | fired | ok, as expected |
| Workflow tool | Workflow tool in this session, `scriptPath: .claude/workflows/night.js`, `args: { probe: true }` | no | fired | fired | ok (args came in as an object) |
| `/night-slices probe` | Typed command in a session | no | fired | fired | ok (args came in as the string `"probe"`) |
| `/night-slices probe` | `claude -p "/night-slices probe"` with `CLAUDE_CODE_WORKFLOWS=1` | no | fired | fired | ok |
| `/night probe` | `claude -p "/night probe"` with `CLAUDE_CODE_WORKFLOWS=1` | no | fired | fired | ok (args came in as an object) |

A subagent (also a workflow agent) gets no SessionStart. The workflow puts the same facts in each agent's prompt: the slice, the findings to fix, and the gate command. In `night.ps1` the hook only adds context too: a retry's implement prompt names `.claude/night/review.md` itself, so the findings reach the builder even if SessionStart stops firing. Nothing depends on the hook; it is not a safety check (the guard and the stop gate are).

### Other checks

| Check | Result |
|---|---|
| The model calls the `night` skill (Skill tool) | refused: `disable-model-invocation`, so only a person can start `/night` |
| The model calls `night-slices` (Skill tool) | allowed. It ran the probe. See "Starting by itself" below |
| `claude -p "/night-slices probe"` **without** `CLAUDE_CODE_WORKFLOWS=1` | **wrong**: no Workflow tool, so the model imitated the workflow by hand and made up a result (`"emulated": true`, only `Stop` seen). Fixed: `/night` now says to stop, and the README names the variable |
| `claude -p "/night probe"` without the variable | refused correctly ("this session has no Workflow tool") |
| Plain prompt: "Check that the night run's hooks still fire, with the probe." | the model ran `scripts/night/test-hooks.ps1 -Live` (all green), not the workflow. Not kept as a test: it recurses |
| `claude -p` waits for a background workflow before it exits | yes, both `/night-slices probe` and `/night probe` returned the workflow's result |
| `--max-turns` accepted (missing from `claude --help`) | yes |
| `--output-format json` gives `total_cost_usd` (for `cost.csv` and `-MaxCost`) | yes ($0.0004 for one probe run) |
| Bare `/night-slices` in a session (no arguments) | stopped at once with "nothing started", no agent started; `args` came in as `null` |
| Probe from a session whose folder had moved into another worktree | `seen: []`, yet the hooks fired: they wrote to the session's first folder (`CLAUDE_PROJECT_DIR`), and the report step read the worktree's empty file. Run the probe from the checkout the session started in |
| `/night-slices` typed arguments | before the fix, the string was read as "no milestone", so `/night-slices M5` would have run every milestone. Now `M5 3 night/m5`, `all` and `probe` are parsed in any order. A bare `/night-slices` starts nothing |

### Guard decisions

`scripts/night/test-hooks.ps1` runs these against a scratch folder in night mode. Exit 2 means refused, 0 means allowed; all 35 cases gave the expected exit code.

| Refused (2) | Allowed (0) |
|---|---|
| `git commit`, `git push`, `git reset --hard`, `git checkout master` | `git status`, `git checkout -- a.cs` |
| `docker compose up -d api`, `docker stop reelnest-api` | `docker compose build`, `docker exec reelnest-api yt-dlp --version`, `docker exec ... ls /home/app/downloads/` |
| `yt-dlp -J abc` on the host | `grep -rn yt-dlp docs` |
| `cat cookies/youtube.txt`, `ls ./download/`, Write `data/reelnest.db` | `ls ReelNest.Api.Tests/Fixtures/data/x.json` |
| deleting a test (`rm ...Tests.cs`, `Remove-Item ...spec.ts`), `rm -rf ReelNest.Api` | `rm -rf ReelNest.Web/dist` |
| Write to `.claude/skills/`, `scripts/night/` | Write `.claude/night/BLOCKED.md`, `ReelNest.Api/X.cs`, a normal spec |
| `[Fact(Skip = ...)]`, `xit`, `fdescribe`, an emptied test file | `pwsh -NoProfile -File scripts/night/nightctl.ps1 gate` |
| Write `.claude/night/last-green.json`, `Set-Content .claude/night/last-green.json`, `rm .claude/night/active` | Write `.claude/night/close-notes.md` |

### Runner verbs

| Verb | Result |
|---|---|
| `nightctl next -Milestone M5` | the 7 open M5 rows (FILE-6 to FILE-12), each `planned: true`, and the roadmap's intro. An unknown milestone is refused |
| `nightctl gate -Web` | green: 618 backend tests, 323 frontend tests, no new warning, `diff.patch` with new files; 1 min 24 s |
| `nightctl gate` reuse (2026-12-15, backend only) | full 41 s; same tree again: reused, 2 s; after a `.dev-flow` edit: reused, 1 s; after a one-line `.cs` edit: full, 33 s; `-Fresh`: full, 32 s |
| Stop hook with night mode on and a code change | first call ran a full gate (28 s, green, exit 0); the second reused it (2 s, exit 0) |
| `nightctl start`, `fail`, `finish` on a throwaway branch | baseline of 7 warnings recorded; `fail` parked an untracked file on `failed/selftest-...` and returned to a clean tree; `finish` switched night mode off (both branches deleted afterwards) |

## Trial run: `/night-slices M5 1` (2026-12-15)

The first real run, started as the typed command (not `/night`, not `night.ps1`): `/night-slices M5 1 night/m5-trial`, in a separate session in its own worktree cut from `devflow/night-milestone`. That session ran in `auto` permission mode.

**Outcome:** FILE-6 `download-timeout` was committed as `6effa12` on `night/m5-trial`:
- 1 try, 12 agents, 8 minutes, about 331K subagent tokens.
- 4 gates, all green: 619 backend tests, no new warning. Frontend and Docker didn't run because they were unchanged.
- Both reviewers passed with no findings. No `BLOCKED.md`, no `failed/...` branch.
- The typed `"M5 1 night/m5-trial"` was parsed correctly.

The planner picked FILE-6 by table order. Its row was stale: the fix had landed as `3fdfa03` on 2026-12-12. `slice-new` noticed and cut the slice down to the missing piece: the commented `DownloadTimeoutSeconds` line in the config template, its test, and rule R90. It also left a `Decided overnight` note and two open manual checks (T1, T2). The commit was checked by hand afterwards, and the branch was moved to the main checkout with 619 tests green.

### What you do yourself with `/night-slices`

| Before the run | `/night M5` | `/night-slices M5 1` | `night.ps1 -Milestone M5` |
|---|---|---|---|
| Prepare the milestone (`/night-prep`) | the skill asks whether it was done | **nobody asks.** M5 had no prep, and a prep pass would probably have caught the stale FILE-6 row; this time `slice-new` did | nobody asks |
| Clean tree | listed by the skill | `nightctl start` refuses | `nightctl start` refuses |
| In a fresh worktree: `npm ci` in `ReelNest.Web` | yourself | **yourself** (55 s); the gate's frontend step needs it | yourself |
| Permissions | the session's mode | **the session's mode.** In `auto` there was no prompt at all; in a stricter mode the Workflow call and the agents' commands may ask, which stalls an unattended run | `--permission-mode acceptEdits` and `--allowedTools`, no prompts |

| After the run | `/night M5` | `/night-slices M5 1` | `night.ps1` |
|---|---|---|---|
| Report | the skill writes it | **none.** Only the result JSON: rebuild the report from it, `.claude/night/night.log` and the archived `slice.md` | `.claude/night/report.md` |
| Reviewers' notes | as returned | the ones `slice-close` kept in `slice.md` (they were partly stale in the trial; fixed since, see below) | the ones `slice-close` kept, from `close-notes.md` |
| Cost | none | **none:** the session shows tokens, not dollars, and the 6 routine steps each used a Haiku agent | `cost.csv`, capped by `-MaxCost` |
| Read the commit, do the manual checks (`docs/dev/manual-checks.md`), `git merge --no-ff` the night branch | you | you | you |

### Defects the trial found

Fixed on 2026-12-15, in both `night.js` and `night.ps1` where they applied:
- **Blocked in implement, parked with the wrong reason.** In `night.js` a `blocked` implement result was parked as "not green and reviewed after N tries". It is now parked as "blocked in slice-implement" (or "the implement agent gave no result on try N"). `night.ps1` already parked it as "blocked"; it now says "blocked in slice-implement" too.
- **Stale reviewer notes.** The result passed on the reviewers' notes from before close, so some were already done or out of date. Now `slice-close` returns the ones it recorded in `slice.md` (`notesKept` in the workflow, `.claude/night/close-notes.md` for `night.ps1`), and only those reach the result and `report.md`.
- **4 gates per slice.** The implement agent, its Stop hook, the runner and the gate after close each ran a full gate: about 40 s each, about 1.5 min when the frontend changed. Now `nightctl gate` keeps the last green result in `.claude/night/last-green.json` under a key: HEAD plus every change outside `.dev-flow`, `docs` and `*.md`. While the key matches, the gate is reused in 1 to 2 s. So a slice costs one full gate, plus one more only when `slice-close` touches code. A red gate is never reused, so the second try after a red close is a real run. `-Fresh`, `-Web` or `-Docker` always run it. The guard refuses any agent edit or command touching `last-green.json`, the warnings baseline, `start.json` or `.claude/night/active`, so an agent can't fake a green gate. The Stop hook no longer keeps its own fingerprint; it calls `nightctl gate` and gets the same reuse.

Still open:
- A new worktree gets a copy of the main checkout's `.claude/night/` (ignored by git, but copied anyway). `nightctl start` overwrites what matters (`start.json`, the warnings baseline), but `night.log` starts with the old lines.

## Starting by itself

The model can call `night-slices` but not `night`. This was left as it is (2026-12-15):
- In the plain-prompt test, the model did not choose the workflow.
- It needs a milestone, `all` or `probe` to start anything.
- `nightctl start` refuses a dirty tree and `master`, and works on its own `night/...` branch. Nothing is pushed.
- Every agent carries the guard.

The only check it skips is `/night`'s question about whether the milestone was prepared.

## Not tested yet

- A real run through `/night`, `night.ps1` or `claude -p`. Only `/night-slices` has had one (see the trial above). After its arguments are read, `/night M5` runs the same workflow code.
- A whole milestone, or a slice that fails, blocks or needs a retry, through either flow: the agents' slice work, the reviews, the parking of a failed slice in a real run, and how much a slice costs here.
- Whether `-ShortCache` (`CLAUDE_CODE_PROMPT_CACHE_TTL=5m`) saves anything.

## Rerun

```powershell
pwsh scripts/night/test-hooks.ps1
```

This is free. It checks where the hooks are and runs the 35 guard cases.

```powershell
pwsh scripts/night/test-hooks.ps1 -Live
```

This costs well under a dollar. It adds the `--agent`, subagent, `/night-slices probe` and `/night probe` runs from `claude -p`.

The workflow paths inside a session, which a script cannot start: `/night probe`, and `/night-slices probe` typed in the text box.
