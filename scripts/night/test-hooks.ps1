<#
.SYNOPSIS
  Check the night run's hooks: they live in the night-* agents' frontmatter (.claude/agents/), not in
  .claude/settings.json, so ordinary sessions pay nothing for them.

.DESCRIPTION
  Without -Live (free, a few seconds):
    - .claude/settings.json has no hooks,
    - every night-* agent carries the guard and no SessionStart hook (what an agent needs goes in its
      prompt: a SessionStart hook would fire only where the agent is the session's main agent);
      night-builder also the stop gate,
    - the guard refuses and allows the sample tool calls below, against a scratch folder in night mode
      (this repository's .claude/night/active is never touched).
  With -Live (four short runs, Haiku agents, well under a dollar): the night-hook-probe agent shows which
  frontmatter hooks Claude Code runs, started as the session's agent (--agent, as night.ps1 does) and as a
  subagent. Expected: SessionStart, PreToolUse and Stop with --agent; PreToolUse and Stop as a subagent
  (a subagent gets no SessionStart). Then the workflow's probe mode from claude -p, started as
  "/night-slices probe" and as "/night probe": its agents must see PreToolUse and Stop.
  Run it after a Claude Code update.
  Exits 1 when anything differs.

.EXAMPLE
  pwsh scripts/night/test-hooks.ps1
  pwsh scripts/night/test-hooks.ps1 -Live
#>
param([switch]$Live)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../..").Path
Set-Location $root
$failed = 0

function Test-That([string]$Name, [bool]$Ok, [string]$Detail = '') {
    if ($Ok) { Write-Host "  ok    $Name" } else { Write-Host "  FAIL  $Name $Detail" -ForegroundColor Red; $script:failed++ }
}

Write-Host 'Where the hooks are'
$settings = Get-Content .claude/settings.json -Raw | ConvertFrom-Json
Test-That 'settings.json has no hooks (no cost in ordinary sessions)' (-not $settings.hooks)
foreach ($agent in Get-ChildItem .claude/agents -Filter 'night-*.md' | Where-Object Name -ne 'night-hook-probe.md') {
    $text = Get-Content $agent.FullName -Raw
    Test-That "$($agent.BaseName) has the guard" ($text -match 'PreToolUse:[\s\S]*night-guard\.ps1')
    Test-That "$($agent.BaseName) has no SessionStart hook" ($text -notmatch '(?m)^\s*SessionStart:')
    Test-That "$($agent.BaseName) has no Agent tool (a subagent would not carry the guard)" ($text -notmatch '(?m)^tools:.*\bAgent\b')
}
$builder = Get-Content .claude/agents/night-builder.md -Raw
Test-That 'night-builder has the stop gate' ($builder -match 'Stop:[\s\S]*night-stop-gate\.ps1')

Write-Host 'Guard decisions (2 = refused, 0 = allowed)'
$scratch = Join-Path ([IO.Path]::GetTempPath()) "night-guard-test-$PID"
New-Item -ItemType Directory -Force (Join-Path $scratch '.claude/night') | Out-Null
New-Item -ItemType File -Force (Join-Path $scratch '.claude/night/active') | Out-Null
$guard = Join-Path $root '.claude/hooks/night-guard.ps1'
$cases = @(
    @(2, 'Bash', 'git commit -m x'), @(0, 'Bash', 'git status'), @(0, 'Bash', 'git checkout -- a.cs'),
    @(2, 'Bash', 'git checkout master'), @(2, 'PowerShell', 'git push'), @(2, 'Bash', 'git reset --hard'),
    @(2, 'Bash', 'docker compose up -d api'), @(2, 'Bash', 'docker stop reelnest-api'), @(0, 'Bash', 'docker compose build'),
    @(0, 'Bash', 'docker exec reelnest-api yt-dlp --version'), @(2, 'Bash', 'yt-dlp -J abc'), @(0, 'Bash', 'grep -rn yt-dlp docs'),
    @(2, 'Bash', 'cat cookies/youtube.txt'), @(2, 'Bash', 'ls ./download/'), @(0, 'Bash', 'docker exec reelnest-api ls /home/app/downloads/'),
    @(2, 'Bash', 'rm ReelNest.Api.Tests/Foo/BarTests.cs'), @(2, 'PowerShell', 'Remove-Item ReelNest.Web/src/app/a.spec.ts'),
    @(0, 'Bash', 'rm -rf ReelNest.Web/dist'), @(2, 'Bash', 'rm -rf ReelNest.Api'),
    @(0, 'Bash', 'pwsh -NoProfile -File scripts/night/nightctl.ps1 gate'), @(0, 'Bash', 'ls ReelNest.Api.Tests/Fixtures/data/x.json'),
    @(2, 'Write', '.claude/skills/x.md', 'a'), @(2, 'Write', 'scripts/night/night.ps1', 'a'), @(0, 'Write', '.claude/night/BLOCKED.md', 'a'),
    @(2, 'Write', 'ReelNest.Api.Tests/A.cs', '[Fact(Skip = "x")]'), @(2, 'Write', 'ReelNest.Web/src/a.spec.ts', "xit('a', () => {})"),
    @(2, 'Write', 'ReelNest.Web/src/a.spec.ts', "fdescribe('a', () => {})"), @(0, 'Write', 'ReelNest.Web/src/a.spec.ts', "it('a', () => {})"),
    @(2, 'Write', 'ReelNest.Api.Tests/A.cs', ''), @(2, 'Write', 'data/reelnest.db', 'x'), @(0, 'Write', 'ReelNest.Api/X.cs', 'class X {}'),
    @(2, 'Write', '.claude/night/last-green.json', '{}'), @(2, 'PowerShell', 'Set-Content .claude/night/last-green.json x'),
    @(2, 'Bash', 'rm .claude/night/active'), @(0, 'Write', '.claude/night/close-notes.md', 'a')
)
try {
    foreach ($c in $cases) {
        $toolInput = if ($c[1] -in 'Bash', 'PowerShell') { @{ command = $c[2] } } else { @{ file_path = (Join-Path $scratch $c[2]); content = $c[3] } }
        $json = @{ tool_name = $c[1]; tool_input = $toolInput } | ConvertTo-Json -Compress
        $env:CLAUDE_PROJECT_DIR = $scratch
        $json | & pwsh -NoProfile -File $guard 2>$null | Out-Null
        $code = $LASTEXITCODE
        Remove-Item Env:CLAUDE_PROJECT_DIR
        $what = if ($c[1] -in 'Bash', 'PowerShell') { $c[2] } else { "$($c[1]) $($c[2])$(if ($c[3]) { ": $($c[3])" })" }
        Test-That "$code  $what" ($code -eq $c[0]) "(expected $($c[0]))"
    }
} finally {
    Remove-Item -Recurse -Force $scratch -ErrorAction SilentlyContinue
}

if ($Live) {
    if (-not (Get-Command claude -ErrorAction SilentlyContinue)) { throw 'claude is not on PATH.' }
    $probe = Join-Path $root '.claude/night/hook-probe.txt'
    $common = @('--model', 'haiku', '--strict-mcp-config', '--max-turns', '4')
    $runs = @(
        @{ name = 'as the session agent (--agent, like night.ps1)'; expect = @('SessionStart', 'PreToolUse', 'Stop')
            args = @('-p', 'Run this Bash command and reply with its output only: echo probe', '--agent', 'night-hook-probe', '--allowedTools', 'Bash') + $common },
        @{ name = 'as a subagent (like the /night workflow)'; expect = @('PreToolUse', 'Stop')
            args = @('-p', 'Use the Agent tool with subagent_type "night-hook-probe" and this prompt: "Run this Bash command and return its output: echo probe". Run no command yourself. Reply with its answer only.', '--allowedTools', 'Bash,Agent') + $common }
    )
    Write-Host 'Frontmatter hooks in a live run (night-hook-probe, Haiku)'
    foreach ($run in $runs) {
        Remove-Item -Force -ErrorAction SilentlyContinue $probe
        $answer = ($null | & claude @($run.args) 2>&1 | Out-String).Trim()
        $seen = if (Test-Path $probe) { @(Get-Content $probe | Where-Object { $_ } | Select-Object -Unique) } else { @() }
        $missing = @($run.expect | Where-Object { $_ -notin $seen })
        Test-That "$($run.name): $($seen -join ', ')" (-not $missing -and $answer -match 'probe') "(missing: $($missing -join ', '); answer: $answer)"
    }
    Remove-Item -Force -ErrorAction SilentlyContinue $probe

    # The workflow's probe mode, started the ways a person starts a night run from claude -p. Its result
    # (seen, ok) comes back in the answer; the workflow's agents get the permission mode below. claude -p has
    # no Workflow tool unless CLAUDE_CODE_WORKFLOWS=1: without it the model imitates the workflow by hand.
    $env:CLAUDE_CODE_WORKFLOWS = '1'
    $wf = @('--model', 'sonnet', '--strict-mcp-config', '--max-turns', '12', '--permission-mode', 'acceptEdits',
        '--allowedTools', 'Workflow,Skill,Bash,PowerShell,Read')
    $tail = ' When it has finished, reply with its result JSON only.'
    $flows = @(
        @{ name = 'workflow command: claude -p "/night-slices probe"'; prompt = "/night-slices probe" },
        @{ name = 'skill: claude -p "/night probe"'; prompt = "/night probe" }
    )
    # No plain-prompt case: asked in words to check the hooks, the model runs this script, which recurses.
    Write-Host 'The night workflow in probe mode, from claude -p (Sonnet main loop, Haiku agents)'
    foreach ($flow in $flows) {
        $answer = ($null | & claude -p "$($flow.prompt)`n`n$tail" @wf 2>&1 | Out-String).Trim()
        $ok = $answer -match '"ok"\s*:\s*true' -and $answer -match 'PreToolUse' -and $answer -match 'Stop'
        $short = ($answer -replace '\s+', ' ')
        Test-That "$($flow.name)" $ok "(answer: $($short.Substring(0, [Math]::Min(400, $short.Length))))"
    }
    Remove-Item Env:CLAUDE_CODE_WORKFLOWS
}

if ($failed) { Write-Host "$failed failed" -ForegroundColor Red; exit 1 }
Write-Host 'All passed.'
