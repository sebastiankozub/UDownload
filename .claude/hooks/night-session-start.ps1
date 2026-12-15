# SessionStart hook of the night-builder agent when night.ps1 starts it with --agent (a subagent in the
# /night workflow gets no SessionStart; its prompt carries the same facts): during a night run, tell the
# fresh agent where the run stands, so it doesn't have to find out. What this prints goes into the agent's
# context. Outside a night run it prints nothing. Context only: night.ps1 names review.md in a retry's prompt
# too, so nothing breaks if this does not fire.
$ErrorActionPreference = 'Stop'
$root = if ($env:CLAUDE_PROJECT_DIR) { $env:CLAUDE_PROJECT_DIR } else { (Resolve-Path "$PSScriptRoot/../..").Path }
$night = Join-Path $root '.claude/night'
if (-not (Test-Path (Join-Path $night 'active'))) { exit 0 }
Set-Location $root

$branch = (git rev-parse --abbrev-ref HEAD).Trim()
$open = Get-ChildItem .dev-flow/slices -Directory -ErrorAction SilentlyContinue
"NIGHT RUN: nobody is at the keyboard. Follow .claude/autonomous.md in place of asking the owner."
"Branch: $branch (the runner owns git; never commit, switch, merge or push)."
if ($open) {
    foreach ($s in $open) {
        $md = Join-Path $s.FullName 'slice.md'
        $todo = if (Test-Path $md) { @(Select-String -Path $md -Pattern '\|\s*\[ \]\s*\|\s*$').Count } else { '?' }
        "Open slice: $($s.Name) ($todo examples not ticked), .dev-flow/slices/$($s.Name)/slice.md"
    }
} else {
    'Open slice: none.'
}
foreach ($r in 'review.md', 'review-1.md', 'review-2.md') {
    if (Test-Path (Join-Path $night $r)) { "Review findings to fix first: .claude/night/$r" }
}
$blocked = Join-Path $night 'BLOCKED.md'
if (Test-Path $blocked) { "BLOCKED.md exists: the night is stopping.`n$(Get-Content $blocked -Raw)" }
$log = Join-Path $night 'night.log'
if (Test-Path $log) { "Last runner steps:"; Get-Content $log -Tail 5 }
exit 0
