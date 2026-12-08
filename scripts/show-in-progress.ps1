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
. (Join-Path $PSScriptRoot 'backlog-snapshot.common.ps1')
. (Join-Path $PSScriptRoot 'worktree-git.common.ps1')

$script:GitHubRepo = 's205109/AHKFlowApp'
$script:RoundBranch = 'chore/wt-backlog-housekeeping'
$script:ItemPathPattern = '^backlog/' + $WorktreeBacklogSubfolderPattern + $WorktreeBacklogNumberPattern + '-[^/]*\.md$'

# Runs a native call with its output decoded as UTF-8. gh and git both write UTF-8, and on Windows
# PowerShell decodes native output with the OEM code page. An em dash in a title, or a non-ASCII
# letter in a worktree path, would arrive damaged without the switch.
function Invoke-Utf8Native {
    param([scriptblock] $Action)

    $previousEncoding = [Console]::OutputEncoding
    try {
        [Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
        $output = @(& $Action)
        return [pscustomobject]@{ Output = $output; ExitCode = $LASTEXITCODE }
    } finally {
        [Console]::OutputEncoding = $previousEncoding
    }
}

# The one function that calls gh.
function Invoke-GhApi {
    param([string[]] $Arguments)

    $result = Invoke-Utf8Native { & gh api @Arguments 2>&1 }
    $output = $result.Output
    $exitCode = $result.ExitCode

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

    $stage = if ($Path -match '(^|/)backlog/(?<folder>blocked|icebox)/') {
        $Matches.folder
    } else {
        $field = Get-SingleBacklogStage -Lines $Lines
        if ($field) { $field } else { 'no stage' }
    }

    $first = if ($Lines) { $Lines[0].TrimStart([char] 0xFEFF) } else { '' }
    $title = if ($first -match '^#\s*\S+\s*-\s*(?<title>.+?)\s*$') { $Matches.title } else { 'Untitled' }

    return New-PlainRow -Source $Source -Item (Get-BacklogNumberFromPath -Path $Path) -Stage $stage -Title $title
}

# The defaults are the row for a source that holds no item.
function New-PlainRow {
    param([string] $Source, [string] $Item = '-', [string] $Stage = 'no item', [string] $Title = '-')
    return [pscustomobject]@{ Source = $Source; Item = $Item; Stage = $Stage; Title = $Title }
}

# D1 applied to one branch at one commit: the item row, the 'several items' row, or $null when the
# branch touches no item. A remote branch has no title, so its 'several items' row shows '-'.
function New-BranchItemRow {
    param([string] $Source, [object[]] $File, [string] $Title, [string] $Sha)

    $paths = @(Select-InProgressItem -File $File -Title $Title)
    if ($paths.Count -eq 0) { return $null }
    if ($paths.Count -eq 1) {
        return New-ItemRow -Source $Source -Path $paths[0] -Lines (Get-GhFileLine -Path $paths[0] -Sha $Sha)
    }
    $numbers = @($paths | ForEach-Object { Get-BacklogNumberFromPath -Path $_ } | Sort-Object) -join ', '
    return New-PlainRow -Source $Source -Item $numbers -Stage 'several items' -Title ($Title ? $Title : '-')
}

# D3, plus D1 for every other pull request.
function New-PullRequestRow {
    param([object] $PullRequest)

    $number = [int] $PullRequest.number
    $source = "#$number"
    $title = [string] $PullRequest.title

    if ([string] $PullRequest.head.ref -ne $script:RoundBranch) {
        $files = @(Get-GhList -Endpoint "repos/$script:GitHubRepo/pulls/$number/files?per_page=100")
        $row = New-BranchItemRow -Source $source -File $files -Title $title -Sha ([string] $PullRequest.head.sha)
        if ($row) { return $row }
    }

    # GitHub sends a missing description as null, and '$null -match' is simply false.
    $stage = if ($PullRequest.body -match '(?m)^Stage: (\S+)') { $Matches[1] } else { 'no item' }
    return New-PlainRow -Source $source -Stage $stage -Title $title
}

# D7. A worktree with no pull request, paired with its item by the slug in its name. Only file
# names are listed, so the one matching item is the only file read. A folder that cannot be
# listed fails the run, because 'no item' would be a wrong answer.
function New-WorktreeRow {
    param([string] $Path)

    $name = Split-Path -Leaf ($Path.TrimEnd('\', '/'))
    $source = "worktree $name"
    $slug = Get-WorktreeSlugFromName -WorktreeName $name
    if (-not $slug) { return New-PlainRow -Source $source }

    $leafPattern = '^' + $WorktreeBacklogNumberPattern + '-' + [regex]::Escape($slug) + '\.md$'
    $items = @(foreach ($folder in @('') + $script:BacklogItemSubfolder) {
        $relative = if ($folder) { "backlog/$folder" } else { 'backlog' }
        $full = Join-Path $Path $relative
        if (-not (Test-Path -LiteralPath $full -PathType Container)) { continue }
        # No -Filter: on Windows it answers an unreadable folder with no files and no error.
        Get-ChildItem -LiteralPath $full -File -ErrorAction Stop |
            Where-Object { $_.Name -match $leafPattern } |
            ForEach-Object { [pscustomobject]@{ Full = $_.FullName; Relative = "$relative/$($_.Name)" } }
    })
    if ($items.Count -ne 1) { return New-PlainRow -Source $source }

    $lines = @(Get-Content -LiteralPath $items[0].Full -Encoding utf8)
    return New-ItemRow -Source $source -Path $items[0].Relative -Lines $lines
}

# Every row, built before anything is printed.
function Get-InProgressRow {
    param([string] $RepoRoot)

    $pullRequests = @(Get-GhList -Endpoint "repos/$script:GitHubRepo/pulls?per_page=100" |
        Sort-Object { [int] $_.number })
    # Only a pull request from this repository stands for one of its branches. A fork can use the
    # same branch name for unrelated work. GitHub sends head.repo as null for a deleted fork.
    $openBranches = @($pullRequests |
        Where-Object { $_.head.repo -and [string] $_.head.repo.full_name -eq $script:GitHubRepo } |
        ForEach-Object { [string] $_.head.ref })
    foreach ($pullRequest in $pullRequests) { New-PullRequestRow -PullRequest $pullRequest }

    $listing = Invoke-Utf8Native { & git -C $RepoRoot worktree list --porcelain }
    if ($listing.ExitCode -ne 0) { throw "git worktree list failed in '$RepoRoot'." }
    # The parser returns its list as one object, so it is unrolled by the assignment before the
    # pipeline. The first record is the main working tree. A stale record is no worktree, and must
    # not hide its branch: git marks it prunable, and its folder can be gone or only an empty one.
    $records = ConvertFrom-WorktreePorcelain $listing.Output
    $linked = @($records | Select-Object -Skip 1 |
        Where-Object { -not $_.Prunable -and (Test-Path -LiteralPath $_.Path -PathType Container) })
    # Branch names are compared with case: 'fix/wt-b' and 'fix/wt-B' are two branches.
    @($linked | Where-Object { $_.Branch -cnotin $openBranches } |
        ForEach-Object { New-WorktreeRow -Path $_.Path }) | Sort-Object Source

    # D8. A remote branch that has neither a pull request nor a linked worktree.
    $skip = @('main') + $openBranches + @($linked | Where-Object { $_.Branch } | ForEach-Object { $_.Branch })
    $branches = @(Get-GhList -Endpoint "repos/$script:GitHubRepo/branches?per_page=100" |
        Where-Object { [string] $_.name -cnotin $skip } |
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
    $row = New-BranchItemRow -Source $source -File @($compare.files) -Title '' -Sha $sha
    if ($row) { return $row }
    return New-PlainRow -Source $source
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
    Format-InProgressRow -Row $rows
    Write-Output "Done: $($rows.Count) row(s)."
    exit 0
} catch {
    Write-Output "Failed: $($_.Exception.Message)"
    exit 1
}
