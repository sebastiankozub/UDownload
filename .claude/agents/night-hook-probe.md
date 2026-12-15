---
name: night-hook-probe
description: Test fixture only, never for real work. Records which of its frontmatter hooks fire; used by scripts/night/test-hooks.ps1.
tools: Bash, PowerShell
hooks:
  SessionStart:
    - hooks:
        - type: command
          command: 'pwsh -NoProfile -File "$CLAUDE_PROJECT_DIR/scripts/night/hook-probe.ps1" SessionStart'
          timeout: 30
  PreToolUse:
    - matcher: "Bash|PowerShell"
      hooks:
        - type: command
          command: 'pwsh -NoProfile -File "$CLAUDE_PROJECT_DIR/scripts/night/hook-probe.ps1" PreToolUse'
          timeout: 30
  Stop:
    - hooks:
        - type: command
          command: 'pwsh -NoProfile -File "$CLAUDE_PROJECT_DIR/scripts/night/hook-probe.ps1" Stop'
          timeout: 30
---
Run the one command you are given and return its output. Do nothing else.
