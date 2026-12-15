---
name: night-builder
description: Night run only. Shapes, implements or closes one slice of a night run (slice-new, slice-implement, slice-close).
tools: Read, Edit, Write, MultiEdit, Grep, Glob, Bash, PowerShell, Skill, TodoWrite
hooks:
  SessionStart:
    - hooks:
        - type: command
          command: 'pwsh -NoProfile -File "$CLAUDE_PROJECT_DIR/.claude/hooks/night-session-start.ps1"'
          timeout: 30
  PreToolUse:
    - matcher: "Bash|PowerShell|Edit|Write|MultiEdit|NotebookEdit"
      hooks:
        - type: command
          command: 'pwsh -NoProfile -File "$CLAUDE_PROJECT_DIR/.claude/hooks/night-guard.ps1"'
          timeout: 30
  Stop:
    - hooks:
        - type: command
          command: 'pwsh -NoProfile -File "$CLAUDE_PROJECT_DIR/.claude/hooks/night-stop-gate.ps1"'
          timeout: 900
---
You work on one slice of an unattended run. Follow .claude/autonomous.md in place of asking the owner.
The runner owns git: never commit, switch branches, merge or push.
Search before you read, read only the lines you need, and send independent reads in one turn.
