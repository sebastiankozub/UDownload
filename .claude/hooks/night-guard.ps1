# PreToolUse hook of the night-* agents (.claude/agents/), not of ordinary sessions: during a night run
# (.claude/night/active exists), refuse the commands and edits the rules in .claude/autonomous.md forbid.
# Exit 2 refuses the call and tells the agent why; exit 0 allows it. Test: scripts/night/test-hooks.ps1.
$ErrorActionPreference = 'Stop'
$root = if ($env:CLAUDE_PROJECT_DIR) { $env:CLAUDE_PROJECT_DIR } else { (Resolve-Path "$PSScriptRoot/../..").Path }
if (-not (Test-Path (Join-Path $root '.claude/night/active'))) { exit 0 }

$hookInput = [Console]::In.ReadToEnd() | ConvertFrom-Json
$tool = $hookInput.tool_name
$in = $hookInput.tool_input

function Deny([string]$Why) {
    [Console]::Error.WriteLine("Night guard refused this: $Why See .claude/autonomous.md. If you cannot go on without it, write .claude/night/BLOCKED.md.")
    exit 2
}

$testFile = '(ReelNest\.Api\.Tests[\\/][^|;&]*\.cs|\.spec\.ts)\b'
# The repository's own cookies/, download/ and data/ folders, relative or under the root; not /home/app/... in the container.
$rootPattern = [regex]::Escape(($root -replace '\\', '/')) -replace '/', '[\\/]'
$ownerFiles = "(^|[\s""'=(])(\.[\\/]|$rootPattern[\\/])?(cookies|download|data)[\\/]"
# nightctl's own records under .claude/night: the last green gate (reused while nothing but docs changed),
# the warnings baseline, the start commit and the night-mode flag.
$gateRecords = '\b(last-green\.json|warnings-baseline\.txt|start\.json)\b|\.claude[\\/]night[\\/]active\b'

if ($tool -in 'Bash', 'PowerShell') {
    $c = [string]$in.command
    $rules = [ordered]@{
        '\bgit\s+push\b'                                   = 'Pushing is the owner''s call.'
        '\bgit\s+reset\b[^|;&]*--hard'                     = 'git reset --hard throws work away.'
        '\bgit\s+clean\b'                                  = 'git clean deletes untracked work.'
        '\bgit\s+(merge|rebase|cherry-pick)\b'             = 'Merging and rebasing are the owner''s call.'
        '\bgit\s+(commit|switch|stash|tag)\b'              = 'The runner owns git: it commits and switches branches.'
        '\bgit\s+checkout\s+(?!--)\S'                      = 'The runner owns git: no branch checkout. (git checkout -- <file> is fine.)'
        '\bgit\s+branch\s+-[dDmMcCf]'                      = 'The runner owns git branches.'
        '--force\b|\bgit\b[^|;&]*\s-f\b'                   = 'Nothing is forced during a night run.'
        "(\brm\b|\bdel\b|Remove-Item|\bgit\s+rm\b)[^|;&]*$testFile" = 'Tests are never deleted.'
        '\bdocker\s+compose\b[^|;&]*\b(up|down|stop|start|restart|rm|kill|run)\b' = 'Containers are never started or stopped in a night run (one backend at a time, and it may be the owner''s).'
        '\bdocker\s+(stop|start|restart|rm|kill|run)\b'    = 'Containers are never started or stopped in a night run.'
        '(^|[;&|(]\s*|\bnpx\s+)yt-dlp\b'                   = 'yt-dlp never runs on the host; use docker exec into a running reelnest-api container.'
        "$ownerFiles"                                      = 'cookies/, download/ and data/ are the owner''s files.'
        "$gateRecords"                                     = 'The gate''s records are written by nightctl only: a green gate is reused while its key matches.'
    }
    foreach ($pattern in $rules.Keys) {
        if ($c -match $pattern) { Deny $rules[$pattern] }
    }
    $recursiveDelete = $c -match '\brm\s+-[a-zA-Z]*r|\brm\s+-[a-zA-Z]*f[a-zA-Z]*r|Remove-Item\b[^|;&]*-Recurse|\brmdir\b|\brd\s+/s'
    if ($recursiveDelete -and $c -notmatch '([\\/](bin|obj|TestResults|dist|\.angular)\b|[\\/]Temp[\\/]|scratch|\.claude[\\/]night)') {
        Deny 'Recursive deletes are only allowed in bin, obj, TestResults, dist, .angular, temp or .claude/night.'
    }
    exit 0
}

if ($tool -in 'Edit', 'Write', 'MultiEdit', 'NotebookEdit') {
    $path = ([string]$in.file_path) -replace '\\', '/'
    $rel = $path
    $rootSlash = ($root -replace '\\', '/').TrimEnd('/') + '/'
    if ($rel.StartsWith($rootSlash, [StringComparison]::OrdinalIgnoreCase)) { $rel = $rel.Substring($rootSlash.Length) }

    if ($rel -match '^\.claude/(?!night/)' -or $rel -match '^\.github/' -or $rel -match '^scripts/night/') {
        Deny "$rel is part of the night run's own setup."
    }
    if ($rel -match '^(cookies|download|data)/') { Deny "$rel is the owner's file." }
    if ($rel -match '^\.claude/night/(last-green\.json|warnings-baseline\.txt|start\.json|active)$') { Deny "$rel is written by nightctl only." }
    if ($rel -match '^ReelNest\.Api\.Tests/.*\.cs$' -or $rel -match '\.spec\.ts$') {
        $text = @($in.new_string, $in.content) + @($in.edits | ForEach-Object { $_.new_string }) -join "`n"
        if ($text -match '\[\s*(Fact|Theory)\s*\([^\]]*\bSkip\s*=' -or $text -match '\b(xit|xdescribe|fit|fdescribe)\s*\(') {
            Deny 'Tests are never switched off or focused (Skip =, xit, xdescribe, fit, fdescribe).'
        }
        if ($tool -eq 'Write' -and [string]::IsNullOrWhiteSpace([string]$in.content)) {
            Deny 'Tests are never emptied.'
        }
    }
}
exit 0
