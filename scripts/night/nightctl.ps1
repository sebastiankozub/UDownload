<#
.SYNOPSIS
  The night run's git, planning and gate steps, shared by scripts/night/night.ps1, the /night workflow
  (.claude/workflows/night.js) and the Stop hook. Agents never run git themselves during a night run; the
  runner calls this script.

.DESCRIPTION
  start   [-Branch b] [-Milestone M5]  Check the tree is clean, go to the night branch (default
                                       night/<m5-|><date>), record the start commit and the backend's
                                       warnings as the baseline, switch night mode on.
  next    [-Milestone M5]              The open slice folders and the roadmap rows still open (todo, next,
                                       in progress), of one milestone or of all, with the roadmap's intro
                                       (the suggested order). Each row says whether it was in the roadmap
                                       when the run started (planned). Reads only; no tokens needed.
  gate    [-Web] [-Docker] [-Fresh]    Backend: dotnet build of ReelNest.Api.Tests (no new warning against
                                       the start's baseline) and dotnet test. Frontend, when ReelNest.Web
                                       changed or with -Web: ng build and ng test in ChromeHeadless. Docker,
                                       when a Dockerfile, compose file or ReelNest.Web/docker changed or with
                                       -Docker: docker compose build (skipped, not red, when Docker is down).
                                       Writes .night/gate.txt; a red gate is also kept as
                                       gate-red-<stamp>.txt; a green one writes diff.patch for the reviewers.
                                       A green gate is reused while nothing but docs changed (same HEAD, same
                                       change outside .dev-flow, docs and *.md): the builder's own gate, its
                                       Stop hook, the runner's gate and the gate after close then cost one
                                       full run per slice, not four. -Fresh, -Web or -Docker always run it.
  commit  -Slice id                    Commit everything as the slice's one commit (message from
                                       .night/commit-msg.txt).
  fail    -Slice id -Reason r          Park the attempt on failed/<id>-<stamp>, go back to the night branch.
  finish                               Switch night mode off.
  Every verb prints one JSON line last and exits 0 on success, 1 otherwise.
#>
param(
    [Parameter(Mandatory, Position = 0)]
    [ValidateSet('start', 'next', 'gate', 'commit', 'fail', 'finish')]
    [string]$Verb,
    [string]$Branch,
    [string]$Milestone,
    [string]$Slice,
    [string]$Reason = 'stopped',
    [switch]$Web,
    [switch]$Docker,
    [switch]$Fresh
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../..").Path
Set-Location $root
$night = Join-Path $root '.night'
New-Item -ItemType Directory -Force $night | Out-Null
$log = Join-Path $night 'night.log'
$startFile = Join-Path $night 'start.json'
$baselineFile = Join-Path $night 'warnings-baseline.txt'
$roadmapPath = '.dev-flow/roadmap.md'
$trailer = 'Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>'

function Write-NightLog([string]$Text) {
    "[$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')] $Text" | Add-Content -Path $log -Encoding utf8
}

function Out-Result([bool]$Ok, [hashtable]$Data) {
    $Data.ok = $Ok
    $Data | ConvertTo-Json -Compress -Depth 6
    if ($Ok) { exit 0 } else { exit 1 }
}

# What a gate's result depends on: HEAD and every change outside the docs (.dev-flow, docs, *.md), which no
# build or test reads. Same key, same result, so a green gate is reused instead of run again.
function Get-GateKey {
    $spec = @('.', ':(exclude).dev-flow', ':(exclude)docs', ':(exclude,glob)**/*.md')
    $files = @(git ls-files --others --exclude-standard -- $spec)
    $hashes = if ($files) { @(git hash-object -- $files) } else { @() }
    $untracked = for ($i = 0; $i -lt $files.Count; $i++) { "$($files[$i]) $($hashes[$i])" }
    $state = (@(git rev-parse HEAD) + @(git diff HEAD -- $spec 2>$null) + @($untracked)) -join "`n"
    $sha = [System.Security.Cryptography.SHA256]::Create()
    [Convert]::ToHexString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($state)))
}

# One copy of the change for the reviewers, new files included.
function Write-DiffPatch {
    $patch = git diff HEAD 2>$null | Out-String
    foreach ($file in git ls-files --others --exclude-standard) { $patch += git diff --no-index -- /dev/null $file 2>$null | Out-String }
    Set-Content -Path (Join-Path $night 'diff.patch') -Value $patch -Encoding utf8
}

function Get-Branch { (git rev-parse --abbrev-ref HEAD).Trim() }

