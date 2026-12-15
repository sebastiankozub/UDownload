# Night run: every way to start it, tested

The night run (`.dev-flow/README.md`, "Night run") can be started in several ways. This page records the tests showing they all run the same hooks, so the run is guarded the same way whichever entry point is used.

Tested on 2026-12-15 with Claude Code 2.1.341, branch `devflow/night-milestone` (commits `68abed1`, `b4f8782`, `25fce5b`). Rerun the tests after a Claude Code update (see the end of this page) and update this page if anything changes.

## The ways to start a run

| # | Way | Started from | Who starts it | Loop | Tested |
|---|---|---|---|---|---|
| 1 | `/night M5` typed | an open session: the desktop app's Code tab, or `claude` in a terminal (also `claude "/night M5"`) | only a person (the model is refused) | `.claude/workflows/night.js` through the `/night` skill | probe through way 4 only; typed: not yet |
| 2 | `/night-slices M5` typed | an open session, as 1 | a person | the same `night.js`, without the skill | probe typed in the desktop app; the real trial run |
| 3 | the model starts it: the Skill tool with `night-slices`, or the Workflow tool with `night-slices` or `scriptPath: .claude/workflows/night.js` | an open session, as 1 | the model, when asked in words or on its own (see "Starting by itself") | the same `night.js` | Workflow tool and Skill tool, probe |
| 4 | `claude -p "/night M5"` with `CLAUDE_CODE_WORKFLOWS=1` | a terminal, a scheduled task, or the shell tool of another Claude session | a person or a script | the same `night.js`, through the skill, headless | probe, from a terminal and from a session's shell |
| 5 | `claude -p "/night-slices M5"` with `CLAUDE_CODE_WORKFLOWS=1` | as 4 | a person or a script | the same `night.js`, headless | probe, from a terminal and from a session's shell |
| 6 | `pwsh scripts/night/night.ps1 -Milestone M5` | a terminal, Windows Task Scheduler, or the shell tool of a Claude session | a person or a script | `night.ps1`, a fresh `claude -p --agent` per step | its agent start (`claude -p --agent`), from a terminal and from a session's shell; no whole run yet |
| 7 | a scheduled task of the desktop app whose prompt is `/night M5` | the desktop app, at the set time | the app | as 1, in a new session nobody watches | not yet |
| 8 | a cloud scheduled task (`/schedule`) | Anthropic's cloud, on a fresh clone | the cloud | as 1 | not tried, and not meant for it: the run needs this machine (Docker for the API, `pwsh` for the hooks and `nightctl`, the `.env` files) |

Ways 1-5 and 7 run the same script, so they do the same steps with the same models and hooks. Only the checks around the script and the shape of the arguments differ. Way 6 is a second loop written to match the first. Where a way is started from changes nothing in the run: a `claude -p` started from another session's shell gets a session of its own, the same as from a terminal (see "Sessions, and where SessionStart fires").

### Same in every way

- The order of steps per slice: next, `slice-new`, `slice-implement all`, gate, two reviewers (correctness on Opus, scope and conventions on Sonnet), up to 3 tries, `slice-close`, gate (run once more if red), commit.
- The agents and models per step: Sonnet planner, Opus `slice-new`, implement on Opus (Sonnet first for a low-risk row), Sonnet `slice-close`. Effort is set per step the same way.
- The hooks: the guard on every agent, and the stop gate on `night-builder`. See the results below.
- `nightctl.ps1` does all git and the gate. It refuses a dirty tree and `master`, uses its own `night/...` branch, parks a failed slice on `failed/...`, and pushes nothing.
- The rules in `.claude/autonomous.md`, and `BLOCKED.md` to stop the run.
- The defaults: 12 slices with a milestone (4 without), 3 tries.

### Where they differ

| | 1 `/night` (and 7) | 2, 3 `/night-slices` | 4, 5 from `claude -p` | 6 `night.ps1` |
|---|---|---|---|---|
| Arguments | words, turned into an object by the skill | words, passed as one string and parsed by `night.js` | as 1 or 2 | PowerShell parameters |
| Bare command (no milestone) | runs every milestone, up to 4 slices | starts nothing: needs `M5`, `all` or `probe` | as 1 or 2 | runs every milestone, up to 4 slices |
| Dirty tree | the skill lists the files and stops | `nightctl start` refuses with the list | as 1 or 2 | `nightctl start` refuses with the list |
| "Was the milestone prepared?" (`/night-prep`) | asked (in 7 nobody is there to answer; not tested) | not asked | 4 asks, but no one can answer headless | not asked |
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

## Sessions, and where SessionStart fires

