# Night run: does `night-builder` get its start note? Every call, explained

`night-builder` is the agent that writes the code in a night run. It has a small start script, `.claude/hooks/night-session-start.ps1`, that can print a short note for it: which branch the run is on, which slice is open, whether review findings are waiting, and the last lines of `night.log`. This page explains, for every way of starting a night run, whether that note gets printed and why.

The short answer: the note is printed only when `night.ps1` starts the steps (calls 1, 10 and 16). That is fine. The note is only a convenience: the workflow's prompts already tell `night-builder` the same things. The checks that keep a night run safe are the guard (it checks every command and edit) and the stop gate (it runs the tests before the agent may stop). They work in every call below. See `night-run-entry-points.md` for the tests behind this page.

## Words used on this page

- **Session.** One conversation with Claude. It has a number (the session id) and a file where everything said in it is written down (the transcript, in `~/.claude/projects/E--repos-udownload/`). Opening the desktop app or `claude` in a terminal starts a session. Running `claude -p "..."` also starts one, just without a window: it ends when Claude has printed its answer.
- **Main agent.** The one who speaks for Claude in a session from its very first moment. Normally that is Claude's ordinary default agent. If you start Claude with `--agent night-builder`, then `night-builder` is the main agent instead. The main agent is chosen when the session starts and does not change.
- **Helper (subagent).** An agent that is called in the middle of a session that is already running: by the Agent tool, or by a workflow such as `night.js`. A helper works inside that same session. It does not start a new session of its own.
- **Start bell (the SessionStart event).** Claude Code rings this bell once, at the moment a session begins. It never rings again for that session, even if the session lasts for hours. A helper that joins later hears no bell.
- **Start hook.** A script that Claude Code runs when the start bell rings. `night-session-start.ps1` is written into `night-builder`'s own file (`.claude/agents/night-builder.md`). Claude Code runs it at the bell only if `night-builder` is the main agent of that session.
- **Night mode.** The file `.claude/night/active`. `nightctl start` creates it at the beginning of every night run, and `nightctl finish` deletes it. The start hook looks for this file first, and if it is not there, it prints nothing.

## The rule, as three questions

For every call below, the answer comes from the same three questions, asked in this order.

```mermaid
flowchart TD
    Q1{"1. Does this call start a NEW session?"}
    Q1 -->|no| N1["No start bell rings.<br/>The start hook gets no chance to run."]
    Q1 -->|yes| Q2{"2. Is night-builder the MAIN agent<br/>of that new session?<br/>(only when started with --agent night-builder)"}
    Q2 -->|no| N2["The bell rings, but the start hook<br/>belongs to night-builder, not to the main agent.<br/>Nothing is printed."]
    Q2 -->|yes| Q3{"3. Is night mode on?<br/>(.claude/night/active exists)"}
    Q3 -->|no| N3["The start hook runs,<br/>sees no night mode, prints nothing."]
    Q3 -->|yes| Y["The start hook prints the note<br/>into night-builder's context."]
    classDef yes fill:#d4edda,stroke:#2e7d32,color:#000
    classDef no fill:#f8d7da,stroke:#a71d2a,color:#000
    class Y yes
    class N1,N2,N3 no
```

In the diagrams below, the yellow round box is the start bell. A green box means the note is printed, and a red box means it is not.

Where you type:
- **Terminal**: a PowerShell window, or a tab of the desktop app's Terminal panel. The two behave the same.
- **CLI**: the text box of `claude` running in a terminal.
- **Desktop**: the text box of a session in the Claude desktop app's Code tab.

---

## 1. Terminal: `pwsh scripts/night/night.ps1 -Milestone M5`

**Note printed: yes, in every `night-builder` step.**