# The backend build, rebuilt in full so that every warning shows (an incremental build hides the warnings
# of projects it skips). A warning is keyed by file, code and message, not line, so edits don't move it.
function Invoke-BackendBuild {
    $text = dotnet build ReelNest.Api.Tests --nologo --no-incremental 2>&1 | Out-String
    $ok = $LASTEXITCODE -eq 0
    $keys = @($text -split "`r?`n" | ForEach-Object {
            if ($_ -match '^\s*(.+?)\(\d+,\d+\): warning (\w+): (.+?) \[') { "$($Matches[1])|$($Matches[2])|$($Matches[3])" }
        } | Sort-Object -Unique)
    @{ ok = $ok; text = $text; warnings = $keys }
}

function Get-RoadmapRows([string[]]$Lines) {
    $milestone = ''
    foreach ($line in $Lines) {
        if ($line -match '^## (M\d+):') { $milestone = $Matches[1]; continue }
        if ($line -match '^## ') { $milestone = ''; continue }
        if (-not $milestone -or $line -notmatch '^\|') { continue }
        $cells = @($line.Trim().Trim('|').Split('|') | ForEach-Object { $_.Trim() })
        if ($cells.Count -lt 4 -or $cells[0] -notmatch '^[A-Z]+-\d+$') { continue }
        [pscustomobject]@{
            milestone = $milestone
            id        = $cells[0]
            slice     = $cells[1]
            text      = ($cells[2..($cells.Count - 2)] -join ' | ')
            status    = $cells[-1]
        }
    }
}

