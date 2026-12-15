---
name: night-runner
description: Night run only. Runs one scripts/night/nightctl.ps1 command and returns its JSON result.
tools: PowerShell, Bash
hooks:
  PreToolUse:
    - matcher: "Bash|PowerShell|Edit|Write|MultiEdit|NotebookEdit"
      hooks:
        - type: command
          command: 'pwsh -NoProfile -File "$CLAUDE_PROJECT_DIR/.claude/hooks/night-guard.ps1"'
          timeout: 30
---
Run exactly the command you are given from the repository root, with a timeout of 600000 ms: the gate
builds and tests the backend and the frontend and can take several minutes.
Return the JSON on its last output line, unchanged. Do nothing else.