You type this command in a plain PowerShell window. PowerShell runs the script `night.ps1`. The script itself is not Claude, so no session starts yet and no bell rings. The first thing the script does is run `nightctl start`, which switches night mode on by creating `.claude/night/active`. Then, for every step of a slice, the script starts a brand-new Claude process with `claude -p --agent night-builder` (or `night-planner` or `night-reviewer` for those steps). Each of these processes is a new session, so Claude Code rings the start bell every time. Because the command says `--agent night-builder`, `night-builder` is the main agent from the very first moment, and its start hook is attached to that bell. The hook looks for night mode, finds it switched on, and prints the note into `night-builder`'s context. In the planner and reviewer steps the bell rings too, but those agents have no start hook, so nothing is printed there, and nothing is needed.

```mermaid
flowchart TD
    A["PowerShell window"] -->|"you type: pwsh scripts/night/night.ps1 -Milestone M5"| B["night.ps1 runs<br/>(not Claude: no session, no bell)"]
    B -->|"first"| C["nightctl start<br/>night mode ON"]
    B -->|"for each builder step"| D["new process:<br/>claude -p --agent night-builder"]
    D --> E[("NEW session<br/>main agent = night-builder")]
    E --> F(["start bell rings"])
    F --> G["night-builder's start hook runs,<br/>night mode is on:<br/>NOTE PRINTED"]
    classDef yes fill:#d4edda,stroke:#2e7d32,color:#000
    classDef bell fill:#fff3cd,stroke:#b8860b,color:#000
    class G yes
    class F bell
```

Tested: yes. A probe agent started this exact way, with `night.ps1`'s flags, got its start hook.

## 2. Terminal: `claude -p "/night M5"`

**Note printed: no.** (Run with `CLAUDE_CODE_WORKFLOWS=1` set, or the Workflow tool is missing.)

You type this command in a plain PowerShell window. It starts one new Claude process without a window, and that is a new session, so the start bell rings once, right at the beginning. No `--agent` was given, so the main agent of this session is Claude's ordinary default agent, not `night-builder`. At the bell, Claude Code runs only the start hooks of that default agent and of `.claude/settings.json`, and this project has none, so nothing is printed. Only after the bell does the default agent read `/night M5`, follow the `night` skill and start the workflow `night.js`. The workflow switches night mode on with `nightctl start` and later calls `night-builder` as a helper. A helper joins the session that is already running, so no new bell rings for it, and its start hook never gets a chance to run. Even if the hook had been attached to the first bell, night mode was still off at that moment, so it would have printed nothing.

```mermaid
flowchart TD
    A["PowerShell window"] -->|"you type: claude -p '/night M5'"| B["new Claude process, no window"]
    B --> C[("NEW session<br/>main agent = default")]
    C --> D(["start bell rings, once"])
    D --> E["the default agent has no start hook:<br/>nothing printed"]
    C -->|"after the bell: the night skill"| F["workflow night.js<br/>nightctl start: night mode ON"]
    F -->|"calls night-builder"| G["night-builder joins as a helper<br/>in the SAME session: no bell"]
    G --> H["its start hook never runs:<br/>NO NOTE"]
    classDef no fill:#f8d7da,stroke:#a71d2a,color:#000
    classDef bell fill:#fff3cd,stroke:#b8860b,color:#000
    class E,H no
    class D bell
```

Tested: yes, from a terminal and from a session's shell.

## 3. Terminal: `claude -p "/night-slices M5"`

**Note printed: no.** (Also with `CLAUDE_CODE_WORKFLOWS=1`.)

You type this command in a plain PowerShell window. Like call 2, it starts one new Claude process without a window, so one new session begins and the start bell rings once. Again no `--agent` was given, so the main agent is Claude's default agent, which has no start hook, and nothing is printed at the bell. The only difference from call 2 is that `/night-slices` goes straight to the workflow `night.js`, without the `night` skill's checks first. The workflow switches night mode on and calls `night-builder` as a helper inside this same session. No bell rings for a helper, so `night-builder`'s start hook does not run. The workflow's prompt tells `night-builder` which slice to work on and which findings to fix, so nothing is missing.

