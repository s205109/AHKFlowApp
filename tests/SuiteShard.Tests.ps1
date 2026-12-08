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

Write-Host ''
if ($script:Failures.Count -gt 0) {
    Write-Host "FAILED: $($script:Failures.Count) test(s)" -ForegroundColor Red
    foreach ($failure in $script:Failures) { Write-Host "  - $failure" -ForegroundColor Red }
    exit 1
}

Write-Host 'Suite shard tests passed.' -ForegroundColor Green
exit 0
