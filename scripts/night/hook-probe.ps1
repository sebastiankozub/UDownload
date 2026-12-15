# Hook of the night-hook-probe test agent (.claude/agents/night-hook-probe.md): records that the hook named
# in the argument fired, so scripts/night/test-hooks.ps1 can check that agent frontmatter hooks run.
param([string]$HookEvent)
$root = if ($env:CLAUDE_PROJECT_DIR) { $env:CLAUDE_PROJECT_DIR } else { (Resolve-Path "$PSScriptRoot/../..").Path }
$null = [Console]::In.ReadToEnd()
$dir = Join-Path $root '.claude/night'
New-Item -ItemType Directory -Force $dir | Out-Null
Add-Content -Path (Join-Path $dir 'hook-probe.txt') -Value $HookEvent -Encoding utf8
exit 0