```mermaid
flowchart TD
    A["PowerShell window"] -->|"you type: claude -p '/night-slices M5'"| B["new Claude process, no window"]
    B --> C[("NEW session<br/>main agent = default")]
    C --> D(["start bell rings, once"])
    D --> E["the default agent has no start hook:<br/>nothing printed"]
    C -->|"after the bell, straight to"| F["workflow night.js<br/>nightctl start: night mode ON"]
    F -->|"calls night-builder"| G["night-builder joins as a helper<br/>in the SAME session: no bell"]
    G --> H["its start hook never runs:<br/>NO NOTE"]
    classDef no fill:#f8d7da,stroke:#a71d2a,color:#000
    classDef bell fill:#fff3cd,stroke:#b8860b,color:#000
    class E,H no
    class D bell
```

Tested: yes, from a terminal and from a session's shell.

## 4. Terminal: `claude "/night M5"`, or `claude` and then typing `/night M5`

**Note printed: no.**

You type `claude` in a PowerShell window, which opens the interactive Claude CLI in that window. Opening it starts a new session, so the start bell rings at that moment. No `--agent` was given, so the main agent is the default agent, which has no start hook, and nothing is printed. Night mode is not on yet either, because no night run has started. Then `/night M5` is sent into this open session, either at once (when you wrote it after `claude`) or when you type it. From here on it is exactly call 6: the workflow runs inside this session, and `night-builder` joins as a helper, which hears no bell.

```mermaid
flowchart TD
    A["PowerShell window"] -->|"you type: claude '/night M5'"| B["Claude CLI opens in the window"]
    B --> C[("NEW session<br/>main agent = default")]
    C --> D(["start bell rings when it opens"])
    D --> E["the default agent has no start hook,<br/>night mode is off: nothing printed"]
    C -->|"/night M5 runs inside"| F["workflow night.js<br/>night mode ON"]
    F -->|"calls night-builder"| G["night-builder joins as a helper:<br/>no bell, NO NOTE"]
    classDef no fill:#f8d7da,stroke:#a71d2a,color:#000
    classDef bell fill:#fff3cd,stroke:#b8860b,color:#000
    class E,G no
    class D bell
```

Tested: not on its own. It is call 6 after the window opens.

## 5. Terminal: typing `/night M5` at the PowerShell prompt

**Note printed: no. Nothing starts at all.**

You type `/night M5` straight into a PowerShell window, without `claude` in front. PowerShell does not know any command called `/night`, so it prints an error saying the term is not recognized. Claude is never started, so there is no session. With no session, no start bell rings. With no bell, no start hook can run, and no night run has begun anyway. To start a run from a terminal, use call 1, 2, 3 or 4.

```mermaid
flowchart TD
    A["PowerShell window"] -->|"you type: /night M5"| B["PowerShell: 'not recognized' error"]
    B --> C["no Claude process<br/>no session, no bell"]
    C --> D["NOTHING RUNS"]
    classDef no fill:#f8d7da,stroke:#a71d2a,color:#000
    class D no
```

Tested: not needed.

## 6. CLI: `/night M5` typed in an open `claude` session

**Note printed: no.**

You type `/night M5` into the text box of a Claude CLI that is already open. That session started when you opened the CLI, maybe an hour ago, and its start bell rang only then. At that moment the main agent was the default agent, which has no start hook, and night mode was off. Typing `/night M5` does not start a new session: it is just your next message in the same one, so no bell rings now. The default agent follows the `night` skill, which starts the workflow `night.js`. The workflow switches night mode on and calls `night-builder` as a helper inside this session. A helper hears no bell, so `night-builder`'s start hook does not run, and the workflow's prompt gives it the facts instead.