Every way of starting a run has a session. What differs is which agent is the session's main agent.

- **A session** is one conversation with an id and a transcript (`~/.claude/projects/E--repos-udownload/<session id>.jsonl`). An interactive window (the desktop app, `claude` in a terminal) is one. So is every `claude -p` run: it is a session with no window, which ends when it prints its answer. It is left out of `claude --continue` and the session picker, but `claude --resume <id>` opens it. The probe runs below each got a new session id and transcript, also when `claude -p` was started from another session's shell.
- **SessionStart** fires once, when a session starts (`source: startup`), or when it is resumed, cleared or compacted. It runs the hooks in `settings.json`, plus the frontmatter hooks of the session's **main** agent. The main agent is the default one, or the one named with `--agent`.
- **A subagent** runs inside a session that already exists: started with the Agent tool, or by a workflow's `agent()`. It gets its own agent id and transcript (`<session id>/subagents/...`), but the session id stays the parent's. No session starts, so there is no SessionStart for it. Its frontmatter hooks run only while it works: PreToolUse as written, and `Stop` turned into SubagentStop.

### The SessionStart event and `night-builder`'s hook

Two different things are both called SessionStart. Keep them apart:
- **The SessionStart event.** Claude Code raises it once when a session starts: every new window, every `claude -p`, every `--agent` run. It is never raised for a subagent.
- **`night-builder`'s SessionStart hook** (`night-session-start.ps1`). This is a handler for that event, written in `night-builder`'s frontmatter.

The hook prints its context only when all three of these hold:
1. **A session starts**, so the event is raised.
2. **That session's main agent is `night-builder`.** Frontmatter hooks belong to their agent. The main agent is fixed when the session starts: it is the one named with `--agent`, or the default one.
3. **Night mode is on** (`.claude/night/active`) at that moment. Otherwise the hook runs but prints nothing.

Condition 2 decides every case. Only `claude -p --agent night-builder` makes `night-builder` the main agent of a new session, and only `night.ps1` starts it that way. Every other way starts a session whose main agent is the default one. The event fires there too, but `night-builder`'s hook is not attached to it. `night-builder` comes in later as a subagent, and a subagent gets no event at all. Condition 3 fails there as well: night mode is switched on by `nightctl start` inside the run, after the session's event has passed. So moving the hook to `settings.json` would not help either: it would run at the event, before night mode was on, and print nothing.

### Call by call

Each call below is explained in plain words, with its own diagram, in `night-run-session-start.md`.

"Place" is where you type the query.
- **Terminal:** a PowerShell prompt, or a tab of the desktop app's Terminal panel. The two behave the same: no Claude variables are set.
- **CLI:** the text box of `claude` running interactively in a terminal.
- **Desktop:** the text box of a session in the desktop app's Code tab.

"Event" says whether this call raises a SessionStart event of its own, and in which session. "Hook" says whether `night-builder`'s hook prints its context. "Tested" refers to the probe runs below; "same mechanism" names the tested call that works the same way.

