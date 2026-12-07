#Requires -Version 7.0
<#
.SYNOPSIS
    Prints one line for each piece of work in progress. It only reads.
.DESCRIPTION
    Backlog 222. An item's Stage changes on its work branch, not on main, so the backlog folder
    on main cannot show what is in progress. This script reads the open pull requests on GitHub
    and the local worktrees, and prints one line for each: the source, the item number, the
    Stage and the title.

    It writes nothing. No file, no commit, no 'git fetch', and no pull request change. GitHub is
    read only through 'gh api' GET calls on REST endpoints, so it also runs in a cloud session,
    where 'gh pr list' is refused. Never pass -f, -F, --field, --raw-field, --input, -X or
    --method to 'gh api': the gh help says request parameters switch the method to POST.

    The rules behind each line are in the plan for backlog 222, decisions D1 to D10.
.PARAMETER RepoRoot
    The checkout to read worktrees from. Empty means the folder above this script.
.PARAMETER AsModule
    Dot-source the file without running it. The suite uses this.
#>

param([string] $RepoRoot = '', [switch] $AsModule)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false

. (Join-Path $PSScriptRoot 'backlog.common.ps1')
# This one dot-sources worktree-git.common.ps1, which holds the path patterns and the porcelain
# parser.
. (Join-Path $PSScriptRoot 'backlog-snapshot.common.ps1')

$script:GitHubRepo = 's205109/AHKFlowApp'
$script:RoundBranch = 'chore/wt-backlog-housekeeping'
$script:ItemPathPattern = '^backlog/' + $WorktreeBacklogSubfolderPattern + $WorktreeBacklogNumberPattern + '-[^/]*\.md$'