```mermaid
flowchart TD
    A["claude CLI, opened earlier"] --> C[("session that is ALREADY running<br/>main agent = default")]
    C --> D(["start bell rang when you opened it,<br/>before any night run"])
    D --> E["no start hook for the default agent:<br/>nothing printed back then"]
    U["you type: /night M5"] -->|"just the next message:<br/>no new session, no bell"| C
    C -->|"the night skill"| F["workflow night.js<br/>night mode ON"]
    F -->|"calls night-builder"| G["night-builder joins as a helper:<br/>no bell, NO NOTE"]
    classDef no fill:#f8d7da,stroke:#a71d2a,color:#000
    classDef bell fill:#fff3cd,stroke:#b8860b,color:#000
    class E,G no
    class D bell
```

Tested: not in the CLI. It works the same way as call 12, which was tested in the desktop app.

## 7. CLI: `/night-slices M5` typed in an open `claude` session

**Note printed: no.**

You type `/night-slices M5` into the text box of a Claude CLI that is already open. Its session, and its one start bell, began when you opened the CLI, with the default agent as main agent and night mode off. Typing the command is only your next message, so no new session starts and no bell rings. `/night-slices` starts the workflow `night.js` directly, without the `night` skill. The workflow switches night mode on and calls `night-builder` as a helper inside the running session. A helper hears no bell, so its start hook does not run.

```mermaid
flowchart TD
    A["claude CLI, opened earlier"] --> C[("session that is ALREADY running<br/>main agent = default")]
    C --> D(["start bell rang when you opened it"])
    U["you type: /night-slices M5"] -->|"next message: no bell"| C
    C -->|"straight to"| F["workflow night.js<br/>night mode ON"]
    F -->|"calls night-builder"| G["night-builder joins as a helper:<br/>no bell, NO NOTE"]
    classDef no fill:#f8d7da,stroke:#a71d2a,color:#000
    classDef bell fill:#fff3cd,stroke:#b8860b,color:#000
    class G no
    class D bell
```

Tested: not in the CLI. It works the same way as call 12.

## 8. CLI: asking in words, such as "run the night for M5"

**Note printed: no.**

You write a normal request into the text box of an open Claude CLI. That is your next message in the session that is already running, so no new session starts and no bell rings. The default agent decides what to do. It is not allowed to start `/night` itself (that skill can only be started by a person), so it uses the Skill tool with `night-slices`, or the Workflow tool with `night.js`. Either way the workflow runs inside this session, switches night mode on, and calls `night-builder` as a helper. A helper hears no bell, so `night-builder`'s start hook does not run.

```mermaid
flowchart TD
    A["claude CLI, opened earlier"] --> C[("session that is ALREADY running<br/>main agent = default")]
    U["you write: run the night for M5"] -->|"next message: no bell"| C
    C -->|"the model chooses the Skill or Workflow tool<br/>(it may not start /night)"| F["workflow night.js<br/>night mode ON"]
    F -->|"calls night-builder"| G["night-builder joins as a helper:<br/>no bell, NO NOTE"]
    classDef no fill:#f8d7da,stroke:#a71d2a,color:#000
    class G no
```

Tested: not in the CLI. It works the same way as call 13.

## 9. CLI: `!claude -p "/night M5"` (bash mode), or the model running that command

**Note printed: no.**

In the Claude CLI, a message that starts with `!` is run as a shell command instead of being sent to Claude. Here, or when the model runs the same command with its shell tool, a second Claude process starts as a child of the first. This child is a separate, brand-new session with its own number and its own transcript, so a start bell rings in the child. No `--agent` was given, so the child's main agent is the default agent, which has no start hook, and nothing is printed. Inside the child, everything happens exactly as in call 2: the skill, the workflow, night mode on, and `night-builder` joining as a helper with no bell. The open CLI session around it only waits for the child to finish, and its own hooks play no part. The child inherits a few environment settings from it (such as `CLAUDECODE=1`), but they change nothing about the hooks.