switch ($Verb) {
    'start' {
        $dirty = git status --porcelain
        if ($dirty) {
            Out-Result $false @{ message = "Working tree is not clean. Commit or stash first:`n$($dirty -join "`n")" }
        }
        $current = Get-Branch
        if (-not $Branch) {
            $prefix = if ($Milestone) { "$($Milestone.ToLower())-" } else { '' }
            $Branch = if ($current -in 'master', 'main') { "night/$prefix$(Get-Date -Format 'yyyy-MM-dd')" } else { $current }
        }
        if ($Branch -in 'master', 'main') { Out-Result $false @{ message = 'A night run never works on master.' } }
        if ($Branch -ne $current) {
            git show-ref --verify --quiet "refs/heads/$Branch"
            if ($LASTEXITCODE -eq 0) { git switch -q $Branch } else { git switch -q -c $Branch }
            if ($LASTEXITCODE -ne 0) { Out-Result $false @{ message = "Could not switch to $Branch." } }
        }
        foreach ($f in 'BLOCKED.md', 'review.md', 'review-1.md', 'review-2.md', 'commit-msg.txt', 'last-green.json',
            'stop-tries', 'diff.patch', 'next.json', 'close-notes.md') {
            Remove-Item -Force -ErrorAction SilentlyContinue (Join-Path $night $f)
        }
        $build = Invoke-BackendBuild
        if (-not $build.ok) { Out-Result $false @{ message = "The backend does not build on $Branch before the run; fix it first." } }
        Set-Content -Path $baselineFile -Value ($build.warnings -join "`n") -Encoding utf8
        $sha = (git rev-parse --short HEAD).Trim()
        @{ branch = $Branch; sha = $sha; milestone = $Milestone } | ConvertTo-Json -Compress | Set-Content -Path $startFile -Encoding utf8
        Set-Content -Path (Join-Path $night 'active') -Value $Branch -Encoding utf8
        Write-NightLog "START on $Branch at $sha$(if ($Milestone) { ", milestone $Milestone" }), $($build.warnings.Count) backend warnings as baseline"
        Out-Result $true @{ branch = $Branch; sha = $sha; warnings = $build.warnings.Count; message = "Night mode on, branch $Branch at $sha." }
    }

    'next' {
        $lines = Get-Content $roadmapPath -Encoding utf8
        $first = ($lines | Select-String -Pattern '^## ' | Select-Object -First 1).LineNumber
        $intro = (($lines | Select-Object -First ([Math]::Max(0, $first - 1))) -join "`n").Trim()
        $startSha = if (Test-Path $startFile) { (Get-Content $startFile -Raw | ConvertFrom-Json).sha } else { 'HEAD' }
        $planned = (git show "${startSha}:$roadmapPath" 2>$null) -join "`n"
        $rows = @(Get-RoadmapRows $lines | Where-Object { $_.status -match '^(todo|next|in progress)' })
        if ($Milestone) { $rows = @($rows | Where-Object milestone -eq $Milestone) }
        $candidates = @($rows | ForEach-Object {
                @{ milestone = $_.milestone; id = $_.id; slice = $_.slice; status = $_.status; text = $_.text
                    planned = $planned -match "\|\s*$([regex]::Escape($_.id))\s*\|" }
            })
        $open = @(Get-ChildItem .dev-flow/slices -Directory -ErrorAction SilentlyContinue | ForEach-Object Name)
        $milestoneRows = if ($Milestone) { @(Get-RoadmapRows $lines | Where-Object milestone -eq $Milestone).Count } else { -1 }
        if ($Milestone -and $milestoneRows -eq 0) { Out-Result $false @{ message = "No milestone $Milestone in $roadmapPath." } }
        Out-Result $true @{ milestone = $Milestone; openFolders = $open; candidates = $candidates; blocked = (Test-Path (Join-Path $night 'BLOCKED.md')); order = $intro }
    }

    'gate' {
        $out = Join-Path $night 'gate.txt'
        $key = Get-GateKey
        $greenFile = Join-Path $night 'last-green.json'
        if (-not ($Fresh -or $Web -or $Docker) -and (Test-Path $greenFile)) {
            $last = Get-Content $greenFile -Raw | ConvertFrom-Json
            if ($last.key -eq $key) {
                Write-DiffPatch
                Write-NightLog "GATE reused (no code changed since the last green gate) web=$($last.web) docker=$($last.docker)"
                Out-Result $true @{ green = $true; reused = $true; warnings = 0; web = $last.web; docker = $last.docker
                    summary = "$($last.summary) (reused: no code changed since the last green gate)"; log = '.night/gate.txt' }
            }
        }
        $sections = [ordered]@{}
        $problems = @()

        # Backend
        $build = Invoke-BackendBuild
        $sections['backend build'] = $build.text
        $baseline = if (Test-Path $baselineFile) { @(Get-Content $baselineFile -Encoding utf8 | Where-Object { $_ }) } else { $null }
        $newWarnings = if ($null -ne $baseline) { @($build.warnings | Where-Object { $_ -notin $baseline }) } else { @() }
        if (-not $build.ok) { $problems += 'Backend build failed.' }
        if ($newWarnings) { $problems += "New backend warnings (not in the start's baseline):`n$(($newWarnings | ForEach-Object { '  ' + ($_ -replace '\|', ': ') }) -join "`n")" }
        $testOk = $false
        $counts = ''
        if ($build.ok) {
            $test = dotnet test ReelNest.Api.Tests --no-build --nologo 2>&1 | Out-String
            $testOk = $LASTEXITCODE -eq 0
            $sections['backend test'] = $test
            $counts = ($test -split "`r?`n" | Where-Object { $_ -match '(Passed|Failed)!\s+-' } | ForEach-Object { $_.Trim() }) -join ' | '
            if (-not $testOk) { $problems += 'Backend tests failed.' }
        }

        # Frontend: only when it changed, it takes a minute or two.
        $webState = 'not run (unchanged)'
        if ($Web -or (git status --porcelain -- ReelNest.Web)) {
            Push-Location ReelNest.Web
            try {
                $ngBuild = npx ng build --configuration development 2>&1 | Out-String
                $ngBuildOk = $LASTEXITCODE -eq 0
                $sections['frontend build'] = $ngBuild
                $ngTestOk = $false
                if ($ngBuildOk) {
                    $ngTest = npx ng test --watch=false --browsers=ChromeHeadless --progress=false 2>&1 | Out-String
                    $ngTestOk = $LASTEXITCODE -eq 0
                    $sections['frontend test'] = $ngTest
                    $ngTest = $ngTest -replace "\x1b\[[0-9;]*m", ''   # Karma's colours
                    $total = ($ngTest -split "`r?`n" | Where-Object { $_ -match 'Executed \d+ of \d+' } | Select-Object -Last 1)
                    if ($total -match '(Executed \d+ of \d+.*?)(\(|$)') { $counts += " | ng: $($Matches[1].Trim())" }
                }
            } finally { Pop-Location }
            $webState = if ($ngBuildOk -and $ngTestOk) { 'green' } else { 'red' }
            if (-not $ngBuildOk) { $problems += 'Frontend build failed (npx ng build --configuration development).' }
            elseif (-not $ngTestOk) { $problems += 'Frontend tests failed (npx ng test --watch=false --browsers=ChromeHeadless).' }
        }

        # Docker image: only when what it is built from changed (lessons: VS never runs the Dockerfile).
        $dockerState = 'not run (unchanged)'
        $dockerChanged = git status --porcelain -- 'ReelNest.Api/Dockerfile' 'ReelNest.Web/Dockerfile' 'ReelNest.Web/docker' 'docker-compose*.yml'
        if ($Docker -or $dockerChanged) {
            docker info *> $null
            if ($LASTEXITCODE -eq 0) {
                $img = docker compose -f docker-compose.yml build 2>&1 | Out-String
                $sections['docker build'] = $img
                $dockerState = if ($LASTEXITCODE -eq 0) { 'green' } else { 'red' }
                if ($dockerState -eq 'red') { $problems += 'docker compose -f docker-compose.yml build failed.' }
            } else {
                $dockerState = 'skipped (Docker is not running)'
            }
        }

        $report = ($sections.GetEnumerator() | ForEach-Object { "## $($_.Key)`n$($_.Value)" }) -join "`n"
        "$report`n## docker ($dockerState)" | Set-Content -Path $out -Encoding utf8
        $green = $problems.Count -eq 0
        $summary = if ($green) { "$counts | web $webState | docker $dockerState".Trim(' |') } else {
            $detail = ($report -split "`r?`n") | Where-Object { $_ -match 'error|FAILED|Failed|Assert|Expected|Actual|✗' } | Select-Object -Last 40
            (@($problems) + @($detail)) -join "`n"
        }
        if ($green) {
            Write-DiffPatch
            @{ key = $key; web = $webState; docker = $dockerState; summary = $summary } | ConvertTo-Json -Compress | Set-Content -Path $greenFile -Encoding utf8
        } else {
            Copy-Item $out (Join-Path $night "gate-red-$(Get-Date -Format 'yyyyMMdd-HHmmss').txt")
        }
        Write-NightLog "GATE green=$green newWarnings=$($newWarnings.Count) web=$webState docker=$dockerState $counts"
        Out-Result $green @{ green = $green; reused = $false; warnings = $newWarnings.Count; web = $webState; docker = $dockerState; summary = $summary; log = '.night/gate.txt' }
    }

    'commit' {
        if (-not $Slice) { Out-Result $false @{ message = 'commit needs -Slice.' } }
        if ((Get-Branch) -in 'master', 'main') { Out-Result $false @{ message = 'Refusing to commit on master.' } }
        $private = git status --porcelain --untracked-files=all | Where-Object { $_ -match '^.. "?(cookies|download|data)/' -or $_ -match '^.. "?\.env\.(dev\.)?local' }
        if ($private) { Out-Result $false @{ message = "Refusing to commit private files:`n$($private -join "`n")" } }
        # The slice is archived by now: its roadmap row must read done, or the planner picks it again
        # (2026-12-16: a close reported the row done while it still read "in progress").
        $roadmap = Join-Path $root '.dev-flow/roadmap.md'
        $rmText = [IO.File]::ReadAllText($roadmap)
        $rowRx = '(?m)^(\|\s*[A-Z]+-\d+\s*\|\s*' + [regex]::Escape($Slice) + '\s*\|.*\|\s*)(todo|next|in progress)(\s*\|\s*)$'
        if ([regex]::IsMatch($rmText, $rowRx)) {
            [IO.File]::WriteAllText($roadmap, [regex]::Replace($rmText, $rowRx, '${1}done${3}'))
            Write-NightLog "ROW $Slice was still open after slice-close; set to done by the runner"
        }
        $msgFile = Join-Path $night 'commit-msg.txt'
        $msg = if (Test-Path $msgFile) { (Get-Content $msgFile -Raw).Trim() } else { "feat: close $Slice" }
        if ($msg -notmatch [regex]::Escape($trailer)) { $msg = "$msg`n`n$trailer" }
        $tmp = Join-Path $night 'commit-msg.final.txt'
        Set-Content -Path $tmp -Value $msg -Encoding utf8
        git add -A
        git commit -q -F $tmp
        if ($LASTEXITCODE -ne 0) { Out-Result $false @{ message = 'git commit failed.' } }
        $sha = (git rev-parse --short HEAD).Trim()
        foreach ($f in $msgFile, $tmp, 'review.md', 'review-1.md', 'review-2.md', 'diff.patch', 'last-green.json', 'stop-tries', 'close-notes.md') {
            Remove-Item -Force -ErrorAction SilentlyContinue (Join-Path $night (Split-Path $f -Leaf))
        }
        Write-NightLog "COMMIT $Slice $sha"
        Out-Result $true @{ sha = $sha; message = "Committed $Slice as $sha." }
    }

    'fail' {
        if (-not $Slice) { Out-Result $false @{ message = 'fail needs -Slice.' } }
        $homeBranch = Get-Branch
        $parked = "failed/$Slice-$(Get-Date -Format 'yyyyMMdd-HHmm')"
        git switch -q -c $parked
        git add -A
        $msg = "chore: park the unfinished night attempt at $Slice`n`n$Reason. Kept for the owner to read.`n`n$trailer"
        git commit -q --allow-empty -m $msg
        git switch -q $homeBranch
        Write-NightLog "FAIL $Slice parked on $parked : $Reason"
        Out-Result $true @{ parked = $parked; message = "Parked on $parked, back on $homeBranch." }
    }

    'finish' {
        Remove-Item -Force -ErrorAction SilentlyContinue (Join-Path $night 'active')
        Write-NightLog "FINISH on $(Get-Branch)"
        Out-Result $true @{ message = 'Night mode off.' }
    }
}
