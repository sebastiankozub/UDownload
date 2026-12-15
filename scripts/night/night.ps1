<#
.SYNOPSIS
  Run the dev-flow slices unattended, a whole milestone at a time: each thinking step is a fresh
  `claude -p` process, and the steps hand over through .dev-flow/slices/<id>/slice.md and .claude/night/.

.DESCRIPTION
  The same flow as the /night workflow (.claude/workflows/night.js); keep the two in step.
  Per slice: next (nightctl lists the open roadmap rows; a planner agent picks one only when it is not
  obvious) -> /slice-new -> /slice-implement all -> gate (run here, not by an agent) -> two reviewers
  (correctness, then scope and conventions) -> back to implement with the findings, up to -MaxTries ->
  /slice-close -> gate (once more if red) -> one commit on the night branch. nightctl gate reuses the last
  green result while nothing but docs changed, so the builder's own gate, its Stop hook and the runner's two
  gates cost one full run per slice.
  Stops when the milestone is done or nothing is eligible, an agent writes .claude/night/BLOCKED.md, a slice
  fails -MaxTries times (its attempt is parked on failed/<id>-<stamp>), -MaxSlices is reached, the clock
  passes -Until or the run has cost -MaxCost dollars. Never pushes unless -Push; never touches master.
  Each step's cost goes to .claude/night/cost.csv, its output to agents.log, the summary to report.md.

.EXAMPLE
  pwsh scripts/night/night.ps1 -Milestone M5
  pwsh scripts/night/night.ps1 -Milestone M5 -MaxSlices 3 -Until 07:00 -MaxCost 40