```mermaid
flowchart TD
    O[("your open CLI session")] -->|"you type: !claude -p '/night M5'"| B["child Claude process"]
    B --> C[("NEW session of its own<br/>main agent = default")]
    C --> D(["start bell rings in the child"])
    D --> E["default agent, no start hook:<br/>nothing printed"]
    C -->|"night skill, then"| F["workflow night.js<br/>night mode ON"]
    F -->|"calls night-builder"| G["night-builder joins as a helper:<br/>no bell, NO NOTE"]
    classDef no fill:#f8d7da,stroke:#a71d2a,color:#000
    classDef bell fill:#fff3cd,stroke:#b8860b,color:#000
    class E,G no
    class D bell
```

Tested: not from the CLI. It works the same way as call 14, which was tested from the desktop app.

## 10. CLI: `!pwsh scripts/night/night.ps1 -Milestone M5`, or the model running it

**Note printed: yes, in every `night-builder` step.**

The `!` makes the CLI run this as a shell command, or the model runs it with its shell tool. PowerShell then runs `night.ps1` as a child of your CLI session, and from there it is exactly call 1. The script switches night mode on, then starts a brand-new Claude process with `claude -p --agent night-builder` for every builder step. Each of those is a new session with `night-builder` as its main agent, so the start bell rings and `night-builder`'s start hook runs. Night mode is on, so the hook prints the note. The open CLI session only waits for the script and takes no part in this. A night run takes hours, though, and a command run through a session's shell tool can be stopped by its time limit, so start it in the background or use a plain terminal (call 1).

```mermaid
flowchart TD
    O[("your open CLI session")] -->|"you type: !pwsh scripts/night/night.ps1 -Milestone M5"| B["night.ps1 runs as a child<br/>(not Claude: no bell)"]
    B -->|"first"| C["nightctl start: night mode ON"]
    B -->|"for each builder step"| D["new process:<br/>claude -p --agent night-builder"]
    D --> E[("NEW session<br/>main agent = night-builder")]
    E --> F(["start bell rings"])
    F --> G["start hook runs, night mode on:<br/>NOTE PRINTED"]
    classDef yes fill:#d4edda,stroke:#2e7d32,color:#000
    classDef bell fill:#fff3cd,stroke:#b8860b,color:#000
    class G yes
    class F bell
```

Tested: not from the CLI. It works the same way as call 16.

## 11. Desktop: `/night M5` typed in a session of the desktop app

**Note printed: no.**

You type `/night M5` into the text box of a session that is open in the desktop app. That session started when you opened it, and its one start bell rang then, with the default agent as main agent and night mode off. Typing the command is your next message in the same session, so no new session starts and no bell rings. The `night` skill asks its questions and starts the workflow `night.js` inside this session. The workflow switches night mode on and calls `night-builder` as a helper. A helper hears no bell, so its start hook does not run.

```mermaid
flowchart TD
    A["desktop app session, opened earlier"] --> C[("session that is ALREADY running<br/>main agent = default")]
    C --> D(["start bell rang when it opened"])
    U["you type: /night M5"] -->|"next message: no bell"| C
    C -->|"the night skill"| F["workflow night.js<br/>night mode ON"]
    F -->|"calls night-builder"| G["night-builder joins as a helper:<br/>no bell, NO NOTE"]
    classDef no fill:#f8d7da,stroke:#a71d2a,color:#000
    classDef bell fill:#fff3cd,stroke:#b8860b,color:#000
    class G no
    class D bell
```

Tested: not typed. The workflow it starts was tested as call 13.

## 12. Desktop: `/night-slices M5` typed in a session of the desktop app

**Note printed: no.**

You type `/night-slices M5` into the text box of an open desktop app session. The session and its one start bell began when you opened it, with the default agent as main agent and night mode off. Typing the command is only your next message, so no new session and no new bell. The command starts the workflow `night.js` directly, inside this session. The workflow switches night mode on and calls `night-builder` as a helper. A helper hears no bell, so its start hook does not run, and the workflow's prompt carries the facts instead.

