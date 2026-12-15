# Hook of the night-hook-probe test agent (.claude/agents/night-hook-probe.md): records that the hook named
# in the argument fired, so scripts/night/test-hooks.ps1 and the night workflow's probe mode can check that
# agent frontmatter hooks run.
#   hook-probe.ps1 <HookEvent>   append the event (what the agent's hooks call)
#   hook-probe.ps1 -Reset        forget what was recorded
#   hook-probe.ps1 -Report       print {"ok":true,"seen":[...]} as the last line, then forget
param([string]$HookEvent, [switch]$Reset, [switch]$Report)
$root = if ($env:CLAUDE_PROJECT_DIR) { $env:CLAUDE_PROJECT_DIR } else { (Resolve-Path "$PSScriptRoot/../..").Path }
$dir = Join-Path $root '.claude/night'
$file = Join-Path $dir 'hook-probe.txt'
New-Item -ItemType Directory -Force $dir | Out-Null
if ($Reset) { Remove-Item -Force -ErrorAction SilentlyContinue $file; '{"ok":true}'; exit 0 }
if ($Report) {
    $seen = if (Test-Path $file) { @(Get-Content $file | Where-Object { $_ } | Select-Object -Unique) } else { @() }
    Remove-Item -Force -ErrorAction SilentlyContinue $file
    @{ ok = $true; seen = $seen } | ConvertTo-Json -Compress
    exit 0
}
$null = [Console]::In.ReadToEnd()
Add-Content -Path $file -Value $HookEvent -Encoding utf8
exit 0