# The one function that calls gh. gh writes UTF-8, and on Windows PowerShell decodes native
# output with the OEM code page, so an em dash in a title would arrive damaged without the switch.
function Invoke-GhApi {
    param([string[]] $Arguments)

    $previousEncoding = [Console]::OutputEncoding
    try {
        [Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
        $output = @(& gh api @Arguments 2>&1)
        $exitCode = $LASTEXITCODE
    } finally {
        [Console]::OutputEncoding = $previousEncoding
    }

    # 2>&1 mixes stderr in as ErrorRecord objects. They are kept out of the JSON.
    $errors = @($output | Where-Object { $_ -is [System.Management.Automation.ErrorRecord] })
    if ($exitCode -ne 0) {
        $detail = (@($errors | ForEach-Object { $_.ToString() }) -join ' ').Trim()
        throw "gh api $($Arguments -join ' ') failed with exit code $exitCode. $detail"
    }
    # -join is not cosmetic: PowerShell captures multiline native output as an array of lines.
    return (@($output | Where-Object { $_ -isnot [System.Management.Automation.ErrorRecord] }) -join "`n")
}

# Every entry of a list endpoint. --slurp wraps the pages in one outer array, and it cannot be
# combined with --jq, so the pages are flattened here.
function Get-GhList {
    param([string] $Endpoint)

    $pages = Invoke-GhApi -Arguments @($Endpoint, '--paginate', '--slurp') | ConvertFrom-Json -NoEnumerate
    foreach ($page in @($pages)) {
        foreach ($entry in @($page)) { $entry }
    }
}

# The lines of one file at one commit, read raw.
function Get-GhFileLine {
    param([string] $Path, [string] $Sha)

    $text = Invoke-GhApi -Arguments @('-H', 'Accept: application/vnd.github.raw+json',
                                      "repos/$script:GitHubRepo/contents/${Path}?ref=$Sha")
    return @($text -split '\r?\n')
}

# The file a diff entry came from, or '' when it carries none. GitHub sends previous_filename
# only on a rename.
function Get-DiffPreviousName {
    param([object] $Entry)

    $property = $Entry.PSObject.Properties['previous_filename']
    if ($property -and $property.Value) { return [string] $property.Value }
    return ''
}

# D1. The item path of a branch, from its changed files. Returns one path, every candidate when
# the title cannot choose between several, or nothing.
function Select-InProgressItem {
    param([object[]] $File, [AllowEmptyString()][string] $Title)

    $candidates = @(foreach ($entry in @($File)) {
        $name = [string] $entry.filename
        $status = [string] $entry.status
        if ($name -notmatch $script:ItemPathPattern) { continue }
        if ((Split-Path -Leaf $name) -eq '000-backlog-item-template.md') { continue }
        if ($status -eq 'removed') { continue }
        if ($name.StartsWith('backlog/done/')) {
            # Only a branch that moved the item into done/ owns it. A rename inside done/ is a
            # renumber of a shipped item, and an edit there was closed before the branch began.
            $previous = Get-DiffPreviousName -Entry $entry
            $moved = ($status -in 'added', 'copied') -or
                     ($status -eq 'renamed' -and -not $previous.StartsWith('backlog/done/'))
            if (-not $moved) { continue }
        }
        $name
    })

    if ($candidates.Count -le 1) { return $candidates }

    if ($Title -match ('\(backlog (' + $WorktreeBacklogNumberPattern + ')\)')) {
        $named = $Matches[1]
        $chosen = @($candidates | Where-Object { (Get-BacklogNumberFromPath -Path $_) -eq $named })
        if ($chosen.Count -eq 1) { return $chosen }
    }
    return $candidates
}

# D2. One item becomes one row. The folder supersedes the Stage field for blocked and icebox.
function New-ItemRow {
    param([string] $Source, [string] $Path, [string[]] $Lines)

    $stage = if ($Path -match '(^|/)backlog/blocked/') {
        'blocked'
    } elseif ($Path -match '(^|/)backlog/icebox/') {
        'icebox'
    } else {
        $field = Get-SingleBacklogStage -Lines $Lines
        if ($field) { $field } else { 'no stage' }
    }

    $title = 'Untitled'
    if ($Lines -and $Lines.Count -gt 0) {
        $first = $Lines[0].TrimStart([char] 0xFEFF)
        if ($first -match '^#\s*\S+\s*-\s*(?<title>.+?)\s*$') { $title = $Matches.title }
    }

    return [pscustomobject]@{
        Source = $Source
        Item   = Get-BacklogNumberFromPath -Path $Path
        Stage  = $stage
        Title  = $title
    }
}

function New-PlainRow {
    param([string] $Source, [string] $Item, [string] $Stage, [string] $Title)
    return [pscustomobject]@{ Source = $Source; Item = $Item; Stage = $Stage; Title = $Title }
}

# D1 applied to one branch at one commit: the item row, the 'several items' row, or $null when the
# branch touches no item.
function New-BranchItemRow {
    param([string] $Source, [object[]] $File, [string] $Title, [string] $Sha, [string] $SeveralTitle)

    $paths = @(Select-InProgressItem -File $File -Title $Title)
    if ($paths.Count -eq 0) { return $null }
    if ($paths.Count -eq 1) {
        return New-ItemRow -Source $Source -Path $paths[0] -Lines (Get-GhFileLine -Path $paths[0] -Sha $Sha)
    }
    $numbers = @($paths | ForEach-Object { Get-BacklogNumberFromPath -Path $_ } | Sort-Object) -join ', '
    return New-PlainRow -Source $Source -Item $numbers -Stage 'several items' -Title $SeveralTitle
}

# D3, plus D1 for every other pull request.
function New-PullRequestRow {
    param([object] $PullRequest)

    $number = [int] $PullRequest.number
    $source = "#$number"
    $title = [string] $PullRequest.title
    # GitHub sends a missing description as null.
    $body = if ($null -eq $PullRequest.body) { '' } else { [string] $PullRequest.body }
    $bodyStage = if ($body -match '(?m)^Stage: (\S+)') { $Matches[1] } else { '' }

    if ([string] $PullRequest.head.ref -ne $script:RoundBranch) {
        $files = @(Get-GhList -Endpoint "repos/$script:GitHubRepo/pulls/$number/files?per_page=100")
        $row = New-BranchItemRow -Source $source -File $files -Title $title `
                                 -Sha ([string] $PullRequest.head.sha) -SeveralTitle $title
        if ($row) { return $row }
    }

    $stage = if ($bodyStage) { $bodyStage } else { 'no item' }
    return New-PlainRow -Source $source -Item '-' -Stage $stage -Title $title
}

# D7. A worktree with no pull request, paired with its item by the slug in its name.
function New-WorktreeRow {
    param([string] $Path)

    $name = Split-Path -Leaf ($Path.TrimEnd('\', '/'))
    $source = "worktree $name"
    $none = New-PlainRow -Source $source -Item '-' -Stage 'no item' -Title '-'

    $backlog = Join-Path $Path 'backlog'
    $slug = Get-WorktreeSlugFromName -WorktreeName $name
    # Get-BacklogItem starts with Resolve-Path, which throws on a missing folder.
    if (-not $slug -or -not (Test-Path -LiteralPath $backlog -PathType Container)) { return $none }

    $leafPattern = '^' + $WorktreeBacklogNumberPattern + '-' + [regex]::Escape($slug) + '\.md$'
    $items = @(Get-BacklogItem -BacklogRoot $backlog |
        Where-Object { (Split-Path -Leaf $_.Path) -match $leafPattern })
    if ($items.Count -ne 1) { return $none }

    $lines = @(Get-Content -LiteralPath $items[0].Path -Encoding utf8)
    return New-ItemRow -Source $source -Path $items[0].RelativePath -Lines $lines
}

# Every row, built before anything is printed.
function Get-InProgressRow {
    param([string] $RepoRoot)

    $pullRequests = @(Get-GhList -Endpoint "repos/$script:GitHubRepo/pulls?per_page=100" |
        Sort-Object { [int] $_.number })
    $openBranches = @($pullRequests | ForEach-Object { [string] $_.head.ref })
    foreach ($pullRequest in $pullRequests) { New-PullRequestRow -PullRequest $pullRequest }

    $porcelain = @(& git -C $RepoRoot worktree list --porcelain)
    if ($LASTEXITCODE -ne 0) { throw "git worktree list failed in '$RepoRoot'." }
    # The parser returns its list as one object, so it is unrolled by the assignment before the
    # pipeline. The first record is the main working tree.
    $records = ConvertFrom-WorktreePorcelain $porcelain
    $worktrees = @($records | Select-Object -Skip 1 |
        Where-Object { $_.Branch -notin $openBranches } |
        Sort-Object { Split-Path -Leaf ($_.Path.TrimEnd('\', '/')) })
    foreach ($worktree in $worktrees) { New-WorktreeRow -Path $worktree.Path }

    # D8. A remote branch that has neither a pull request nor a linked worktree.
    $worktreeBranches = @($records | Select-Object -Skip 1 | Where-Object { $_.Branch } |
        ForEach-Object { $_.Branch })
    $skip = @('main') + $openBranches + $worktreeBranches
    $branches = @(Get-GhList -Endpoint "repos/$script:GitHubRepo/branches?per_page=100" |
        Where-Object { [string] $_.name -notin $skip } |
        Sort-Object { [string] $_.name })
    foreach ($branch in $branches) { New-RemoteBranchRow -Branch $branch }
}

# D8. A branch is compared and read at the one SHA the branch list returned, so a push between the
# two calls cannot mix two commits. It gets no row when main already holds every commit on it.
function New-RemoteBranchRow {
    param([object] $Branch)

    $name = [string] $Branch.name
    $sha = [string] $Branch.commit.sha
    $compare = Invoke-GhApi -Arguments @("repos/$script:GitHubRepo/compare/main...$sha") | ConvertFrom-Json
    if ([int] $compare.ahead_by -eq 0) { return }

    $source = "branch $name"
    $filesProperty = $compare.PSObject.Properties['files']
    $files = if ($filesProperty) { @($filesProperty.Value) } else { @() }
    $row = New-BranchItemRow -Source $source -File $files -Title '' -Sha $sha -SeveralTitle '-'
    if ($row) { return $row }
    return New-PlainRow -Source $source -Item '-' -Stage 'no item' -Title '-'
}

# D10. One text line per row. The first three fields are padded to their column; the title comes
# last and is never cut.
function Format-InProgressRow {
    param([object[]] $Row)

    $widths = foreach ($field in 'Source', 'Item', 'Stage') {
        ($Row | ForEach-Object { ([string] $_.$field).Length } | Measure-Object -Maximum).Maximum
    }
    foreach ($entry in $Row) {
        ([string] $entry.Source).PadRight($widths[0]) + '  ' +
        ([string] $entry.Item).PadRight($widths[1]) + '  ' +
        ([string] $entry.Stage).PadRight($widths[2]) + '  ' +
        [string] $entry.Title
    }
}

if ($AsModule) { return }

try {
    if (-not $RepoRoot) { $RepoRoot = Split-Path -Parent $PSScriptRoot }
    $rows = @(Get-InProgressRow -RepoRoot $RepoRoot)
    if ($rows.Count -eq 0) {
        Write-Output 'Nothing to do: no open pull request, worktree or branch holds work.'
        exit 0
    }
    Format-InProgressRow -Row $rows | Write-Output
    Write-Output "Done: $($rows.Count) row(s)."
    exit 0
} catch {
    Write-Output "Failed: $($_.Exception.Message)"
    exit 1
}