```mermaid
flowchart TD
    A["desktop app session, opened earlier"] --> C[("session that is ALREADY running<br/>main agent = default")]
    C --> D(["start bell rang when it opened"])
    U["you type: /night-slices M5"] -->|"next message: no bell"| C
    C -->|"straight to"| F["workflow night.js<br/>night mode ON"]
    F -->|"calls night-builder"| G["night-builder joins as a helper:<br/>no bell, NO NOTE"]
    classDef no fill:#f8d7da,stroke:#a71d2a,color:#000
    classDef bell fill:#fff3cd,stroke:#b8860b,color:#000
    class G no
    class D bell
```

Tested: yes. The probe agent, started this way, got the guard and the stop gate but no start hook.

## 13. Desktop: asking in words in a session of the desktop app

**Note printed: no.**

You write a normal request, such as "run the night for M5", into an open desktop app session. That is your next message in the running session, so no new session starts and no bell rings. The model may not start `/night` itself, so it uses the Skill tool with `night-slices`, or the Workflow tool with `night.js`. The workflow runs inside this session, switches night mode on, and calls `night-builder` as a helper. A helper hears no bell, so its start hook does not run.

```mermaid
flowchart TD
    A["desktop app session, opened earlier"] --> C[("session that is ALREADY running<br/>main agent = default")]
    U["you write: run the night for M5"] -->|"next message: no bell"| C
    C -->|"the model chooses the Skill or Workflow tool"| F["workflow night.js<br/>night mode ON"]
    F -->|"calls night-builder"| G["night-builder joins as a helper:<br/>no bell, NO NOTE"]
    classDef no fill:#f8d7da,stroke:#a71d2a,color:#000
    class G no
```

Tested: yes, with both the Workflow tool and the Skill tool.

## 14. Desktop: asking the model to run `claude -p "/night M5"`

**Note printed: no.**

You ask the model in a desktop app session to run `claude -p "/night M5"`, and it runs the command with its PowerShell or Bash tool. That starts a second Claude process as a child of your session. The child is a separate, brand-new session with its own number and transcript, so a start bell rings in the child. No `--agent` was given, so the child's main agent is the default agent, which has no start hook, and nothing is printed. Inside the child everything happens as in call 2: the skill, the workflow, night mode on, and `night-builder` joining as a helper, which hears no bell. Your desktop session only waits for the child, and its own hooks play no part.

```mermaid
flowchart TD
    O[("your desktop app session")] -->|"the model's shell tool runs:<br/>claude -p '/night M5'"| B["child Claude process"]
    B --> C[("NEW session of its own<br/>main agent = default")]
    C --> D(["start bell rings in the child"])
    D --> E["default agent, no start hook:<br/>nothing printed"]
    C -->|"night skill, then"| F["workflow night.js<br/>night mode ON"]
    F -->|"calls night-builder"| G["night-builder joins as a helper:<br/>no bell, NO NOTE"]
    classDef no fill:#f8d7da,stroke:#a71d2a,color:#000
    classDef bell fill:#fff3cd,stroke:#b8860b,color:#000
    class E,G no
    class D bell
```

Tested: yes. The child got a new session id and transcript, and its probe agent got no start hook.

## 15. Desktop: asking the model to run `claude -p "/night-slices M5"`

**Note printed: no.**

You ask the model in a desktop app session to run `claude -p "/night-slices M5"`, and its shell tool starts a child Claude process. The child is a new session of its own, so a start bell rings there. Its main agent is the default agent, which has no start hook, so nothing is printed. The child goes straight to the workflow `night.js`, which switches night mode on and calls `night-builder` as a helper inside the child's session. A helper hears no bell, so `night-builder`'s start hook does not run.

