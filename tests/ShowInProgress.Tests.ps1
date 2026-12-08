#Requires -Version 7.0

# Backlog 222. scripts/show-in-progress.ps1 prints one line for each piece of work in progress.
#
# The rule cases call the two seams directly: which changed file is the item of a branch, and how
# one item becomes one row. The end-to-end cases run the whole script against a temporary git
# repository and a fake gh. The fake runs as a separate process that writes UTF-8 bytes, the way
# the real gh does, so a decoding defect shows up as a wrong em dash.
#
# Run it by hand with:  pwsh ./tests/ShowInProgress.Tests.ps1

[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Not $repoRoot: dot-sourcing the script binds its $RepoRoot parameter into this scope, and
# PowerShell names are not case-sensitive.
$suiteRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$scriptPath = Join-Path $suiteRoot 'scripts/show-in-progress.ps1'
. $scriptPath -AsModule

$failures = @()
$script:roots = @()

# A GitHub diff entry. GitHub sends previous_filename only on a rename, so the property is left
# out otherwise, and the script must cope with its absence under Set-StrictMode.
function New-DiffEntry {
    param([string] $Name, [string] $Status, [string] $Previous = '')
    $entry = [ordered]@{ filename = $Name; status = $Status }
    if ($Previous) { $entry.previous_filename = $Previous }
    return [pscustomobject] $entry
}

function Assert-Selected {
    param([string] $Name, [object[]] $File, [string] $Title, [string[]] $Expected)
    $actual = @(Select-InProgressItem -File $File -Title $Title | Sort-Object)
    $want = @($Expected | Sort-Object)
    if (($actual -join '|') -ne ($want -join '|')) {
        $script:failures += "$Name : expected [$($want -join ', ')], got [$($actual -join ', ')]"
    }
}

function Assert-Row {
    param([string] $Name, [string] $Path, [string[]] $Lines, [hashtable] $Expected)
    $row = New-ItemRow -Source '#1' -Path $Path -Lines $Lines
    foreach ($key in $Expected.Keys) {
        if ([string] $row.$key -cne [string] $Expected[$key]) {
            $script:failures += "$Name : expected $key '$($Expected[$key])', got '$($row.$key)'"
        }
    }
}

# --- D1: which changed file is the item of a branch ---

$removedPair = @(
    (New-DiffEntry 'backlog/221-x.md' 'removed')
    (New-DiffEntry 'backlog/done/221-x.md' 'added')
)
Assert-Selected 'removed file is no candidate' $removedPair '' @('backlog/done/221-x.md')

Assert-Selected 'edited done item is no candidate' (
    $removedPair + @(New-DiffEntry 'backlog/done/212-y.md' 'modified')
) '' @('backlog/done/221-x.md')

$shippedPair = @(
    (New-DiffEntry 'backlog/done/068-a.md' 'renamed' 'backlog/blocked/068-a.md')
    (New-DiffEntry 'backlog/done/216-b.md' 'added')
)
Assert-Selected 'renamed into done counts' $shippedPair '' @('backlog/done/068-a.md', 'backlog/done/216-b.md')

Assert-Selected 'renumber inside done is no candidate' @(
    (New-DiffEntry 'backlog/done/107-r.md' 'renamed' 'backlog/done/105-r.md')
    (New-DiffEntry 'backlog/223-z.md' 'added')
) '' @('backlog/223-z.md')

Assert-Selected 'template and other files are no candidates' @(
    (New-DiffEntry 'backlog/000-backlog-item-template.md' 'modified')
    (New-DiffEntry 'docs/x.md' 'modified')
) '' @()

Assert-Selected 'title chooses among several' $shippedPair 'Fix it (backlog 216)' @('backlog/done/216-b.md')

Assert-Selected 'stale title, one candidate' @(
    (New-DiffEntry 'backlog/223-z.md' 'added')
) 'Show it (backlog 222)' @('backlog/223-z.md')

Assert-Selected 'several, title names none' $shippedPair 'Fix it' @('backlog/done/068-a.md', 'backlog/done/216-b.md')

# --- D2: the Stage label, and the title ---

Assert-Row 'blocked folder wins' 'backlog/blocked/301-q.md' @('# 301 - Q', '', '- **Stage**: 4-execute') @{ Item = '301'; Stage = 'blocked' }
Assert-Row 'icebox folder wins' 'backlog/icebox/302-q.md' @('# 302 - Q', '', '- **Stage**: 0-intake') @{ Item = '302'; Stage = 'icebox' }
Assert-Row 'done shows its field' 'backlog/done/303-q.md' @('# 303 - Q', '', '- **Stage**: 9-ship') @{ Item = '303'; Stage = '9-ship' }
Assert-Row 'no Stage line' 'backlog/304-q.md' @('# 304 - Q', '', 'text') @{ Stage = 'no stage' }
Assert-Row 'two Stage lines' 'backlog/305-q.md' @('# 305 - Q', '- **Stage**: 3-plan', '- **Stage**: 4-execute') @{ Stage = 'no stage' }
Assert-Row 'title keeps an em dash' 'backlog/222-show-work.md' @('# 222 - Show work — in one list', '- **Stage**: 3-plan') @{ Item = '222'; Title = 'Show work — in one list' }
Assert-Row 'no heading' 'backlog/306-q.md' @('text', '- **Stage**: 3-plan') @{ Title = 'Untitled' }

# --- End to end: the whole script against a temporary repository and a fake gh ---

function New-Root {
    param([string] $Prefix)
    $root = Join-Path ([System.IO.Path]::GetTempPath()) ("$Prefix-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
    New-Item -ItemType Directory -Path $root -Force | Out-Null
    $script:roots += $root
    return $root
}

# A fake gh that answers only the exact argument lists in $Answers. A $null answer, or a call that
# is not in the table, exits 1. So a read at the wrong commit, or without the raw header, fails.
function New-FakeGh {
    param([hashtable] $Answers)

    $dir = New-Root -Prefix 'fake-gh'
    $log = Join-Path $dir 'gh-calls.log'
    $answerFile = Join-Path $dir 'answers.json'
    Set-Content -LiteralPath $answerFile -Value ($Answers | ConvertTo-Json -Depth 5) -Encoding utf8

    $script = @"
`$line = `$args -join ' '
Add-Content -LiteralPath '$log' -Value `$line -Encoding utf8
`$answers = Get-Content -Raw -Encoding utf8 -LiteralPath '$answerFile' | ConvertFrom-Json -AsHashtable
if (-not `$answers.ContainsKey(`$line)) { [Console]::Error.WriteLine("fake gh: unexpected call `$line"); exit 1 }
if (`$null -eq `$answers[`$line]) { [Console]::Error.WriteLine("fake gh: refused `$line"); exit 1 }
`$b = [System.Text.UTF8Encoding]::new(`$false).GetBytes([string] `$answers[`$line])
`$o = [Console]::OpenStandardOutput(); `$o.Write(`$b, 0, `$b.Length); `$o.Flush()
exit 0
"@
    # Not gh.ps1: PowerShell would run that inside its own process, so nothing would be decoded.
    Set-Content -LiteralPath (Join-Path $dir 'gh-native.ps1') -Value $script -Encoding utf8
    if ($IsWindows) {
        Set-Content -LiteralPath (Join-Path $dir 'gh.cmd') `
            -Value "@echo off`r`npwsh -NoProfile -File `"%~dp0gh-native.ps1`" %*" -Encoding ascii
    } else {
        $sh = Join-Path $dir 'gh'
        Set-Content -LiteralPath $sh -Value "#!/bin/sh`nexec pwsh -NoProfile -File `"`$(dirname `"`$0`")/gh-native.ps1`" `"`$@`"" -Encoding utf8
        & chmod +x $sh
    }
    return [pscustomobject]@{ Dir = $dir; Log = $log }
}

# Runs the script with the fake first on PATH. The exit code is kept inside the block, because a
# native call in the cleanup would overwrite $LASTEXITCODE.
#
# The script runs in this process, with the console set to code page 437, an OEM code page. That
# is what makes the UTF-8 seam testable. A child pwsh would inherit whatever code page this
# process set for decoding its output, and with UTF-8 inherited the script's own switch was never
# needed: removing it left the suite green. In this process the script's lines arrive as strings,
# so only the decoding of gh's output depends on the script.
function Invoke-ShowInProgress {
    param([pscustomobject] $Gh, [string] $Repo)
    $savedPath = $env:PATH
    $savedEncoding = [Console]::OutputEncoding
    try {
        $env:PATH = "$($Gh.Dir)$([System.IO.Path]::PathSeparator)$savedPath"
        [Console]::OutputEncoding = [System.Text.Encoding]::GetEncoding(437)
        $lines = @(& $scriptPath -RepoRoot $Repo 2>&1 | ForEach-Object { [string] $_ })
        return [pscustomobject]@{ Lines = $lines; Exit = $LASTEXITCODE }
    } finally {
        [Console]::OutputEncoding = $savedEncoding
        $env:PATH = $savedPath
    }
}

function Get-GitState {
    param([string] $Repo)
    return ((& git -C $Repo status --porcelain) -join "`n") + "`n--`n" +
           ((& git -C $Repo for-each-ref) -join "`n") + "`n--`n" +
           ((& git -C $Repo worktree list --porcelain) -join "`n")
}

$repoName = 's205109/AHKFlowApp'
$rawHeader = 'Accept: application/vnd.github.raw+json'
$sha504 = 'a504'.PadRight(40, '0')
$sha505 = 'a505'.PadRight(40, '0')
$sha506 = 'a506'.PadRight(40, '0')
$sha507 = 'a507'.PadRight(40, '0')
$shaFiling = 'c330'.PadRight(40, '0')
$shaMerged = 'm000'.PadRight(40, '0')
$sha508 = 'a508'.PadRight(40, '0')
$sha509 = 'a509'.PadRight(40, '0')
$sha510 = 'a510'.PadRight(40, '0')
$shaGone = 'g000'.PadRight(40, '0')
$shaEmptied = 'e000'.PadRight(40, '0')
$shaCase = 'b000'.PadRight(40, '0')
$longTitle = 'Show every piece of work in progress — pull requests, worktrees and branches — in one list that a person reads without scrolling'

function ConvertTo-Page { param([object[]] $Page) return (ConvertTo-Json -InputObject @(, $Page) -Depth 6 -Compress) }

function New-PullRequest {
    param([int] $Number, [string] $Ref, [string] $Sha, [string] $Title, [AllowNull()][object] $Body,
          [string] $HeadRepo = $repoName)
    return [ordered]@{
        number = $Number; title = $Title; body = $Body
        head = [ordered]@{ ref = $Ref; sha = $Sha; repo = [ordered]@{ full_name = $HeadRepo } }
    }
}

function New-BaseAnswers {
    $pr504 = New-PullRequest 504 'chore/wt-a' $sha504 "$longTitle (backlog 222)" 'Sessions: one'
    $pr505 = New-PullRequest 505 'chore/wt-backlog-housekeeping' $sha505 'chore: housekeeping round' "Gate green at abc`r`nStage: 8-review"
    $pr506 = New-PullRequest 506 'fix/wt-b' $sha506 'fix: no item here' $null
    $pr507 = New-PullRequest 507 'fix/wt-has-pr' $sha507 'Fix blocked thing (backlog 320)' 'Sessions: two'
    # Two pull requests from a fork, on branch names this repository also uses. They print their
    # own rows, and must hide neither the local worktree nor the remote branch of that name.
    $pr508 = New-PullRequest 508 'fix/wt-unpaired' $sha508 'Fork work on a shared name' 'from a fork' -HeadRepo 'someone/AHKFlowApp'
    $pr509 = New-PullRequest 509 'ccr-filing' $sha509 'Fork work on another shared name' 'from a fork' -HeadRepo 'someone/AHKFlowApp'
    # Two candidate items, and a title that names neither: rule 7.
    $pr510 = New-PullRequest 510 'fix/wt-c' $sha510 'Two things at once' 'Sessions: three'

    $item222 = @("# 222 - $longTitle", '', '## Metadata', '', '- **Stage**: 3-plan') -join "`n"
    $item320 = @('# 320 - Blocked thing', '', '- **Stage**: 4-execute') -join "`n"
    $docsOnly = ConvertTo-Page @((New-DiffEntry 'docs/readme.md' 'modified'))

    return @{
        "api repos/$repoName/pulls?per_page=100 --paginate --slurp" =
            (ConvertTo-Json -InputObject @(@($pr504, $pr505), @($pr506, $pr507), @($pr508, $pr509, $pr510)) -Depth 6 -Compress)
        "api repos/$repoName/pulls/508/files?per_page=100 --paginate --slurp" = $docsOnly
        "api repos/$repoName/pulls/509/files?per_page=100 --paginate --slurp" = $docsOnly
        "api repos/$repoName/pulls/510/files?per_page=100 --paginate --slurp" = (ConvertTo-Page @(
            (New-DiffEntry 'backlog/341-b.md' 'added')
            (New-DiffEntry 'backlog/340-a.md' 'added')))
        "api repos/$repoName/pulls/504/files?per_page=100 --paginate --slurp" = (ConvertTo-Page @(
            (New-DiffEntry 'backlog/222-show-work.md' 'added')
            (New-DiffEntry 'scripts/x.ps1' 'added')))
        "api repos/$repoName/pulls/505/files?per_page=100 --paginate --slurp" = (ConvertTo-Page @(
            (New-DiffEntry 'backlog/icebox/090-iced.md' 'modified')))
        "api repos/$repoName/pulls/506/files?per_page=100 --paginate --slurp" = (ConvertTo-Page @(
            (New-DiffEntry 'docs/readme.md' 'modified')))
        "api repos/$repoName/pulls/507/files?per_page=100 --paginate --slurp" = (ConvertTo-Page @(
            (New-DiffEntry 'backlog/blocked/320-c.md' 'renamed' 'backlog/320-c.md')))
        "api -H $rawHeader repos/$repoName/contents/backlog/222-show-work.md?ref=$sha504" = $item222
        "api -H $rawHeader repos/$repoName/contents/backlog/blocked/320-c.md?ref=$sha507" = $item320

        # D8. Remote branches. main, the head of #504 and a worktree branch get no line. Of the
        # other two, only the one with commits that main lacks gets one. The compare and the file
        # read both use the SHA from the branch list; a compare by branch name is not answered.
        "api repos/$repoName/branches?per_page=100 --paginate --slurp" = (ConvertTo-Page @(
            [ordered]@{ name = 'main'; commit = [ordered]@{ sha = 'f000000000000000000000000000000000000000' } }
            [ordered]@{ name = 'chore/wt-a'; commit = [ordered]@{ sha = $sha504 } }
            [ordered]@{ name = 'fix/wt-paired-item'; commit = [ordered]@{ sha = 'b310000000000000000000000000000000000000' } }
            [ordered]@{ name = 'ccr-filing'; commit = [ordered]@{ sha = $shaFiling } }
            [ordered]@{ name = 'merged-branch'; commit = [ordered]@{ sha = $shaMerged } }
            # The branch of a worktree whose folder is gone. Its stale record must not hide it.
            [ordered]@{ name = 'fix/wt-gone'; commit = [ordered]@{ sha = $shaGone } }
            # The branch of a worktree whose folder was emptied. git marks the record prunable.
            [ordered]@{ name = 'fix/wt-emptied'; commit = [ordered]@{ sha = $shaEmptied } }
            # Differs only by case from 'fix/wt-b', the head of #506. It is a separate branch.
            [ordered]@{ name = 'fix/wt-B'; commit = [ordered]@{ sha = $shaCase } }))
        "api repos/$repoName/compare/main...$shaEmptied" = (ConvertTo-Json -Depth 6 -Compress -InputObject ([ordered]@{
            ahead_by = 1; files = @((New-DiffEntry 'docs/emptied.md' 'added')) }))
        "api repos/$repoName/compare/main...$shaCase" = (ConvertTo-Json -Depth 6 -Compress -InputObject ([ordered]@{
            ahead_by = 1; files = @((New-DiffEntry 'docs/case.md' 'added')) }))
        "api repos/$repoName/compare/main...$shaGone" = (ConvertTo-Json -Depth 6 -Compress -InputObject ([ordered]@{
            ahead_by = 2; files = @((New-DiffEntry 'docs/gone.md' 'added')) }))
        "api repos/$repoName/compare/main...$shaFiling" = (ConvertTo-Json -Depth 6 -Compress -InputObject ([ordered]@{
            ahead_by = 1; files = @((New-DiffEntry 'backlog/330-filed.md' 'added')) }))
        "api repos/$repoName/compare/main...$shaMerged" = (ConvertTo-Json -Depth 6 -Compress -InputObject ([ordered]@{
            ahead_by = 0; files = @() }))
        "api -H $rawHeader repos/$repoName/contents/backlog/330-filed.md?ref=$shaFiling" =
            (@('# 330 - Filed item', '', '- **Stage**: 1-pickup') -join "`n")
    }
}

function New-InProgressRepo {
    $base = New-Root -Prefix 'show-in-progress'
    $repo = Join-Path $base 'repo'
    & git init -q -b main $repo *> $null
    & git -C $repo config user.email 'test@example.com' *> $null
    & git -C $repo config user.name 'Show Test' *> $null
    & git -C $repo config core.hooksPath (Join-Path $repo '.nohooks') *> $null
    # The one committed file sits outside backlog/, so a worktree can have no backlog/ folder.
    Set-Content -LiteralPath (Join-Path $repo 'README.md') -Value 'fixture' -Encoding utf8
    & git -C $repo add README.md *> $null
    & git -C $repo commit -q -m 'seed' *> $null

    # wt-cafe-item sits under a folder with a non-ASCII name. git prints that path as UTF-8, and the
    # suite runs at code page 437, so a wrong decode names a folder that does not exist.
    $cafe = 'caf' + [char] 0xE9
    # wt-C has the branch 'fix/wt-C', which differs only by case from 'fix/wt-c', the head of #510.
    foreach ($name in 'wt-paired-item', 'wt-iced-item', 'wt-unpaired', 'wt-has-pr', "$cafe/wt-cafe-item", 'wt-gone', 'wt-emptied', 'wt-C') {
        $leaf = Split-Path -Leaf $name
        & git -C $repo worktree add -q -b "fix/$leaf" (Join-Path $base $name) *> $null
        if ($LASTEXITCODE -ne 0) { throw "git worktree add failed for $name." }
    }
    # Removed by hand, not by 'git worktree remove', so git keeps a prunable record of it.
    Remove-Item -LiteralPath (Join-Path $base 'wt-gone') -Recurse -Force
    # Emptied, not removed: the folder exists, but git still marks the record prunable.
    Remove-Item -LiteralPath (Join-Path $base 'wt-emptied') -Recurse -Force
    New-Item -ItemType Directory -Path (Join-Path $base 'wt-emptied') | Out-Null

    # Uncommitted, as an item is in a worktree before its first commit.
    foreach ($item in @(
        @{ Folder = 'wt-paired-item/backlog'; File = '310-paired-item.md'; Heading = '# 310 - Paired item' }
        @{ Folder = 'wt-iced-item/backlog/icebox'; File = '311-iced-item.md'; Heading = '# 311 - Iced item' }
        @{ Folder = "$cafe/wt-cafe-item/backlog"; File = '312-cafe-item.md'; Heading = '# 312 - Cafe item' })) {
        $folder = Join-Path $base $item.Folder
        New-Item -ItemType Directory -Path $folder -Force | Out-Null
        Set-Content -LiteralPath (Join-Path $folder $item.File) -Encoding utf8 `
            -Value @($item.Heading, '', '- **Stage**: 0-intake')
    }

    return $repo
}

function Assert-Line {
    param([string] $Name, [string[]] $Lines, [string] $Pattern)
    if (-not @($Lines | Where-Object { $_ -cmatch $Pattern })) {
        $script:failures += "$Name : no line matches '$Pattern'. Output:`n$($Lines -join "`n")"
    }
}

try {
    $repo = New-InProgressRepo

    # --- The good run ---

    $gh = New-FakeGh -Answers (New-BaseAnswers)
    $before = Get-GitState -Repo $repo
    $run = Invoke-ShowInProgress -Gh $gh -Repo $repo
    $after = Get-GitState -Repo $repo
    $out = $run.Lines

    Assert-Line 'pull request with an item, long title with em dash' $out ('^#504\s+222\s+3-plan\s+' + [regex]::Escape($longTitle) + '$')
    Assert-Line 'housekeeping round takes the body Stage' $out '^#505\s+-\s+8-review\s+chore: housekeeping round$'
    Assert-Line 'pull request with no item and a null body' $out '^#506\s+-\s+no item\s+fix: no item here$'
    Assert-Line 'blocked folder on a pull request' $out '^#507\s+320\s+blocked\s+Blocked thing$'
    Assert-Line 'worktree paired with its item' $out '^worktree wt-paired-item\s+310\s+0-intake\s+Paired item$'
    Assert-Line 'worktree item in the icebox' $out '^worktree wt-iced-item\s+311\s+icebox\s+Iced item$'
    # Also proves that the fork pull request #508 on 'fix/wt-unpaired' does not hide this worktree.
    Assert-Line 'worktree with no backlog folder' $out '^worktree wt-unpaired\s+-\s+no item\s'
    Assert-Line 'worktree under a non-ASCII folder' $out '^worktree wt-cafe-item\s+312\s+0-intake\s+Cafe item$'
    Assert-Line 'fork pull request prints its own row' $out '^#508\s+-\s+no item\s+Fork work on a shared name$'
    Assert-Line 'several items, title names none' $out '^#510\s+340, 341\s+several items\s+Two things at once$'
    Assert-Line 'worktree branch differs by case from a pull request head' $out '^worktree wt-C\s+-\s+no item\s'
    if (@($out | Where-Object { $_ -match 'wt-has-pr' })) {
        $failures += "A worktree whose branch has an open pull request must print no line. Output:`n$($out -join "`n")"
    }
    if (@($out | Where-Object { $_ -match '^worktree wt-(gone|emptied)' })) {
        $failures += "A worktree whose folder is gone or whose record is prunable must print no line. Output:`n$($out -join "`n")"
    }
    # ccr-filing is also the head of the fork pull request #509, which must not hide it.
    $branchLines = @($out | Where-Object { $_ -match '^branch ' })
    $expectedBranches = @(
        '^branch ccr-filing\s+330\s+1-pickup\s+Filed item$'
        '^branch fix/wt-B\s+-\s+no item\s+-$'
        '^branch fix/wt-emptied\s+-\s+no item\s+-$'
        '^branch fix/wt-gone\s+-\s+no item\s+-$'
    )
    $branchesMatch = $branchLines.Count -eq $expectedBranches.Count
    for ($i = 0; $branchesMatch -and $i -lt $expectedBranches.Count; $i++) {
        $branchesMatch = $branchLines[$i] -cmatch $expectedBranches[$i]
    }
    if (-not $branchesMatch) {
        $failures += "Exactly four branch lines must print: ccr-filing, fix/wt-B, fix/wt-emptied, fix/wt-gone. Output:`n$($out -join "`n")"
    }
    if ($out.Count -eq 0 -or $out[-1] -cne 'Done: 16 row(s).') {
        $failures += "The last line must be 'Done: 16 row(s).'. Output:`n$($out -join "`n")"
    }
    if ($run.Exit -ne 0) { $failures += "The good run must exit 0, got $($run.Exit)." }

    $forbidden = @('-X', '--method', '-f', '-F', '--raw-field', '--field', '--input')
    foreach ($call in @(Get-Content -LiteralPath $gh.Log -Encoding utf8)) {
        $bad = @(($call -split ' ') | Where-Object { $_ -cin $forbidden })
        if ($bad) { $failures += "gh was called with a write flag: $call" }
    }
    if ($before -cne $after) {
        $failures += "The run changed git state.`nBefore:`n$before`nAfter:`n$after"
    }

    # --- A gh call fails after a row was already built ---

    $failing = New-BaseAnswers
    $failing["api -H $rawHeader repos/$repoName/contents/backlog/blocked/320-c.md?ref=$sha507"] = $null
    $ghFail = New-FakeGh -Answers $failing
    $failed = Invoke-ShowInProgress -Gh $ghFail -Repo $repo
    $fout = $failed.Lines
    if (@($fout | Where-Object { $_ -match '^(#|worktree)' })) {
        $failures += "A failed run must print no row. Output:`n$($fout -join "`n")"
    }
    if ($fout.Count -eq 0 -or $fout[-1] -notmatch '^Failed: ') {
        $failures += "A failed run must end with 'Failed:'. Output:`n$($fout -join "`n")"
    }
    if ($failed.Exit -ne 1) { $failures += "A failed run must exit 1, got $($failed.Exit)." }

    # --- A backlog folder the script cannot list ---
    # On Windows, 'Get-ChildItem -Filter' answers an unreadable folder with no files and no error,
    # so the worktree printed 'no item' for an item it never saw. The run must fail instead.

    $denied = Join-Path (Split-Path -Parent $repo) 'wt-paired-item/backlog'
    $user = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
    & icacls $denied /deny "${user}:(RD)" *> $null
    if ($LASTEXITCODE -ne 0) { throw "icacls could not deny listing on '$denied'." }
    try {
        $unreadable = Invoke-ShowInProgress -Gh (New-FakeGh -Answers (New-BaseAnswers)) -Repo $repo
    } finally {
        & icacls $denied /remove:d $user *> $null
    }
    $uout = $unreadable.Lines
    if (@($uout | Where-Object { $_ -match '^(#|worktree|branch )' })) {
        $failures += "A run that cannot list a backlog folder must print no row. Output:`n$($uout -join "`n")"
    }
    if ($uout.Count -eq 0 -or $uout[-1] -notmatch '^Failed: ') {
        $failures += "A run that cannot list a backlog folder must end with 'Failed:'. Output:`n$($uout -join "`n")"
    }
    if ($unreadable.Exit -ne 1) { $failures += "A run that cannot list a backlog folder must exit 1, got $($unreadable.Exit)." }
}
finally {
    foreach ($root in $script:roots) {
        if (Test-Path -LiteralPath $root) { Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue }
    }
}

# --- Report ---

if ($failures.Count -gt 0) {
    foreach ($failure in $failures) { Write-Host ''; Write-Host $failure -ForegroundColor Red }
    Write-Host ''
    throw "Show in-progress tests failed with $($failures.Count) problem(s). See the detail above."
}

Write-Host 'Show in-progress tests passed.'