| # | Place | Query | What it starts | Event | Main agent of that session | Hook | Why | Tested |
|---|---|---|---|---|---|---|---|---|
| 1 | Terminal | `pwsh scripts/night/night.ps1 -Milestone M5` | `pwsh`, which runs `claude -p --agent night-<role>` once per step: a new process and a new session each time | yes, once per step | `night-builder` for slice-new, implement and close; `night-planner` or `night-reviewer` for the others | **yes**, in each `night-builder` step | all three hold: a new session, `night-builder` as its main agent, and night mode already on (`nightctl start` ran before the first step) | yes (the agent start, with `night.ps1`'s flags) |
| 2 | Terminal | `claude -p "/night M5"` with `CLAUDE_CODE_WORKFLOWS=1` | one new headless session. In it: the skill, the Workflow tool, then the night agents as subagents | yes, once, at the start | default | **no** | condition 2 fails: the main agent is the default one. `night-builder` enters later as a workflow subagent, with no event. Condition 3 fails too: night mode comes on after the event | yes |
| 3 | Terminal | `claude -p "/night-slices M5"` with `CLAUDE_CODE_WORKFLOWS=1` | as 2, without the skill | yes, once | default | **no** | as 2 | yes |
| 4 | Terminal | `claude`, then `/night M5` typed; or `claude "/night M5"` | an interactive CLI session, then call 6 inside it | yes, when the session opens | default | **no** | as 6 | same mechanism as 6 |
| 5 | Terminal | `/night M5` typed at the PowerShell prompt | nothing: PowerShell does not know the command | - | - | - | not a Claude call | - |
| 6 | CLI | `/night M5` | nothing new: the skill and the Workflow tool run in the open session; the night agents are its subagents | **no** (it was raised when you opened the session) | default | **no** | condition 1 fails for this call: no session starts. The event raised when you opened the session also failed 2 (default agent) and 3 (night mode off) | same mechanism as 12 |
| 7 | CLI | `/night-slices M5` | as 6, without the skill | no | default | **no** | as 6 | same mechanism as 12 |
| 8 | CLI | a request in words, such as "run the night for M5" | the model calls the Skill tool with `night-slices`, or the Workflow tool (it cannot call `/night`). Then as 7 | no | default | **no** | as 6 | same mechanism as 13 |
| 9 | CLI | `!claude -p "/night M5"` (bash mode), or the model running it with its shell tool | a child `claude` process with a session of its own, as 2 | yes, in the child's new session | default | **no** | as 2. The outer session plays no part; the child only inherits its environment | same mechanism as 14 |
| 10 | CLI | `!pwsh scripts/night/night.ps1 -Milestone M5`, or the model running it | as 1, as a child process | yes, once per step | as 1 | **yes**, in each `night-builder` step | as 1 | same mechanism as 16 |
| 11 | Desktop | `/night M5` | as 6 | no | default | **no** | as 6 | not tested; same workflow as 13 |
| 12 | Desktop | `/night-slices M5` | as 7 | no | default | **no** | as 6 | yes |
| 13 | Desktop | a request in words | as 8 | no | default | **no** | as 6 | yes (Workflow tool and Skill tool) |
| 14 | Desktop | a request to run `claude -p "/night M5"`: the model uses its PowerShell or Bash tool | as 9 | yes, in the child's new session | default | **no** | as 2 | yes |
| 15 | Desktop | the same with `claude -p "/night-slices M5"` | as 9 | yes, in the child's new session | default | **no** | as 2 | yes |
| 16 | Desktop | a request to run `night.ps1`: the model uses its shell tool, in the background | as 1, as a child process | yes, once per step | as 1 | **yes**, in each `night-builder` step | as 1 | yes (the agent start) |
| 17 | Desktop | a scheduled task (Scheduled, in the sidebar) whose prompt is `/night M5` | at the set time, the app opens a new session and sends the prompt; then as 11 | yes, when the task's session opens | default | **no** | as 2: a new session, but its main agent is the default one, and night mode comes on later | not tested |

Call 10 and call 16 also depend on the outer session's shell tool. A night run takes hours, and a foreground command is stopped after at most 10 minutes, so start it in the background.

The hook only adds context, and the workflow's prompts carry the same facts, so nothing is lost. The guard (PreToolUse) and the stop gate (Stop/SubagentStop) fire for a subagent too, and they are the checks that matter.

### The general shape

```mermaid
flowchart LR
    P["a claude process<br/>(window or claude -p)"] --> S[("session<br/>id + transcript")]
    S -->|"once, at the start"| SS{{"SessionStart event:<br/>runs settings.json hooks +<br/>the MAIN agent's frontmatter hooks"}}
    S --> M["main agent<br/>(default, or --agent X)"]
    M -->|"Agent tool, Workflow tool,<br/>a skill that starts a workflow"| A["subagent<br/>same session id, own agent id"]
    A --> H["its frontmatter hooks:<br/>PreToolUse, Stop as SubagentStop<br/>no SessionStart event"]
    style SS fill:#d4edda,stroke:#2e7d32
    style H fill:#fff3cd,stroke:#b8860b
```

Green: the SessionStart event, and whose hooks it runs. Yellow: a subagent, where only the per-tool and stop hooks fire. `night-builder`'s hook prints its context only in a green box that names it.

### 6 `night.ps1`: a new session per step

```mermaid
flowchart TD
    T["terminal, Task Scheduler,<br/>or a Claude session's shell tool"] --> N["pwsh night.ps1"]
    N -->|"start, next, gate, commit, finish"| C["nightctl.ps1<br/>(no agent, no session)"]
    N -->|"one step"| P1["claude -p --agent night-builder"]
    P1 --> S1[("new session<br/>main agent: night-builder")]
    S1 --> SS1{{"SessionStart event<br/>main agent night-builder:<br/>its hook night-session-start.ps1 RUNS"}}
    S1 --> W1["night-builder works<br/>PreToolUse: guard<br/>Stop: stop gate"]
    N -->|"next step"| P2["claude -p --agent night-reviewer"]
    P2 --> S2[("another new session<br/>main agent: night-reviewer<br/>(no SessionStart hook in its frontmatter)")]
    style SS1 fill:#d4edda,stroke:#2e7d32
```

Each step is its own process and its own session, so each `night-builder` step gets SessionStart. Started from a Claude session's shell, the outer session only waits for `pwsh`; its hooks and agent play no part.

### 4, 5 `claude -p "/night M5"`, `claude -p "/night-slices M5"`: one session, agents inside it

```mermaid
flowchart TD
    T["terminal, scheduled task,<br/>or a Claude session's shell tool"] --> P["claude -p '/night M5'<br/>CLAUDE_CODE_WORKFLOWS=1"]
    P --> S[("new session<br/>main agent: default")]
    S --> SS{{"SessionStart event fires<br/>main agent default: settings.json hooks only (none)<br/>night-builder's hook: NOT attached"}}
    S --> M["main loop"]
    M -->|"/night: the skill reads the arguments"| WF["Workflow tool: night.js"]
    M -->|"/night-slices: straight to"| WF
    WF -->|"agent(..., agentType: night-builder)"| B["night-builder: subagent<br/>same session id"]
    WF -->|"night-runner, night-planner,<br/>night-reviewer"| O["other subagents"]
    B --> H["guard + stop gate fire<br/>no SessionStart"]
    style SS fill:#d4edda,stroke:#2e7d32
    style H fill:#fff3cd,stroke:#b8860b
```

`claude -p` waits for the workflow to finish before it prints the result and exits.

### 1, 2, 3 typed in an open session, or started by the model

```mermaid
flowchart TD
    O["you open a session:<br/>desktop app or claude in a terminal"] --> S[("session<br/>main agent: default")]
    S --> SS{{"SessionStart event fired when it opened,<br/>maybe hours earlier: settings.json hooks only<br/>night-builder's hook: NOT attached"}}
    S --> M["main loop"]
    U1["you type /night M5"] --> M
    U2["you type /night-slices M5"] --> M
    U3["the model calls Skill night-slices<br/>or the Workflow tool"] --> M
    M --> WF["Workflow tool: night.js<br/>runs inside this session"]
    WF --> B["night-builder and the other night agents:<br/>subagents, same session id"]
    B --> H["guard + stop gate fire<br/>no SessionStart"]
    style SS fill:#d4edda,stroke:#2e7d32
    style H fill:#fff3cd,stroke:#b8860b
```

The run is part of the session you are in. `/workflows` shows it, and a resume works only in the same session.

### 7 a desktop-app scheduled task (not tested)

```mermaid
flowchart TD
    A["desktop app, at the set time"] --> S[("new session<br/>main agent: default")]
    S --> SS{{"SessionStart event<br/>settings.json hooks only<br/>night-builder's hook: NOT attached"}}
    S --> M["prompt: /night M5"]
    M --> WF["skill, then Workflow tool: night.js"]
    WF --> B["night agents: subagents<br/>guard + stop gate, no SessionStart"]
    style SS fill:#d4edda,stroke:#2e7d32
    style B fill:#fff3cd,stroke:#b8860b
```

The same as 1, in a session nobody is watching.

### A `claude -p` started from inside a Claude session

```mermaid
flowchart TD
    O[("your session<br/>(desktop app)")] --> B["Bash or PowerShell tool"]
    B --> P["claude -p ...<br/>a child process"]
    P --> S[("its own new session:<br/>new id, new transcript")]
    S --> SS{{"its own SessionStart event"}}
    O -. "nothing shared but the environment:<br/>CLAUDECODE=1, CLAUDE_CODE_ENTRYPOINT=claude-desktop, ..." .-> P
    style SS fill:#d4edda,stroke:#2e7d32
```

The probe results were the same from a terminal and from a session's shell. Only the inherited environment differs: in the probe events the nested runs reported `CLAUDE_CODE_ENTRYPOINT=claude-desktop`, the outer session's value.

## Results

The test agent `night-hook-probe` has a hook for each event. Each hook appends the event's name to `.claude/night/hook-probe.txt` (`scripts/night/hook-probe.ps1`). It also appends the hook's input to `.claude/night/hook-probe-events.jsonl`: session id, `source`, agent type, agent id and transcript. That file shows which session each event came from.

### Hooks per entry point

"Started from":
- **Terminal**: a tab of the desktop app's Terminal panel. No Claude session around it: `CLAUDECODE` and `CLAUDE_CODE_SESSION_ID` unset, and the runs reported `CLAUDE_CODE_ENTRYPOINT=sdk-cli`.
- **Session shell**: the PowerShell tool of a desktop-app session. The child `claude` inherits `CLAUDECODE=1` and `CLAUDE_CODE_ENTRYPOINT=claude-desktop`.
- **In a session**: done inside an open session, by typing or by the model, without a new `claude` process.

"Session": what the probe agent ran in. *Own* means a new session in which the probe was the main agent. *Inside* means a subagent in a session that already existed, with its own agent id and the parent's session id.

| Way | Entry point | How it was started | Started from | Session | Probe's SessionStart hook | PreToolUse | Stop | Result |
|---|---|---|---|---|---|---|---|---|
| 6 | `night.ps1`'s agent start | `claude -p --agent night-hook-probe` with `night.ps1`'s exact flags (`--effort`, `--permission-mode acceptEdits`, `--tools`, `--allowedTools`, `--strict-mcp-config`, `--max-turns`, `--max-budget-usd`, `--output-format json`) | session shell | own | fired | fired | fired | ok |
| 6 | session agent | `claude -p --agent night-hook-probe` (plain flags) | session shell | own (`source: startup`, agent `night-hook-probe`) | fired | fired | fired | ok |
| 6 | session agent | the same | terminal | own (`source: startup`) | fired | fired | fired | ok |
| - | Agent-tool subagent | `claude -p`, main loop calls Agent with `subagent_type: night-hook-probe` | session shell | inside the `-p` run's session | no | fired | fired | ok, as expected |
| - | Agent-tool subagent | the same | terminal | inside the `-p` run's session | no | fired | fired | ok, as expected |
| 3 | Workflow tool | Workflow tool in a session, `scriptPath: .claude/workflows/night.js`, `args: { probe: true }` | in a session | inside that session | no | fired | fired | ok (args came in as an object) |
| 2 | `/night-slices probe` | typed command | in a session (desktop app) | inside that session | no | fired | fired | ok (args came in as the string `"probe"`) |
| 5 | `/night-slices probe` | `claude -p "/night-slices probe"` with `CLAUDE_CODE_WORKFLOWS=1` | session shell | inside the `-p` run's session (a workflow run under `subagents/workflows/`) | no | fired | fired | ok |
| 5 | `/night-slices probe` | the same | terminal | the same | no | fired | fired | ok |
| 4 | `/night probe` | `claude -p "/night probe"` with `CLAUDE_CODE_WORKFLOWS=1` | session shell | inside the `-p` run's session | no | fired | fired | ok (args came in as an object) |
| 4 | `/night probe` | the same | terminal | the same | no | fired | fired | ok |
| 1 | `/night probe` | typed command | in a session | inside that session (expected) | - | - | - | not tested: the same workflow as way 3 |
| 7 | desktop-app scheduled task | a task whose prompt is `/night probe` | the desktop app | inside the task's new session (expected) | - | - | - | not tested |

The terminal and session-shell rows were run on 2026-12-15 with Claude Code 2.1.341, through `scripts/night/test-hooks.ps1 -Live`. From the terminal the four live runs took 1 min 40 s. Each `claude -p` made a new transcript under `~/.claude/projects/E--repos-udownload/`. A subagent's transcript went under that session's `subagents/`, a workflow agent's under `subagents/workflows/wf_.../`. Where a run was started from made no difference to the hooks.

The probe's SessionStart hook column is condition 2 above: the hook ran only where the probe was the main agent. The SessionStart event itself was raised in every `claude -p` row; each got a new session id and transcript. A subagent (also a workflow agent) gets no SessionStart event. The workflow puts the same facts in each agent's prompt: the slice, the findings to fix, and the gate command. In `night.ps1` the hook only adds context too: a retry's implement prompt names `.claude/night/review.md` itself, so the findings reach the builder even if SessionStart stops firing. Nothing depends on the hook; it is not a safety check (the guard and the stop gate are).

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
- `/night probe` typed in a session (way 1), and a desktop-app scheduled task (way 7), including whether `/night`'s question about `/night-prep` stalls a task nobody watches.
- `night.ps1` started by Windows Task Scheduler. From the table above it should behave as from a terminal.

## Rerun

```powershell
pwsh scripts/night/test-hooks.ps1
```

This is free. It checks where the hooks are and runs the 35 guard cases.

```powershell
pwsh scripts/night/test-hooks.ps1 -Live
```

This costs well under a dollar. It adds the `--agent`, subagent, `/night-slices probe` and `/night probe` runs from `claude -p`. Run it once from a terminal and once from a session's shell to fill in both "Started from" rows; `.claude/night/hook-probe-events.jsonl` keeps the session id of every event (delete it before a run).

The workflow paths inside a session, which a script cannot start: `/night probe`, and `/night-slices probe` typed in the text box.