```mermaid
flowchart TD
    O[("your desktop app session")] -->|"the model's shell tool runs:<br/>claude -p '/night-slices M5'"| B["child Claude process"]
    B --> C[("NEW session of its own<br/>main agent = default")]
    C --> D(["start bell rings in the child"])
    D --> E["default agent, no start hook:<br/>nothing printed"]
    C -->|"straight to"| F["workflow night.js<br/>night mode ON"]
    F -->|"calls night-builder"| G["night-builder joins as a helper:<br/>no bell, NO NOTE"]
    classDef no fill:#f8d7da,stroke:#a71d2a,color:#000
    classDef bell fill:#fff3cd,stroke:#b8860b,color:#000
    class E,G no
    class D bell
```

Tested: yes.

## 16. Desktop: asking the model to run `night.ps1` in the background

**Note printed: yes, in every `night-builder` step.**

You ask the model in a desktop app session to run `pwsh scripts/night/night.ps1 -Milestone M5`, and its shell tool starts the script as a background command. From then on it is call 1. The script switches night mode on, then starts a brand-new Claude process with `claude -p --agent night-builder` for every builder step. Each of those is a new session with `night-builder` as its main agent, so the bell rings and `night-builder`'s start hook runs and prints the note. Your desktop session only started the script and takes no part in the run. It has to be a background command, because the shell tool stops a command in the foreground after at most 10 minutes, and a night run takes hours.

```mermaid
flowchart TD
    O[("your desktop app session")] -->|"the model's shell tool runs, in the background:<br/>pwsh scripts/night/night.ps1 -Milestone M5"| B["night.ps1<br/>(not Claude: no bell)"]
    B -->|"first"| C["nightctl start: night mode ON"]
    B -->|"for each builder step"| D["new process:<br/>claude -p --agent night-builder"]
    D --> E[("NEW session<br/>main agent = night-builder")]
    E --> F(["start bell rings"])
    F --> G["start hook runs, night mode on:<br/>NOTE PRINTED"]
    classDef yes fill:#d4edda,stroke:#2e7d32,color:#000
    classDef bell fill:#fff3cd,stroke:#b8860b,color:#000
    class G yes
    class F bell
```

Tested: the agent start was tested from the desktop app's shell (the probe got its start hook). A whole run started this way has not been tested.

## 17. Desktop: a scheduled task whose prompt is `/night M5`

**Note printed: no.**

In the desktop app you can set up a scheduled task (Scheduled, in the sidebar) that runs a prompt at a set time. At that time the app opens a brand-new session, so a start bell rings. The app starts it with the default agent as main agent, which has no start hook, and night mode is still off, so nothing is printed. Then the app sends the prompt `/night M5` into that session, and from there it is call 11: the skill, the workflow, night mode on, and `night-builder` joining as a helper with no bell. Nobody is watching this session, so the `night` skill's question about `/night-prep` may wait for an answer that never comes.

```mermaid
flowchart TD
    A["desktop app, at the set time"] --> C[("NEW session<br/>main agent = default")]
    C --> D(["start bell rings when it opens"])
    D --> E["default agent, no start hook,<br/>night mode off: nothing printed"]
    C -->|"the app sends: /night M5"| F["night skill, then workflow night.js<br/>night mode ON"]
    F -->|"calls night-builder"| G["night-builder joins as a helper:<br/>no bell, NO NOTE"]
    classDef no fill:#f8d7da,stroke:#a71d2a,color:#000
    classDef bell fill:#fff3cd,stroke:#b8860b,color:#000
    class E,G no
    class D bell
```

Tested: no.

---

## Why it doesn't matter that most calls get no note

- The note only repeats facts. In the workflow, every prompt to `night-builder` already names the slice, the findings to fix and the gate command. In `night.ps1`, a retry's prompt names `.claude/night/review.md` itself.
- The checks that matter are not start hooks. The guard runs before every command and edit, and the stop gate runs the tests before the agent may stop. Both are tied to `night-builder`'s work, not to the start bell, so they run in every call above that starts a run (all but call 5), also for a helper.
- Moving the start hook into `.claude/settings.json` would not help. It would then run at the first bell of every session, when night mode is still off, so it would print nothing.
