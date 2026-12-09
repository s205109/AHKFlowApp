#Requires -Version 7.0

# Backlog 223. CI runs the 'suites' job as Suite shards, each on its own machine. A Suite that
# lands in no Suite shard would never run, and no job would fail. These cases prove the split
# itself, and that the real manifest splits without a loss.
#
# Run it by hand with:  pwsh ./tests/SuiteShard.Tests.ps1

[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
. (Join-Path $repoRoot 'scripts/powershell-suites.common.ps1')

$script:Failures = New-Object System.Collections.Generic.List[string]

function Assert-True {
    param([bool] $Condition, [string] $Message)
    if (-not $Condition) { throw $Message }
}

function Invoke-TestCase {
    param([string] $Name, [scriptblock] $Body)
    try {
        & $Body
        Write-Host "  PASS  $Name" -ForegroundColor Green
    }
    catch {
        $script:Failures.Add("$Name :: $($_.Exception.Message)")
        Write-Host "  FAIL  $Name" -ForegroundColor Red
        Write-Host "        $($_.Exception.Message)" -ForegroundColor DarkRed
    }
}

# The selection CI splits: the 'suites' job on Windows, read from the real manifest.
$discovered = @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.Tests.ps1' -File | ForEach-Object { $_.Name })
$entries = @(Read-SuiteManifest -Path (Join-Path $PSScriptRoot 'powershell-suites.json') -DiscoveredName $discovered)
$script:Selection = @(Select-SuiteEntry -Entry $entries -Job 'suites' -Platform 'windows')

function Get-ShardName {
    param([object[]] $Entry, [int] $Shard, [int] $ShardCount)
    return @(Get-SuiteShard -Entry $Entry -Shard $Shard -ShardCount $ShardCount | ForEach-Object { $_.Name })
}

function New-ShardEntry {
    param([string] $Name, [object] $BaselineSeconds)
    return [pscustomobject]@{ Name = $Name; BaselineSeconds = $BaselineSeconds }
}

Write-Host "Testing $(Join-Path $repoRoot 'scripts/powershell-suites.common.ps1')"

Invoke-TestCase 'Every Suite of the windows suites job lands in exactly one Suite shard' {
    $expected = @($script:Selection | ForEach-Object { $_.Name } | Sort-Object)
    foreach ($count in 1..4) {
        $joined = @(foreach ($shard in 1..$count) { Get-ShardName -Entry $script:Selection -Shard $shard -ShardCount $count })
        Assert-True ($joined.Count -eq $expected.Count) "$count shard(s): expected $($expected.Count) Suite(s), got $($joined.Count)."
        Assert-True ((@($joined | Sort-Object) -join ',') -ceq ($expected -join ',')) "$count shard(s): the shards do not join to the selection."
    }
}

Invoke-TestCase 'The split ignores the order of the input' {
    $reversed = [object[]] $script:Selection.Clone()
    [array]::Reverse($reversed)
    foreach ($shard in 1..3) {
        $forward = (Get-ShardName -Entry $script:Selection -Shard $shard -ShardCount 3) -join ','
        $backward = (Get-ShardName -Entry $reversed -Shard $shard -ShardCount 3) -join ','
        Assert-True ($forward -ne '') "Suite shard $shard of 3 holds no Suite."
        Assert-True ($forward -ceq $backward) "The order of the input changed shard $shard. Forward: $forward Reversed: $backward"
    }
}

Invoke-TestCase 'The split stays within one Suite of even' {
    # A Suite with no baseline counts as the largest baseline, as the split counts it.
    $known = @($script:Selection | Where-Object { $null -ne $_.BaselineSeconds } | ForEach-Object { [double] $_.BaselineSeconds })
    $largest = ($known | Measure-Object -Maximum).Maximum
    $sums = @(foreach ($shard in 1..3) {
            $total = 0.0
            foreach ($item in @(Get-SuiteShard -Entry $script:Selection -Shard $shard -ShardCount 3)) {
                $total += if ($null -eq $item.BaselineSeconds) { $largest } else { [double] $item.BaselineSeconds }
            }
            $total
        })
    $range = $sums | Measure-Object -Maximum -Minimum
    Assert-True ($range.Minimum -gt 0) "A Suite shard has no load: $($sums -join ', ')"
    Assert-True (($range.Maximum - $range.Minimum) -le $largest) "The shard loads differ by more than the largest Suite ($largest s): $($sums -join ', ')"
}

Invoke-TestCase 'A Suite with no baseline still lands in one Suite shard' {
    # B has no baseline, so it counts as 10, the largest. A and B start the two shards. C meets a
    # tie at 10 and takes the lower shard number. D then takes the shard with less so far.
    $entry = @(
        New-ShardEntry 'A' 10
        New-ShardEntry 'B' $null
        New-ShardEntry 'C' 5
        New-ShardEntry 'D' 1)
    $first = (Get-ShardName -Entry $entry -Shard 1 -ShardCount 2) -join ','
    $second = (Get-ShardName -Entry $entry -Shard 2 -ShardCount 2) -join ','
    Assert-True ($first -ceq 'A,C') "Suite shard 1 of 2: expected A,C, got $first."
    Assert-True ($second -ceq 'B,D') "Suite shard 2 of 2: expected B,D, got $second."
}

Invoke-TestCase 'With no baselines the Suites spread by count' {
    $entry = @(foreach ($name in 'A', 'B', 'C', 'D', 'E', 'F') { New-ShardEntry $name $null })
    foreach ($shard in 1..3) {
        $names = @(Get-ShardName -Entry $entry -Shard $shard -ShardCount 3)
        Assert-True ($names.Count -eq 2) "Suite shard $shard of 3: expected 2 Suites, got $($names -join ',')."
    }
}

Invoke-TestCase 'Bad shard arguments are refused' {
    $none = Resolve-SuiteShardArgument
    Assert-True ($none.Shard -eq 0 -and $none.Count -eq 0 -and $null -eq $none.Error) 'With neither argument the run must not split.'

    foreach ($result in @(
            Resolve-SuiteShardArgument -Shard '1' -ShardGiven
            Resolve-SuiteShardArgument -ShardCount '3' -ShardCountGiven)) {
        Assert-True ($null -ne $result.Error -and $result.Error.Contains('only together')) "One argument alone must be refused. Error: $($result.Error)"
    }

    foreach ($row in @(
            @{ Shard = '1.5'; Count = '3'; Names = '-Shard must' }
            @{ Shard = '0'; Count = '3'; Names = '-Shard must' }
            @{ Shard = '4'; Count = '3'; Names = '-Shard must' }
            @{ Shard = ' '; Count = '3'; Names = '-Shard must' }
            @{ Shard = '1'; Count = '1.5'; Names = '-ShardCount must' }
            @{ Shard = '1'; Count = '0'; Names = '-ShardCount must' })) {
        $result = Resolve-SuiteShardArgument -Shard $row.Shard -ShardCount $row.Count -ShardGiven -ShardCountGiven
        Assert-True ($null -ne $result.Error -and $result.Error.Contains($row.Names)) "Shard '$($row.Shard)' of '$($row.Count)' must be refused. Error: $($result.Error)"
        Assert-True ($result.Shard -eq 0 -and $result.Count -eq 0) "A refused value must not split. Shard '$($row.Shard)' of '$($row.Count)'."
    }

    $good = Resolve-SuiteShardArgument -Shard '2' -ShardCount '3' -ShardGiven -ShardCountGiven
    Assert-True ($good.Shard -eq 2 -and $good.Count -eq 3 -and $null -eq $good.Error) "2 of 3 must be accepted. Error: $($good.Error)"
}

# --- ci.yml runs the Suite shards ---

# The text of each job in ci.yml, by job id, without comment lines. A comment must not satisfy an
# assertion about what a job does.
function Get-CiJobBlock {
    $blocks = [ordered]@{}
    $inJobs = $false
    $name = $null
    foreach ($line in (Get-Content -LiteralPath (Join-Path $repoRoot '.github/workflows/ci.yml'))) {
        if ($line -match '^jobs:\s*$') { $inJobs = $true; continue }
        if (-not $inJobs -or $line -match '^\s*#') { continue }
        if ($line -match '^[^\s]') { break }
        if ($line -match '^  (?<quote>[''"]?)(?<name>[A-Za-z0-9_-]+)\k<quote>:\s*$') {
            $name = $Matches.name
            $blocks[$name] = ''
            continue
        }
        if ($null -ne $name) { $blocks[$name] += $line + "`n" }
    }
    return $blocks
}

function Get-ShardJobName {
    param([System.Collections.IDictionary] $Block)
    return @($Block.Keys | Where-Object { $_ -match '^powershell-suites-\d+$' } | Sort-Object)
}

Invoke-TestCase 'ci.yml runs every Suite shard exactly once' {
    $blocks = Get-CiJobBlock
    $shardJobs = @(Get-ShardJobName $blocks)
    Assert-True ($shardJobs.Count -ge 2) "ci.yml must define at least two Suite shard jobs. Found: $($shardJobs -join ', ')"

    $numbers = @($shardJobs | ForEach-Object { [int] ($_ -replace '^powershell-suites-', '') } | Sort-Object)
    Assert-True (($numbers -join ',') -ceq ((1..$shardJobs.Count) -join ',')) "The Suite shard jobs must be numbered 1 to $($shardJobs.Count). Found: $($numbers -join ', ')"

    foreach ($job in $shardJobs) {
        $number = $job -replace '^powershell-suites-', ''
        $calls = @([regex]::Matches($blocks[$job], 'run-powershell-suites\.ps1[^
]*') | ForEach-Object { $_.Value.Trim() })
        Assert-True ($calls.Count -eq 1) "$job must call the runner exactly once. Found: $($calls.Count)"
        Assert-True ($calls[0] -ceq "run-powershell-suites.ps1 -Shard $number -ShardCount $($shardJobs.Count)") "$job must run shard $number of $($shardJobs.Count). Found: $($calls[0])"
    }
}

Invoke-TestCase 'The powershell-suites job fails unless every Suite shard passed' {
    $blocks = Get-CiJobBlock
    $shardJobs = @(Get-ShardJobName $blocks)
    Assert-True ($shardJobs.Count -ge 2) "ci.yml must define the Suite shard jobs. Found: $($shardJobs -join ', ')"
    Assert-True ($blocks.Contains('powershell-suites')) "ci.yml must define the job 'powershell-suites', the name branch protection requires."
    $block = $blocks['powershell-suites']

    # always(), not !cancelled(): a skipped job reports Success, so a cancelled run would pass the
    # required check.
    Assert-True ($block -match '(?m)^    if: always\(\)\s*$') "The job must run with 'if: always()'."

    $needs = [regex]::Match($block, '(?m)^    needs: \[(?<list>[^\]]*)\]\s*$')
    Assert-True $needs.Success "The job must name the jobs it needs as one list."
    $named = @($needs.Groups['list'].Value -split ',' | ForEach-Object { $_.Trim() } | Sort-Object)
    Assert-True (($named -join ',') -ceq ($shardJobs -join ',')) "The job must need exactly the Suite shard jobs. Needs: $($named -join ', ')"

    $run = [regex]::Match($block, '(?ms)^        run: \|(?<text>.*)').Groups['text'].Value
    foreach ($job in $shardJobs) {
        Assert-True ($run.Contains("needs.$job.result")) "The run text must read the result of $job."
    }

    # Only 'success' may pass. A check for 'failure' alone would let a cancelled or skipped Suite
    # shard turn the required check green.
    Assert-True ($run.Contains('!= "success" ]; then failed=1; fi')) 'The run text must count every result that is not success.'
    Assert-True ($run.Contains('exit "$failed"')) 'The run text must exit with what it counted.'
}

Write-Host ''
if ($script:Failures.Count -gt 0) {
    Write-Host "FAILED: $($script:Failures.Count) test(s)" -ForegroundColor Red
    foreach ($failure in $script:Failures) { Write-Host "  - $failure" -ForegroundColor Red }
    exit 1
}

Write-Host 'Suite shard tests passed.' -ForegroundColor Green
exit 0