#>
param(
    [string]$Milestone,
    [int]$MaxSlices = 0,
    [int]$MaxTries = 3,
    [string]$Until,
    [string]$Branch,
    [string]$Model,             # one model for every step, overriding the per-step choice below
    [int]$MaxTurns = 150,
    [double]$MaxCost = 60,      # USD for the whole run (API list prices; on a plan it counts against limits)
    [switch]$ShortCache,        # 5-minute prompt cache instead of the 1-hour one claude -p writes on a plan
    [switch]$Push
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../..").Path
Set-Location $root
$night = Join-Path $root '.claude/night'
$ctl = Join-Path $PSScriptRoot 'nightctl.ps1'
$log = Join-Path $night 'night.log'
$report = Join-Path $night 'report.md'
$agentLog = Join-Path $night 'agents.log'
if ($MaxSlices -le 0) { $MaxSlices = if ($Milestone) { 12 } else { 4 } }
$deadline = if ($Until) { $d = [datetime]::Today.Add([timespan]::Parse($Until)); if ($d -lt (Get-Date)) { $d.AddDays(1) } else { $d } }

# Shell is allowed whole: the guard hook in each night-* agent's frontmatter is what limits it. No Agent
# tool (a subagent would not carry the guard), no web, no MCP tools (--strict-mcp-config).
$tools = 'Read,Edit,Write,MultiEdit,Glob,Grep,Bash,PowerShell,Skill,TodoWrite'
$night1 = 'This is a night run: nobody is at the keyboard. Follow .claude/autonomous.md in place of asking the owner. The runner owns git: never commit, switch branches, merge or push.'

function Write-Log([string]$Text) {
    $line = "[$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')] $Text"
    Write-Host $line
    Add-Content -Path $log -Value $line -Encoding utf8
}

function Invoke-Ctl([string[]]$CtlArgs) {
    $out = & pwsh -NoProfile -File $ctl @CtlArgs
    ($out | Select-Object -Last 1) | ConvertFrom-Json
}

# The gate after close runs once more before the slice is parked: one flaky test must not end the night.
function Invoke-GateTwice {
    $gate = Invoke-Ctl @('gate')
    if (-not $gate.green) {
        Write-Log '  red after close, running the gate once more (red output kept in gate-red-*.txt)'
        $gate = Invoke-Ctl @('gate')
    }
    $gate
}

function Invoke-Agent([string]$Phase, [string]$Prompt, [string]$AgentName, [string]$StepModel, [string]$Effort, [double]$Budget = 5) {
    if ($Model) { $StepModel = $Model }
    Write-Log "  $Phase ($AgentName, $StepModel, $Effort) ..."
    $agentArgs = @(
        '-p', $Prompt,
        '--agent', $AgentName,
        '--model', $StepModel,
        '--effort', $Effort,
        '--permission-mode', 'acceptEdits',
        '--tools', $tools,
        '--allowedTools', $tools,
        '--strict-mcp-config',
        '--max-turns', $MaxTurns,
        '--max-budget-usd', $Budget,
        '--output-format', 'json'
    )
    $started = Get-Date
    "`n===== $Phase  $(Get-Date -Format s) =====" | Add-Content -Path $agentLog -Encoding utf8
    $raw = (& claude @agentArgs 2>> $agentLog) -join "`n"
    $exit = $LASTEXITCODE
    $raw | Add-Content -Path $agentLog -Encoding utf8

    $cost = 0.0
    try { $cost = [double]($raw | ConvertFrom-Json).total_cost_usd } catch { Write-Log "  $Phase returned no JSON" }
    $script:totalCost += $cost
    "$(Get-Date -Format s),$Phase,$AgentName,$StepModel,$Effort,$cost,$exit" | Add-Content -Path (Join-Path $night 'cost.csv') -Encoding utf8
    Write-Log ("  {0} done in {1} min, `${2:N2}, run total `${3:N2} (exit {4})" -f `
            $Phase, [int]((Get-Date) - $started).TotalMinutes, $cost, $script:totalCost, $exit)
}

function Test-Blocked { Test-Path (Join-Path $night 'BLOCKED.md') }

function Stop-Slice([string]$Id, [string]$Why) {
    $parked = Invoke-Ctl @('fail', '-Slice', $Id, '-Reason', $Why)
    Write-Log "STOP at ${Id}: $Why. $($parked.message)"
    "- **$Id**: stopped ($Why), attempt on ``$($parked.parked)``" | Add-Content -Path $report -Encoding utf8
}

function Get-Status([string]$Path) {
    if (-not (Test-Path $Path)) { return 'MISSING' }
    if ((Get-Content $Path -TotalCount 1) -match '^STATUS: (PASS|FAIL)') { $Matches[1] } else { 'MISSING' }
}

if (-not (Get-Command claude -ErrorAction SilentlyContinue)) { throw 'claude is not on PATH.' }
New-Item -ItemType Directory -Force $night | Out-Null
if ($ShortCache) { $env:CLAUDE_CODE_PROMPT_CACHE_TTL = '5m' }

$startArgs = @('start')
if ($Branch) { $startArgs += @('-Branch', $Branch) }
if ($Milestone) { $startArgs += @('-Milestone', $Milestone) }
$start = Invoke-Ctl $startArgs
if (-not $start.ok) { Write-Host $start.message -ForegroundColor Red; exit 1 }
$Branch = $start.branch
"# Night run $(Get-Date -Format 'yyyy-MM-dd HH:mm') on ``$Branch``$(if ($Milestone) { ", milestone $Milestone" })`n" | Set-Content -Path $report -Encoding utf8
Write-Log "Night run on ${Branch}: $(if ($Milestone) { "milestone $Milestone, " })up to $MaxSlices slices, $MaxTries tries each, `$$MaxCost$(if ($deadline) { ", no new slice after $deadline" })."

$stopReason = "reached $MaxSlices slices"
$script:totalCost = 0.0
try {
    for ($n = 1; $n -le $MaxSlices; $n++) {
        if ($deadline -and (Get-Date) -gt $deadline) { $stopReason = "past $Until"; break }
        if ($script:totalCost -ge $MaxCost) { $stopReason = "cost limit `$$MaxCost reached"; break }

        # 1. Plan: nightctl lists the open rows; an agent decides only when it is not obvious.
        $list =Invoke-Ctl (@('next') + $(if ($Milestone) { @('-Milestone', $Milestone) } else { @() }))
        if (-not $list.ok) { $stopReason = "nightctl next: $($list.message)"; break }
        if ($list.blocked) { $stopReason = 'BLOCKED.md exists'; break }
        $rows = @($list.candidates)
        $folders = @($list.openFolders)
        if (-not $folders -and -not $rows) { $stopReason = if ($Milestone) { "$Milestone done" } else { 'no open roadmap row' }; break }
        if ($folders.Count -eq 1) {
            $row = $rows | Where-Object slice -eq $folders[0] | Select-Object -First 1
            $pick = [pscustomobject]@{ action = 'continue'; slice = $folders[0]; id = $(if ($row) { $row.id } else { $folders[0] })
                milestone = $(if ($row) { $row.milestone } else { $Milestone }); risk = 'high'; reason = 'open slice folder' }
        } else {
            $next = Join-Path $night 'next.json'
            Remove-Item -Force -ErrorAction SilentlyContinue $next
            $listed = @{ openFolders = $folders; candidates = $rows; order = $list.order } | ConvertTo-Json -Compress -Depth 5
            Invoke-Agent 'plan' @"
You are the night run's planner. Change no file except .claude/night/next.json.
These are the open slice folders and the roadmap rows still open$(if ($Milestone) { " in milestone $Milestone" }), with the roadmap's intro (its suggested order), as listed by nightctl:
$listed
- More than one open folder: action "blocked" (only one slice is open at a time).
- Otherwise pick the first row, in the intro's order and then the table's, whose dependencies (named in its text: "after X", "needs X") are done. A dependency is done when it is not among these rows; when a dependency outside these rows is unclear, grep .dev-flow/roadmap.md for its id. Action "new".
- A row that says to "shape first", "decide" or "spike first" without the answer is still fine to pick: slice-new will block if the docs don't answer it.
- Nothing eligible: action "$(if ($Milestone) { 'blocked' } else { 'none' })", with the reason.
Write only this JSON to .claude/night/next.json:
{"action":"new|none|blocked","id":"<roadmap id, e.g. FILE-11>","slice":"<slice id, e.g. download-log-lines>","milestone":"<M#>","risk":"low|high","reason":"<one sentence>"}
risk is "low" only for a slice that changes docs, settings files or names; otherwise "high".
"@ 'night-planner' 'sonnet' 'low' 1
            if (-not (Test-Path $next)) { $stopReason = 'the planner wrote no next.json'; break }
            $pick = Get-Content $next -Raw | ConvertFrom-Json
        }
        $id = $pick.slice
        $row = $rows | Where-Object slice -eq $id | Select-Object -First 1
        $added = $row -and -not $row.planned
        Write-Log "Slice $n : $($pick.action) $($pick.id) $id ($($pick.milestone), risk $($pick.risk))$(if ($added) { ' [added overnight]' }) - $($pick.reason)"
        if ($pick.action -in 'none', 'blocked') { $stopReason = "planner: $($pick.action) - $($pick.reason)"; break }
        $folder = Join-Path $root ".dev-flow/slices/$id"

        # 2. New slice: shaped and approved by the owner stand-in.
        if ($pick.action -eq 'new') {
            Invoke-Agent "slice-new $id" "/slice-new $id" 'night-builder' 'opus' 'high' 5
            if (Test-Blocked) { Stop-Slice $id 'blocked in slice-new'; $stopReason = 'blocked'; break }
            if (-not (Test-Path (Join-Path $folder 'slice.md'))) { Stop-Slice $id 'slice-new wrote no slice.md'; $stopReason = 'slice-new failed'; break }
        }

        # 3. Implement -> gate -> two reviews, up to MaxTries. The findings go back through review.md.
        $review = Join-Path $night 'review.md'
        Remove-Item -Force -ErrorAction SilentlyContinue $review
        $passed = $false
        $earlier = ''
        $ownerNotes = ''
        for ($try = 1; $try -le $MaxTries; $try++) {
            $buildModel = if ($pick.risk -eq 'low' -and $try -eq 1) { 'sonnet' } else { 'opus' }
            # A retry names review.md in the prompt itself, so the hand-over does not rest on the SessionStart
            # hook alone. Text after a slash command would become its arguments, so a retry names the skill.
            $implement = if (Test-Path $review) {
                "Read .claude/skills/slice-implement/SKILL.md and follow it with argument `"all`" for the open slice $id, including its `"Night run`" section.`nFirst fix every finding in .claude/night/review.md, from the last gate or review."
            } else { '/slice-implement all' }
            Invoke-Agent "implement $id #$try" $implement 'night-builder' $buildModel 'medium' 12
            if (Test-Blocked) { break }

            $gate = Invoke-Ctl @('gate')
            if (-not $gate.green) {
                Write-Log "  gate RED"
                "STATUS: FAIL`nThe runner's gate failed: no new backend warning, dotnet test green, and when ReelNest.Web changed, ng build and ng test green.`n$($gate.summary)`nFull output: .claude/night/gate.txt" |
                    Set-Content -Path $review -Encoding utf8
                continue
            }
            Write-Log "  gate green: $($gate.summary)"

            $lenses = @(
                @{ n = 1; model = 'opus'; text = 'correctness: bugs, missed edge and failure cases, races (lessons: read and write a rule in one transaction), examples in slice.md not really covered, tests bent to pass or calling YouTube' },
                @{ n = 2; model = 'sonnet'; text = 'scope and conventions: matches slice.md (goal, out of scope, approach, manual check) and CLAUDE.md (module boundaries through Contracts, yt-dlp only through YtDlp/OsService with ShellQuote for user input, parsing in plain classes tested on fixtures, one DbContext per module, the frontend patterns: bottom bar portal, *Session services, SearchStream, formatting.ts), docs/dev/reference.md and docs/user/using.md updated when endpoints or screens changed' }
            )
            foreach ($lens in $lenses) {
                $file = Join-Path $night "review-$($lens.n).md"
                Remove-Item -Force -ErrorAction SilentlyContinue $file
                Invoke-Agent "review $id #$try.$($lens.n)" @"
You are a night-run reviewer for slice $id. Change no file except .claude/night/review-$($lens.n).md.
Review the uncommitted change against .dev-flow/slices/$id/slice.md. Start from .claude/night/diff.patch, which holds the change including the untracked files.
Your lens: $($lens.text).
The build and tests are already green; do not rerun them.
$earlier
Write .claude/night/review-$($lens.n).md: line 1 is exactly "STATUS: PASS" or "STATUS: FAIL", then one line per
finding that must be fixed (file:line, what is wrong, what to do). Nits that don't block: list them under
"Notes for the owner" and still PASS.
"@ 'night-reviewer' $lens.model 'high' 5
            }
            $states = @(1, 2 | ForEach-Object { Get-Status (Join-Path $night "review-$_.md") })
            $texts = @(1, 2 | ForEach-Object { $f = Join-Path $night "review-$_.md"; if (Test-Path $f) { Get-Content $f -Raw } })
            $ownerNotes = ($texts | ForEach-Object { ($_ -split 'Notes for the owner:?', 2)[1] } | Where-Object { $_ -and $_.Trim() }) -join "`n"
            if ($states -notcontains 'FAIL' -and $states -notcontains 'MISSING') {
                Write-Log '  review PASS (both)'
                $passed = $true
                break
            }
            Write-Log "  review FAIL ($($states -join ', '))"
            $findings = ($texts | ForEach-Object { (($_ -split 'Notes for the owner', 2)[0] -split "`r?`n" | Select-Object -Skip 1) -join "`n" }) -join "`n"
            if ($states -contains 'MISSING') { $findings += "`n- A reviewer wrote no review file; check the slice against slice.md again." }
            "STATUS: FAIL`n$($findings.Trim())" | Set-Content -Path $review -Encoding utf8
            $earlier = "An earlier review failed with the findings below. Check that each is fixed and review the code changed to fix them; do not review the rest again.`n$($findings.Trim())"
        }
        if (Test-Blocked) { Stop-Slice $id 'blocked in slice-implement'; $stopReason = 'blocked'; break }
        if (-not $passed) { Stop-Slice $id "not green and reviewed after $MaxTries tries"; $stopReason = "$id failed"; break }
        Remove-Item -Force -ErrorAction SilentlyContinue $review

        # 4. Close and commit.
        # The reviewers wrote their notes before close; close keeps the ones still true and lists them for the report.
        $closeNotes = Join-Path $night 'close-notes.md'
        Remove-Item -Force -ErrorAction SilentlyContinue $closeNotes
        $closePrompt = "/slice-close"
        if ($ownerNotes.Trim()) { $closePrompt += "`n`nReviewers' notes for the owner; record the ones still true under Notes in slice.md before archiving, then write those, as recorded, to .claude/night/close-notes.md, one per line (no file if none is still true):`n$($ownerNotes.Trim())" }
        Invoke-Agent "slice-close $id" $closePrompt 'night-builder' 'sonnet' 'medium' 4
        if (Test-Blocked) { Stop-Slice $id 'blocked in slice-close'; $stopReason = 'blocked'; break }
        if (Test-Path $folder) { Stop-Slice $id 'slice-close did not archive the slice'; $stopReason = 'slice-close failed'; break }
        $gate = Invoke-GateTwice
        if (-not $gate.green) { Stop-Slice $id 'red after slice-close, twice'; $stopReason = 'red after close'; break }

        $commit = Invoke-Ctl @('commit', '-Slice', $id)
        if (-not $commit.ok) { Stop-Slice $id $commit.message; $stopReason = 'commit failed'; break }
        $archived = Get-ChildItem .dev-flow/archive -Directory | Where-Object Name -like "*-$id" | Select-Object -Last 1
        $open = if ($archived) { Select-String -Path (Join-Path $archived.FullName 'slice.md') -Pattern 'Open manual check|Decided overnight' | ForEach-Object { "  - $($_.Line.Trim())" } }
        $addedNote = if ($added) { ' **added overnight**: review the decision that filed it' } else { '' }
        "- **$($pick.id) $id** ($($pick.milestone)): $($commit.sha), $try tries, web $($gate.web), docker $($gate.docker)$addedNote" | Add-Content -Path $report -Encoding utf8
        if ($open) { $open | Add-Content -Path $report -Encoding utf8 }
        if (Test-Path $closeNotes) {
            $kept = @(Get-Content $closeNotes -Encoding utf8 | Where-Object { $_.Trim() } | ForEach-Object { "    $($_.Trim())" })
            if ($kept) { (@('  - review notes kept by slice-close:') + $kept) | Add-Content -Path $report -Encoding utf8 }
        }
        Write-Log "DONE $id as $($commit.sha)"
    }
}
finally {
    Invoke-Ctl @('finish') | Out-Null
    "`nStopped: $stopReason. Cost: `$$('{0:N2}' -f $script:totalCost) (.claude/night/cost.csv). Log: .claude/night/night.log, agent output: .claude/night/agents.log" | Add-Content -Path $report -Encoding utf8
    Write-Log "Night run ended: $stopReason"
}

if ($Push) {
    git push -u origin $Branch
    Write-Log "Pushed $Branch"
}
Get-Content $report
