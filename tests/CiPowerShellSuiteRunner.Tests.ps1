#Requires -Version 7.0
<#
.SYNOPSIS
Tests for scripts/run-powershell-suites.ps1, the script that runs every PowerShell suite in CI.

.DESCRIPTION
That script decides whether the powershell-suites job is honest, so it needs its own proof.
Each case builds a disposable folder of tiny fake suites under the system temp directory and runs
the driver against it with -SuiteRoot. No case touches the repository's real tests folder.

The fake suites cover both endings the real suites use: an explicit 'exit', and a throw or a plain
run off the end. One fake suite leaves $LASTEXITCODE dirty on its success path, which is the trap
that makes an in-process exit-code check report a passing suite as failed.

This suite declares 7.0 because the driver it tests does. Entry-point cases use the current host.
Pre-suite refusal cases use a fresh runspace, with the same PowerShell version requirement.
#>
[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# PowerShell 7.4 turns a non-zero native exit code into a terminating error while
# $ErrorActionPreference is 'Stop'. Every case here runs the driver and reads its exit code, and
# a failing driver run is the expected result in most of them, so opt out.
$PSNativeCommandUseErrorActionPreference = $false

$repoRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$script:DriverPath = Join-Path $repoRoot 'scripts\run-powershell-suites.ps1'
$script:HostExe = [System.Diagnostics.Process]::GetCurrentProcess().Path

# The manifest functions are tested by calling them, not by spawning one child per invalid file.
. (Join-Path $repoRoot 'scripts\powershell-suites.common.ps1')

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

function New-SuiteFixture {
    param([string] $Infix = '')

    $leaf = 'ahkflow-suiterunner-' + $Infix + [guid]::NewGuid().ToString('N')
    $root = Join-Path ([System.IO.Path]::GetTempPath()) $leaf
    New-Item -ItemType Directory -Path $root -Force | Out-Null
    New-Item -ItemType Directory -Path (Join-Path $root 'markers') -Force | Out-Null
    return (Resolve-Path -LiteralPath $root).Path
}

function ConvertTo-ScriptLiteral {
    param([string] $Value)

    # A single-quoted PowerShell literal escapes an apostrophe by doubling it. Paths here run
    # through the repository root and the temporary folder, and both run through the user profile
    # name; O'Brien is a real name. A suite name may legally carry one too. Without this the
    # generated command is a syntax error, on one person's machine only.
    return "'" + $Value.Replace("'", "''") + "'"
}

# Every run reads a manifest from its suite root, so a fixture needs one. With no -Entry the
# helper writes one plain parallel entry per fake suite already in the folder, so a case that
# does not care about the manifest can ignore it. A validation case passes -Entry instead.
function Set-FixtureManifest {
    param(
        [string] $Root,
        [object[]] $Entry
    )

    if (-not $Entry) {
        $Entry = @(Get-ChildItem -LiteralPath $Root -Filter '*.Tests.ps1' -File | Sort-Object Name | ForEach-Object {
                [ordered]@{
                    name            = $_.Name
                    jobs            = @('suites')
                    # Both platforms, so a case that relies on the helper's own entries runs
                    # unchanged wherever this suite runs. A case about platform passes -Entry.
                    platform        = @('windows', 'linux')
                    execution       = 'parallel'
                    baselineSeconds = $null
                }
            })
    }

    $payload = [ordered]@{ suites = @($Entry) }
    $json = ($payload | ConvertTo-Json -Depth 6)
    Set-Content -LiteralPath (Join-Path $Root 'powershell-suites.json') -Value $json -Encoding utf8
}

function Remove-SuiteFixture {
    param([string] $Root)
    if (Test-Path -LiteralPath $Root) {
        Remove-Item -LiteralPath $Root -Recurse -Force -ErrorAction SilentlyContinue
    }
}

# Writes a fake suite that drops a marker file first, so a case can prove the suite really ran,
# and then ends in the requested way.
function Add-FakeSuite {
    param(
        [string] $Root,
        [string] $Name,

        # pass      - writes the marker, prints, runs off the end (no exit)
        # exit-zero - writes the marker, then 'exit 0'
        # dirty     - writes the marker, runs a native command that exits 1, then runs off the end
        # exit-one  - writes the marker, then 'exit 1'
        # throw     - writes the marker, then throws
        [ValidateSet('pass', 'exit-zero', 'dirty', 'exit-one', 'throw')]
        [string] $Ending
    )

    $markerPath = Join-Path (Join-Path $Root 'markers') $Name
    $body = New-Object System.Collections.Generic.List[string]
    $body.Add("Set-Content -LiteralPath $(ConvertTo-ScriptLiteral $markerPath) -Value 'ran' -Encoding ascii")
    $body.Add("Write-Host $(ConvertTo-ScriptLiteral "ran $Name")")

    switch ($Ending) {
        'pass' { }
        'exit-zero' { $body.Add('exit 0') }
        'dirty' {
            # The real WorktreeBaseRef suite ends like this: a native command leaves $LASTEXITCODE
            # at 1, and the suite still passes.
            $body.Add('& cmd /c exit 1')
            $body.Add("Write-Host 'suite passed'")
        }
        'exit-one' { $body.Add('exit 1') }
        'throw' { $body.Add("throw 'deliberate failure'") }
    }

    Set-Content -LiteralPath (Join-Path $Root $Name) -Value ($body -join [Environment]::NewLine) -Encoding utf8
}

function Test-MarkerExists {
    param([string] $Root, [string] $Name)
    return Test-Path -LiteralPath (Join-Path (Join-Path $Root 'markers') $Name)
}

function Add-IntervalSuite {
    param(
        [string] $Root,
        [string] $Name,
        [int] $BarrierCount = 0,
        [string] $BarrierTag = 'all',
        [int] $TimeoutSeconds = 10,
        [int] $HoldMilliseconds = 300
    )

    # Two things this helper has to get right, and an earlier draft got both wrong.
    #
    # The clock. [datetime]::UtcNow is the wall clock, and the system may correct it backwards
    # while the run is in flight, which reorders stamps taken in different processes.
    # [System.Diagnostics.Stopwatch]::GetTimestamp() reads one machine-wide monotonic counter -
    # QueryPerformanceCounter on Windows, CLOCK_MONOTONIC elsewhere - so stamps from separate
    # processes on the same machine sort correctly. The sweep compares order only, so the
    # counter's own unit never matters. The barrier's own timeout below measures elapsed time with
    # the same monotonic source, for the same reason: a backward correction would otherwise stretch
    # the wait past the point where the case still means anything.
    #
    # The overlap. A fixed sleep overlaps only if the runspace pool happens to fill inside it,
    # which nothing guarantees. So a suite signs in and then waits for the rest of its barrier
    # group before it starts its hold: the overlap is caused, not hoped for. Every member of a
    # group is released within milliseconds of the last arrival, and all of them then hold for
    # -HoldMilliseconds, so their windows must intersect. -BarrierCount 0 means "wait for nobody",
    # which is what a suite that has to run alone needs. The tag keeps one group's sign-ins from
    # releasing another group's barrier.
    $markers = Join-Path $Root 'markers'
    $stamp = Join-Path $markers ($Name + '.interval')
    $signIn = Join-Path $markers ($BarrierTag + '.' + $Name + '.arrived')

    $wait = @()
    if ($BarrierCount -gt 0) {
        # A timeout, so a runner that never parallelises fails the assertion instead of hanging.
        # The tag is ours, never a path, so only the folder needs escaping.
        $wait = @(
            "`$watch = [System.Diagnostics.Stopwatch]::StartNew()"
            "while (`$watch.Elapsed.TotalSeconds -lt $TimeoutSeconds) {"
            "    if (@(Get-ChildItem -LiteralPath $(ConvertTo-ScriptLiteral $markers) -Filter '$BarrierTag.*.arrived' -File).Count -ge $BarrierCount) { break }"
            '    Start-Sleep -Milliseconds 25'
            '}'
        )
    }

    $body = @(
        "Set-Content -LiteralPath $(ConvertTo-ScriptLiteral $stamp) -Value ([System.Diagnostics.Stopwatch]::GetTimestamp()) -Encoding ascii"
        "Set-Content -LiteralPath $(ConvertTo-ScriptLiteral $signIn) -Value 'here' -Encoding ascii"
    ) + $wait + @(
        "Start-Sleep -Milliseconds $HoldMilliseconds"
        "Add-Content -LiteralPath $(ConvertTo-ScriptLiteral $stamp) -Value ([System.Diagnostics.Stopwatch]::GetTimestamp()) -Encoding ascii"
    )
    Set-Content -LiteralPath (Join-Path $Root $Name) -Value ($body -join [Environment]::NewLine) -Encoding utf8
}

function Get-PeakOverlap {
    param([string] $Root, [string[]] $Name)

    $point = [System.Collections.Generic.List[object]]::new()
    foreach ($one in $Name) {
        $ticks = @(Get-Content -LiteralPath (Join-Path (Join-Path $Root 'markers') ($one + '.interval')))
        if ($ticks.Count -ne 2) { throw "Suite $one wrote $($ticks.Count) ticks, expected 2." }
        $point.Add([pscustomobject]@{ Tick = [long] $ticks[0]; Delta = 1 })
        $point.Add([pscustomobject]@{ Tick = [long] $ticks[1]; Delta = -1 })
    }

    # Sort ends before starts at an equal tick, so touching windows do not read as an overlap.
    $live = 0
    $peak = 0
    foreach ($one in @($point | Sort-Object Tick, Delta)) {
        $live += $one.Delta
        if ($live -gt $peak) { $peak = $live }
    }
    return $peak
}

# The one place this file starts a runner child, so no case can forget the redirect below.
#
# The child inherits this process's environment. Under CI that includes GITHUB_STEP_SUMMARY, so
# without the redirect every fake suite table here would be appended to the real powershell-suites
# job summary — including the deliberate failures. Point the child at a scratch file instead.
# Redirecting rather than clearing keeps the driver's summary-writing branch covered.
#
# Returns the child's exit code, everything it printed, and the job summary it wrote.
function Invoke-RunnerProcess {
    param([Parameter(Mandatory)][string[]] $ArgumentList)

    $summaryPath = Join-Path ([System.IO.Path]::GetTempPath()) ('ahkflow-suiterunner-summary-' + [guid]::NewGuid().ToString('N') + '.md')
    $previousHolder = $env:AHKFLOW_TEST_LANES_HOLDER
    if ([string]::IsNullOrWhiteSpace($env:AHKFLOW_TEST_LANES_ROOT) -and [string]::IsNullOrWhiteSpace($previousHolder)) {
        $env:AHKFLOW_TEST_LANES_HOLDER = [string]$PID
    }
    $previousSummary = $env:GITHUB_STEP_SUMMARY
    $env:GITHUB_STEP_SUMMARY = $summaryPath

    try {
        $output = & $script:HostExe @ArgumentList 2>&1 | Out-String
        $exitCode = $LASTEXITCODE

        $summary = if (Test-Path -LiteralPath $summaryPath) {
            Get-Content -LiteralPath $summaryPath -Raw
        } else {
            ''
        }
    } finally {
        $env:AHKFLOW_TEST_LANES_HOLDER = $previousHolder
        $env:GITHUB_STEP_SUMMARY = $previousSummary
        Remove-Item -LiteralPath $summaryPath -Force -ErrorAction SilentlyContinue
    }

    return [pscustomobject]@{
        ExitCode = $exitCode
        Output   = $output
        Summary  = $summary
    }
}

# Runs the repository's own driver against a fixture suite folder, as its own process. The child
# process is the point: it is exactly what the CI step measures.
function Invoke-Driver {
    param([string] $SuiteRoot, [string[]] $Suite = @(), [int] $MaxParallel = 0, [hashtable] $EnvVar = @{})

    # The values a run must refuse before any Suite starts, such as '-Suite $null' or
    # '-MaxParallel 1.5', go through Invoke-RunnerInProcess, which binds them unchanged.
    $suiteLiteral = if ($Suite.Count -eq 0) {
        ''
    } else {
        ' -Suite @(' + (($Suite | ForEach-Object { ConvertTo-ScriptLiteral $_ }) -join ',') + ')'
    }

    # The binding, not the value, so no value is dropped on its way to the driver.
    $parallelLiteral = if ($PSBoundParameters.ContainsKey('MaxParallel')) {
        " -MaxParallel $MaxParallel"
    } else {
        ''
    }

    Invoke-WithEnvironment -EnvVar $EnvVar -Action {
        $command = "& $(ConvertTo-ScriptLiteral $script:DriverPath) -SuiteRoot $(ConvertTo-ScriptLiteral $SuiteRoot)$suiteLiteral$parallelLiteral; exit `$LASTEXITCODE"
        return Invoke-RunnerProcess -ArgumentList @('-NoProfile', '-Command', $command)
    }
}

. (Join-Path $PSScriptRoot 'ScriptRunspace.Common.ps1')
. (Join-Path $PSScriptRoot 'LanePool.Common.ps1')

# Refusals use a fresh session. Protect the real summary and Lane ownership even if
# a regression lets the runner continue past its expected refusal.
function Invoke-RunnerInProcess {
    param([string] $RunnerPath = $script:DriverPath, [hashtable] $Argument = @{}, [hashtable] $EnvVar = @{})
    Invoke-WithEnvironment -EnvVar $EnvVar -Action {
        $summaryPath = Join-Path ([IO.Path]::GetTempPath()) ('ahkflow-summary-' + [guid]::NewGuid() + '.md')
        $isolated = @{ GITHUB_STEP_SUMMARY = $summaryPath }
        if ([string]::IsNullOrWhiteSpace($env:AHKFLOW_TEST_LANES_ROOT) -and
            [string]::IsNullOrWhiteSpace($env:AHKFLOW_TEST_LANES_HOLDER)) {
            $isolated.AHKFLOW_TEST_LANES_HOLDER = [string]$PID
        }
        try {
            Invoke-WithEnvironment -EnvVar $isolated -Action {
                Invoke-TestScriptRunspace -Path $RunnerPath -Argument $Argument
            }
        } finally {
            Remove-Item -LiteralPath $summaryPath -Force -ErrorAction SilentlyContinue
        }
    }
}

Write-Host "Testing $script:DriverPath"
Assert-True (Test-Path -LiteralPath $script:DriverPath) "Driver script not found at $script:DriverPath."

Invoke-TestCase 'Runspace calls preserve output before a throw and cannot read caller variables' {
    $root = New-SuiteFixture
    $probe = Join-Path $root 'probe.ps1'
    try {
        Set-Content $probe @('Write-Output "BEFORE-THROW"', 'throw "PROBE-FAIL"')
        $result = Invoke-RunnerInProcess -RunnerPath $probe
        Assert-True ($result.ExitCode -eq 1) 'A throw must fail the call.'
        Assert-True ($result.Output -match '(?m)^BEFORE-THROW\r?$') 'Output before a throw was lost.'
        Assert-True ($result.Output -match 'PROBE-FAIL') 'The thrown error was lost.'
        $callerOnlySentinel = 'must not be inherited'
        Set-Content $probe @('Set-StrictMode -Version Latest', '$callerOnlySentinel')
        $result = Invoke-RunnerInProcess -RunnerPath $probe
        Assert-True ($result.ExitCode -eq 1) 'Caller variables must not hide a missing assignment.'
        Assert-True ($result.Output -match 'callerOnlySentinel') 'The missing variable must be reported.'
        Set-Content $probe 'exit 7'
        $result = Invoke-RunnerInProcess -RunnerPath $probe
        Assert-True ($result.ExitCode -eq 7) 'Explicit script exit must survive runspace isolation.'
    } finally { Remove-SuiteFixture $root }
}

Invoke-TestCase 'In-process calls isolate job summaries and restore environment after failure' {
    $root = New-SuiteFixture
    $probe = Join-Path $root 'probe.ps1'
    $summary = Join-Path $root 'real-summary.md'
    try {
        Set-Content $summary 'ORIGINAL'
        Set-Content $probe @(
            'Write-Output "holder=$env:AHKFLOW_TEST_LANES_HOLDER"'
            'Add-Content $env:GITHUB_STEP_SUMMARY "FAKE-TABLE"'
            'throw "EXPECTED"'
        )
        Invoke-WithEnvironment -EnvVar @{ GITHUB_STEP_SUMMARY = $summary; AHKFLOW_TEST_LANES_ROOT = ''; AHKFLOW_TEST_LANES_HOLDER = '' } -Action {
            $result = Invoke-RunnerInProcess -RunnerPath $probe
            Assert-True ($result.Output -match "holder=$PID") 'The runner must inherit this test process as its Lane holder.'
            Assert-True ((Get-Content $summary -Raw).Trim() -eq 'ORIGINAL') 'A fixture wrote into the real summary.'
            Assert-True ($env:GITHUB_STEP_SUMMARY -eq $summary) 'Summary environment was not restored.'
            Assert-True ([string]::IsNullOrEmpty($env:AHKFLOW_TEST_LANES_HOLDER)) 'Lane holder was not restored.'
        }
        $result = Invoke-RunnerInProcess -RunnerPath $probe -EnvVar @{ AHKFLOW_TEST_LANES_ROOT = $root; AHKFLOW_TEST_LANES_HOLDER = 'controlled-holder' }
        Assert-True ($result.Output -match 'holder=controlled-holder') 'Explicit fixture Lane settings must be preserved.'
    } finally { Remove-SuiteFixture $root }
}

Invoke-TestCase 'The driver prints a progress line per suite and saves no timings for a fixture run' {
    $root = New-SuiteFixture
    $timingsPath = Join-Path $repoRoot 'TestResults\progress\run-powershell-suites.json'
    $before = if (Test-Path -LiteralPath $timingsPath) { (Get-Item -LiteralPath $timingsPath).LastWriteTimeUtc } else { $null }

    try {
        Add-FakeSuite -Root $root -Name '01-pass.Tests.ps1' -Ending 'pass'
        Add-FakeSuite -Root $root -Name '02-pass.Tests.ps1' -Ending 'pass'
        Set-FixtureManifest -Root $root

        $result = Invoke-Driver -SuiteRoot $root

        Assert-True ($result.Output -match '\[\d/2 done\] 01-pass\.Tests\.ps1') "Expected a completion line for the first suite. Output: $($result.Output)"
        Assert-True ($result.Output -match '\[\d/2 done\] 02-pass\.Tests\.ps1') "Expected a completion line for the second suite. Output: $($result.Output)"
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True ($result.Output -match 'All 2 suite\(s\) passed\.') "Expected the all-passed summary line. Output: $($result.Output)"
        # The header states what the run actually did, so it must come from the host, not from an
        # argument. A run on this machine can only ever be this platform.
        $expectedPlatform = if ($IsWindows) { 'windows' } else { 'linux' }
        Assert-True ($result.Output -match "Platform: $expectedPlatform") "The header must name $expectedPlatform. Output: $($result.Output)"

        # The line's position is not fixed any more, because suites finish in whatever order they
        # finish. The last-write check below is what proves the run did not reach the real store.
        $after = if (Test-Path -LiteralPath $timingsPath) { (Get-Item -LiteralPath $timingsPath).LastWriteTimeUtc } else { $null }
        Assert-True ($before -eq $after) 'A run over fake suites must not write the real timings file.'
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'A run over the repository''s own tests folder saves its timings' {
    # A copy of the runner in a temporary tree, so the case can be a real run against "the
    # repository's own tests folder" without running the 47 real suites, and without writing
    # into the store the real runs read.
    #
    # This is the other half of the case above. That one proves a fixture run stores nothing;
    # this one proves a real run still does. The decision used to test whether -SuiteRoot was
    # passed, so naming the real folder ran the real suites and then stored nothing.
    $fakeRepo = Join-Path ([System.IO.Path]::GetTempPath()) ('ahkflow-suiterepo-' + [guid]::NewGuid().ToString('N'))
    try {
        New-Item -ItemType Directory -Path (Join-Path $fakeRepo 'scripts') -Force | Out-Null
        New-Item -ItemType Directory -Path (Join-Path $fakeRepo 'tests') -Force | Out-Null
        New-Item -ItemType Directory -Path (Join-Path $fakeRepo 'markers') -Force | Out-Null

        foreach ($name in @('run-powershell-suites.ps1', 'progress.common.ps1', 'progress.parallel.ps1', 'powershell-suites.common.ps1', 'suite-worker-count.common.ps1', 'test-lanes.common.ps1', 'gate-evidence.common.ps1', 'suite-budget.common.ps1')) {
            Copy-Item -LiteralPath (Join-Path $repoRoot "scripts/$name") -Destination (Join-Path $fakeRepo "scripts/$name")
        }

        Add-FakeSuite -Root $fakeRepo -Name '01-pass.Tests.ps1' -Ending 'pass'
        Move-Item -LiteralPath (Join-Path $fakeRepo '01-pass.Tests.ps1') -Destination (Join-Path $fakeRepo 'tests/01-pass.Tests.ps1')
        Set-FixtureManifest -Root (Join-Path $fakeRepo 'tests')

        $driver = Join-Path $fakeRepo 'scripts/run-powershell-suites.ps1'
        $timings = Join-Path $fakeRepo 'TestResults/progress/run-powershell-suites.json'

        $noRootCommand = "& $(ConvertTo-ScriptLiteral $driver); exit `$LASTEXITCODE"
        $namedRootCommand = "& $(ConvertTo-ScriptLiteral $driver) -SuiteRoot $(ConvertTo-ScriptLiteral (Join-Path $fakeRepo 'tests')); exit `$LASTEXITCODE"

        # No -SuiteRoot at all: the runner falls back to its own tests folder.
        $out = (Invoke-RunnerProcess -ArgumentList @('-NoProfile', '-Command', $noRootCommand)).Output
        Assert-True (Test-Path -LiteralPath $timings) "A run with no -SuiteRoot must save its timings. Output: $out"

        Remove-Item -LiteralPath $timings -Force

        # The same folder, named explicitly. Still a real run, so it must still save.
        $out = (Invoke-RunnerProcess -ArgumentList @('-NoProfile', '-Command', $namedRootCommand)).Output
        Assert-True (Test-Path -LiteralPath $timings) "Naming the repository's own tests folder must still save timings. Output: $out"

        $saved = Get-Content -LiteralPath $timings -Raw | ConvertFrom-Json
        Assert-True ($null -ne $saved.'01-pass.Tests.ps1') 'The saved timings must name the suite that ran.'
    } finally {
        Remove-Item -LiteralPath $fakeRepo -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Invoke-TestCase 'The summary names every failed suite and no passing one' {
    $root = New-SuiteFixture
    try {
        Add-FakeSuite -Root $root -Name '01-fail.Tests.ps1' -Ending 'exit-one'
        Add-FakeSuite -Root $root -Name '02-pass.Tests.ps1' -Ending 'pass'
        Add-FakeSuite -Root $root -Name '03-throw.Tests.ps1' -Ending 'throw'
        Add-FakeSuite -Root $root -Name '04-pass.Tests.ps1' -Ending 'exit-zero'
        Set-FixtureManifest -Root $root

        $result = Invoke-Driver -SuiteRoot $root
        Assert-True ($result.ExitCode -eq 1) "Expected exit code 1, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True ($result.Output -match '2 of 4 suite\(s\) failed') "Expected a 2 of 4 failure count. Output: $($result.Output)"
        Assert-True ($result.Output -match '01-fail\.Tests\.ps1') "The failure list must name 01-fail. Output: $($result.Output)"
        Assert-True ($result.Output -match '03-throw\.Tests\.ps1') "The failure list must name 03-throw. Output: $($result.Output)"
        Assert-True ($result.Output -match '02-pass\.Tests\.ps1 \| passed') "02-pass must be listed as passed. Output: $($result.Output)"
        Assert-True ($result.Output -match '04-pass\.Tests\.ps1 \| passed') "04-pass must be listed as passed. Output: $($result.Output)"
        Assert-True (-not ($result.Output -match '02-pass\.Tests\.ps1 \| failed')) "02-pass must not be listed as failed. Output: $($result.Output)"
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

# The job summary is how a failure is read in the GitHub UI, and it goes to the file named by
# GITHUB_STEP_SUMMARY. This case also proves the redirect in Invoke-RunnerProcess works, which is
# what keeps these fake tables out of the real job summary.
Invoke-TestCase 'The driver writes its table to the GITHUB_STEP_SUMMARY file' {
    $root = New-SuiteFixture
    try {
        Add-FakeSuite -Root $root -Name '01-pass.Tests.ps1' -Ending 'pass'
        Add-FakeSuite -Root $root -Name '02-fail.Tests.ps1' -Ending 'exit-one'
        Set-FixtureManifest -Root $root

        $result = Invoke-Driver -SuiteRoot $root
        Assert-True ($result.ExitCode -eq 1) "Expected exit code 1, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True ($result.Output -match '02-fail\.Tests\.ps1 \| failed') "The summary must mark 02-fail as failed. Output: $($result.Output)"
        Assert-True ($result.Summary -match '### PowerShell suites') "The summary file must hold the table heading. Summary: $($result.Summary)"
        Assert-True ($result.Summary -match '02-fail\.Tests\.ps1 \| failed') "The summary file must mark 02-fail as failed. Summary: $($result.Summary)"
        Assert-True ($result.Summary -match '1 of 2 suite\(s\) failed') "The summary file must hold the failure count. Summary: $($result.Summary)"
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

# A run that finds nothing must not look green. A broken glob would otherwise hide every suite.
Invoke-TestCase 'A folder with no suites fails the run' {
    $root = New-SuiteFixture
    try {
        Set-Content -LiteralPath (Join-Path $root 'notes.txt') -Value 'not a suite' -Encoding utf8

        $result = Invoke-RunnerInProcess -Argument @{ SuiteRoot = $root }
        Assert-True ($result.ExitCode -eq 1) "Expected exit code 1, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True ($result.Output -match 'No test suites found') "Expected the empty-folder message. Output: $($result.Output)"
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'A missing suite folder fails the run' {
    $missing = Join-Path ([System.IO.Path]::GetTempPath()) ('ahkflow-suiterunner-missing-' + [guid]::NewGuid().ToString('N'))

    $result = Invoke-RunnerInProcess -Argument @{ SuiteRoot = $missing }
    Assert-True ($result.ExitCode -eq 1) "Expected exit code 1, got $($result.ExitCode). Output: $($result.Output)"
    Assert-True ($result.Output -match 'Suite folder not found') "Expected the missing-folder message. Output: $($result.Output)"
}

Invoke-TestCase 'A suite folder whose path contains an apostrophe still runs' {
    # The driver command, the marker lines and the generated suite bodies are all built as
    # PowerShell source text. An apostrophe that is not doubled turns that text into a syntax
    # error. Nobody sees it until somebody whose user profile carries one runs the suite, because
    # the temporary folder sits under the profile, so the fixture has to supply the apostrophe.
    $root = New-SuiteFixture -Infix "o'brien"
    try {
        Assert-True ($root.Contains("'")) "The fixture path must carry an apostrophe, got '$root'."
        Add-FakeSuite -Root $root -Name '01-pass.Tests.ps1' -Ending 'pass'
        Add-FakeSuite -Root $root -Name "02-o'hara.Tests.ps1" -Ending 'pass'
        Set-FixtureManifest -Root $root

        $result = Invoke-Driver -SuiteRoot $root
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"
        foreach ($name in @('01-pass.Tests.ps1', "02-o'hara.Tests.ps1")) {
            Assert-True (Test-MarkerExists -Root $root -Name $name) "Suite $name must have run. Output: $($result.Output)"
        }
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'A suite file missing from the manifest fails the run' {
    $root = New-SuiteFixture
    try {
        Add-FakeSuite -Root $root -Name '01-pass.Tests.ps1' -Ending 'pass'
        Add-FakeSuite -Root $root -Name '02-orphan.Tests.ps1' -Ending 'pass'
        Set-FixtureManifest -Root $root -Entry @(
            [ordered]@{ name = '01-pass.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = $null }
        )

        $result = Invoke-Driver -SuiteRoot $root
        Assert-True ($result.ExitCode -eq 1) "Expected exit code 1, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True ($result.Output -match '02-orphan\.Tests\.ps1') "The message must name the missing entry. Output: $($result.Output)"
        Assert-True (-not (Test-MarkerExists -Root $root -Name '01-pass.Tests.ps1')) 'No suite may run when the manifest is incomplete.'
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'A Suite shard runs only its own Suites' {
    # Backlog 223. With baselines 3, 2 and 1, the longest Suite goes to shard 1, so shard 2 of 2
    # holds the other two. A shard that holds no Suite refuses the run.
    $root = New-SuiteFixture
    try {
        $baseline = [ordered]@{ '01-three.Tests.ps1' = 3; '02-two.Tests.ps1' = 2; '03-one.Tests.ps1' = 1 }
        foreach ($name in $baseline.Keys) { Add-FakeSuite -Root $root -Name $name -Ending 'pass' }
        Set-FixtureManifest -Root $root -Entry @($baseline.Keys | ForEach-Object {
                [ordered]@{ name = $_; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = $baseline[$_] }
            })

        $result = Invoke-RunnerInProcess -Argument @{ SuiteRoot = $root; Shard = '2'; ShardCount = '2' }
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True (-not (Test-MarkerExists -Root $root -Name '01-three.Tests.ps1')) 'The Suite of shard 1 must not run in shard 2.'
        Assert-True (Test-MarkerExists -Root $root -Name '02-two.Tests.ps1') 'Shard 2 must run the Suite with baseline 2.'
        Assert-True (Test-MarkerExists -Root $root -Name '03-one.Tests.ps1') 'Shard 2 must run the Suite with baseline 1.'
        Assert-True ($result.Output.Contains('Suite shard: 2 of 2, 2 of 3 Suite(s)')) "The run must say which shard it kept. Output: $($result.Output)"
    } finally {
        Remove-SuiteFixture -Root $root
    }

    $root = New-SuiteFixture
    try {
        Add-FakeSuite -Root $root -Name '01-pass.Tests.ps1' -Ending 'pass'
        Add-FakeSuite -Root $root -Name '02-pass.Tests.ps1' -Ending 'pass'
        Set-FixtureManifest -Root $root

        $result = Invoke-RunnerInProcess -Argument @{ SuiteRoot = $root; Shard = '3'; ShardCount = '3' }
        Assert-True ($result.ExitCode -eq 1) "An empty shard must fail the run, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True ($result.Output.Contains('holds no Suite')) "The message must say the shard is empty. Output: $($result.Output)"
        Assert-True (-not (Test-MarkerExists -Root $root -Name '01-pass.Tests.ps1')) 'No Suite may run for an empty shard.'
        Assert-True (-not (Test-MarkerExists -Root $root -Name '02-pass.Tests.ps1')) 'No Suite may run for an empty shard.'
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

# Writes a manifest into a scratch folder and returns its path, so a unit case can call
# Read-SuiteManifest without building a folder of fake suites.
function New-ManifestFile {
    param([object[]] $Entry)

    $path = Join-Path ([System.IO.Path]::GetTempPath()) ('ahkflow-manifest-' + [guid]::NewGuid().ToString('N') + '.json')
    $payload = [ordered]@{ suites = @($Entry) }
    Set-Content -LiteralPath $path -Value ($payload | ConvertTo-Json -Depth 6) -Encoding utf8
    return $path
}

function Get-ThrownMessage {
    param([scriptblock] $Action)
    try { & $Action | Out-Null } catch { return $_.Exception.Message }
    throw 'Expected the action to throw, but it completed.'
}

# The three cases below were runner runs. The throws live in Read-SuiteManifest, so they call it
# directly. 'A suite file missing from the manifest fails the run' and 'A blank -Suite wildcard
# fails the run' still prove that a throw inside the runner's manifest block fails the run before
# any Suite starts.
Invoke-TestCase 'A missing manifest fails the manifest read' {
    $path = Join-Path (Join-Path ([System.IO.Path]::GetTempPath()) ('ahkflow-manifest-missing-' + [guid]::NewGuid().ToString('N'))) 'powershell-suites.json'
    $message = Get-ThrownMessage { Read-SuiteManifest -Path $path -DiscoveredName @('01-pass.Tests.ps1') }
    Assert-True ($message -match 'powershell-suites\.json') "The message must name the manifest file. Got: $message"
}

Invoke-TestCase 'A manifest entry with no suite file fails the manifest' {
    $path = New-ManifestFile -Entry @(
        [ordered]@{ name = '01-pass.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = $null }
        [ordered]@{ name = 'NotThere.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = $null }
    )
    try {
        $message = Get-ThrownMessage { Read-SuiteManifest -Path $path -DiscoveredName @('01-pass.Tests.ps1') }
        Assert-True ($message -match 'NotThere\.Tests\.ps1') "The message must name the stale entry. Got: $message"
    } finally {
        Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
    }
}

Invoke-TestCase 'A duplicate manifest entry fails the manifest' {
    $path = New-ManifestFile -Entry @(
        [ordered]@{ name = '01-pass.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = $null }
        [ordered]@{ name = '01-pass.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = 2 }
    )
    try {
        $message = Get-ThrownMessage { Read-SuiteManifest -Path $path -DiscoveredName @('01-pass.Tests.ps1') }
        Assert-True ($message -match 'more than once') "The message must say the name repeats. Got: $message"
    } finally {
        Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
    }
}

Invoke-TestCase 'An unknown job value fails the manifest' {
    $path = New-ManifestFile -Entry @(
        [ordered]@{ name = 'a.Tests.ps1'; jobs = @('nonsense'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = 1 }
    )
    try {
        $threw = $false
        $message = ''
        try { Read-SuiteManifest -Path $path -DiscoveredName @('a.Tests.ps1') } catch { $threw = $true; $message = $_.Exception.Message }
        Assert-True $threw 'An unknown job value must throw.'
        Assert-True ($message -match 'nonsense') "The message must name the bad value. Got: $message"
    } finally {
        Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
    }
}

Invoke-TestCase 'An unknown execution value fails the manifest' {
    $path = New-ManifestFile -Entry @(
        [ordered]@{ name = 'a.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'sometimes'; baselineSeconds = 1 }
    )
    try {
        $threw = $false
        $message = ''
        try { Read-SuiteManifest -Path $path -DiscoveredName @('a.Tests.ps1') } catch { $threw = $true; $message = $_.Exception.Message }
        Assert-True $threw 'An unknown execution value must throw.'
        Assert-True ($message -match 'sometimes') "The message must name the bad value. Got: $message"
    } finally {
        Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
    }
}

Invoke-TestCase 'An exclusive entry with no reason fails the manifest' {
    $path = New-ManifestFile -Entry @(
        [ordered]@{ name = 'a.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'exclusive'; baselineSeconds = 1 }
    )
    try {
        $threw = $false
        $message = ''
        try { Read-SuiteManifest -Path $path -DiscoveredName @('a.Tests.ps1') } catch { $threw = $true; $message = $_.Exception.Message }
        Assert-True $threw 'An exclusive entry with no reason must throw.'
        Assert-True ($message -match 'reason') "The message must ask for a reason. Got: $message"
    } finally {
        Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
    }
}

Invoke-TestCase 'An unusable baseline duration fails the manifest' {
    foreach ($bad in @(0, -3, 'NaN', 'Infinity', 'soon')) {
        $path = New-ManifestFile -Entry @(
            [ordered]@{ name = 'a.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = $bad }
        )
        try {
            $threw = $false
            try { Read-SuiteManifest -Path $path -DiscoveredName @('a.Tests.ps1') } catch { $threw = $true }
            Assert-True $threw "baselineSeconds '$bad' must throw."
        } finally {
            Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
        }
    }
}

Invoke-TestCase 'A null baseline duration is allowed' {
    $path = New-ManifestFile -Entry @(
        [ordered]@{ name = 'a.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = $null }
    )
    try {
        $entries = @(Read-SuiteManifest -Path $path -DiscoveredName @('a.Tests.ps1'))
        Assert-True ($entries.Count -eq 1) "Expected one entry, got $($entries.Count)."
        Assert-True ($null -eq $entries[0].BaselineSeconds) 'A null baseline must survive as $null.'
    } finally {
        Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
    }
}

# --- platform, backlog 127 ---

# This entry omits platform ON PURPOSE. It is the only fixture in this file that may do so, and a
# later edit that "fixes" it by adding the field silently deletes this case. Leave it alone.
Invoke-TestCase 'A manifest entry with no platform fails the manifest' {
    $path = New-ManifestFile -Entry @(
        [ordered]@{ name = 'a.Tests.ps1'; jobs = @('suites'); execution = 'parallel'; baselineSeconds = 1 }
    )
    try {
        $threw = $false
        $message = ''
        try { Read-SuiteManifest -Path $path -DiscoveredName @('a.Tests.ps1') } catch { $threw = $true; $message = $_.Exception.Message }
        Assert-True $threw 'A missing platform must throw.'
        Assert-True ($message -match 'platform') "The message must name the missing field. Got: $message"
    } finally {
        Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
    }
}

Invoke-TestCase 'An empty platform array fails the manifest' {
    $path = New-ManifestFile -Entry @(
        [ordered]@{ name = 'a.Tests.ps1'; jobs = @('suites'); platform = @(); execution = 'parallel'; baselineSeconds = 1 }
    )
    try {
        $threw = $false
        $message = ''
        try { Read-SuiteManifest -Path $path -DiscoveredName @('a.Tests.ps1') } catch { $threw = $true; $message = $_.Exception.Message }
        Assert-True $threw 'An empty platform array must throw.'
        Assert-True ($message -match 'empty platform') "The message must say the array is empty. Got: $message"
    } finally {
        Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
    }
}

# The jobs field coerces a scalar into a one-element array, so "jobs": "suites" passes today.
# platform must not copy that: the item asks for an array of strings, so the JSON type is the
# contract and a bare string is a mistake the reader has to catch.
Invoke-TestCase 'A scalar platform string fails the manifest' {
    $path = New-ManifestFile -Entry @(
        [ordered]@{ name = 'a.Tests.ps1'; jobs = @('suites'); platform = 'windows'; execution = 'parallel'; baselineSeconds = 1 }
    )
    try {
        $threw = $false
        $message = ''
        try { Read-SuiteManifest -Path $path -DiscoveredName @('a.Tests.ps1') } catch { $threw = $true; $message = $_.Exception.Message }
        Assert-True $threw 'A scalar platform string must throw.'
        Assert-True ($message -match 'not an array') "The message must say it is not an array. Got: $message"
    } finally {
        Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
    }
}

Invoke-TestCase 'An unknown platform value fails the manifest' {
    $path = New-ManifestFile -Entry @(
        [ordered]@{ name = 'a.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'macos'); execution = 'parallel'; baselineSeconds = 1 }
    )
    try {
        $threw = $false
        $message = ''
        try { Read-SuiteManifest -Path $path -DiscoveredName @('a.Tests.ps1') } catch { $threw = $true; $message = $_.Exception.Message }
        Assert-True $threw 'An unknown platform value must throw.'
        Assert-True ($message -match 'macos') "The message must name the bad value. Got: $message"
    } finally {
        Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
    }
}

# PowerShell's -contains ignores letter case, so 'LINUX' would otherwise be accepted and stored.
# The contract names two values, 'windows' and 'linux', and a manifest holding a third spelling of
# one of them is a manifest two readers can disagree about.
Invoke-TestCase 'A platform value in the wrong case fails the manifest' {
    foreach ($bad in @('LINUX', 'Windows', 'lInUx')) {
        $path = New-ManifestFile -Entry @(
            [ordered]@{ name = 'a.Tests.ps1'; jobs = @('suites'); platform = @($bad); execution = 'parallel'; baselineSeconds = 1 }
        )
        try {
            $threw = $false
            $message = ''
            try { Read-SuiteManifest -Path $path -DiscoveredName @('a.Tests.ps1') } catch { $threw = $true; $message = $_.Exception.Message }
            Assert-True $threw "platform '$bad' must throw; only the exact spelling is allowed."
            Assert-True ($message -match [regex]::Escape($bad)) "The message must name the bad value. Got: $message"
        } finally {
            Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
        }
    }
}

Invoke-TestCase 'A valid platform pair survives onto the entry' {
    $path = New-ManifestFile -Entry @(
        [ordered]@{ name = 'a.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = 1 }
    )
    try {
        $entries = @(Read-SuiteManifest -Path $path -DiscoveredName @('a.Tests.ps1'))
        Assert-True ($entries.Count -eq 1) "Expected one entry, got $($entries.Count)."
        Assert-True (@($entries[0].Platform).Count -eq 2) "Expected two platform values, got $(@($entries[0].Platform).Count)."
        Assert-True ($entries[0].Platform -contains 'windows') 'The entry must carry windows.'
        Assert-True ($entries[0].Platform -contains 'linux') 'The entry must carry linux.'
    } finally {
        Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
    }
}

Invoke-TestCase 'A single-platform array survives onto the entry' {
    $path = New-ManifestFile -Entry @(
        [ordered]@{ name = 'a.Tests.ps1'; jobs = @('codex-parity'); platform = @('linux'); execution = 'parallel'; baselineSeconds = 1 }
    )
    try {
        $entries = @(Read-SuiteManifest -Path $path -DiscoveredName @('a.Tests.ps1'))
        Assert-True ($entries.Count -eq 1) "Expected one entry, got $($entries.Count)."
        Assert-True (@($entries[0].Platform).Count -eq 1) "Expected one platform value, got $(@($entries[0].Platform).Count)."
        Assert-True ($entries[0].Platform -contains 'linux') 'The entry must carry linux.'
    } finally {
        Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
    }
}

# --- reuse, backlog 188 ---

Invoke-TestCase 'A reuse field that is absent reads as null' {
    $path = New-ManifestFile -Entry @(
        [ordered]@{ name = 'a.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = 1 }
    )
    try {
        $entries = @(Read-SuiteManifest -Path $path -DiscoveredName @('a.Tests.ps1'))
        Assert-True ($entries.Count -eq 1) "Expected one entry, got $($entries.Count)."
        Assert-True ($null -ne $entries[0].PSObject.Properties['Reuse']) 'The entry must carry a Reuse property.'
        Assert-True ($null -eq $entries[0].Reuse) 'An absent reuse field must read as $null, never as eligible.'
    } finally {
        Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
    }
}

Invoke-TestCase 'A reuse eligible value that is not a boolean fails the manifest' {
    foreach ($bad in @('true', 1, $null)) {
        $path = New-ManifestFile -Entry @(
            [ordered]@{ name = 'a.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = 1; reuse = [ordered]@{ eligible = $bad } }
        )
        try {
            $threw = $false
            $message = ''
            try { Read-SuiteManifest -Path $path -DiscoveredName @('a.Tests.ps1') } catch { $threw = $true; $message = $_.Exception.Message }
            Assert-True $threw "reuse.eligible '$bad' must throw; only a JSON boolean is allowed."
            Assert-True ($message -match 'eligible') "The message must name the field. Got: $message"
        } finally {
            Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
        }
    }
}

Invoke-TestCase 'A reuse field marked not eligible with no reason fails the manifest' {
    foreach ($reuse in @([ordered]@{ eligible = $false }, [ordered]@{ eligible = $false; reason = '  ' })) {
        $path = New-ManifestFile -Entry @(
            [ordered]@{ name = 'a.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = 1; reuse = $reuse }
        )
        try {
            $threw = $false
            $message = ''
            try { Read-SuiteManifest -Path $path -DiscoveredName @('a.Tests.ps1') } catch { $threw = $true; $message = $_.Exception.Message }
            Assert-True $threw 'A reuse field that is not eligible must say why.'
            Assert-True ($message -match 'reason') "The message must ask for a reason. Got: $message"
        } finally {
            Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
        }
    }
}

Invoke-TestCase 'A reuse extra input that climbs out with .. fails the manifest' {
    foreach ($bad in @('../outside.json', 'tests/../../outside.json', 'tests\x.json', '/etc/x.json', 'C:/x.json')) {
        $path = New-ManifestFile -Entry @(
            [ordered]@{ name = 'a.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = 1; reuse = [ordered]@{ eligible = $true; extraInputs = @($bad) } }
        )
        try {
            $threw = $false
            $message = ''
            try { Read-SuiteManifest -Path $path -DiscoveredName @('a.Tests.ps1') } catch { $threw = $true; $message = $_.Exception.Message }
            Assert-True $threw "Extra input '$bad' must throw; it must be relative, with forward slashes and no .. segment."
            Assert-True ($message -match [regex]::Escape($bad)) "The message must name the bad path. Got: $message"
        } finally {
            Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
        }
    }
}

Invoke-TestCase 'An eligible reuse field returns its extra inputs in order' {
    $path = New-ManifestFile -Entry @(
        [ordered]@{ name = 'a.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = 1; reuse = [ordered]@{ eligible = $true; extraInputs = @('tests/z.json', 'docs/a.md', 'tests/missing.json') } }
        [ordered]@{ name = 'b.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = 1; reuse = [ordered]@{ eligible = $false; reason = 'scans every tracked file' } }
    )
    try {
        $entries = @(Read-SuiteManifest -Path $path -DiscoveredName @('a.Tests.ps1', 'b.Tests.ps1'))
        $a = $entries | Where-Object { $_.Name -eq 'a.Tests.ps1' }
        $b = $entries | Where-Object { $_.Name -eq 'b.Tests.ps1' }
        Assert-True ($a.Reuse.Eligible -is [bool] -and $a.Reuse.Eligible) 'An eligible field must read as the boolean true.'
        # A path that does not exist is not a manifest error. Task 9 reads it as unresolved.
        Assert-True ((@($a.Reuse.ExtraInputs) -join ',') -eq 'tests/z.json,docs/a.md,tests/missing.json') `
            "The extra inputs must keep their order. Got: $(@($a.Reuse.ExtraInputs) -join ',')"
        Assert-True ($b.Reuse.Eligible -is [bool] -and -not $b.Reuse.Eligible) 'A field that is not eligible must read as the boolean false.'
        Assert-True ($b.Reuse.Reason -eq 'scans every tracked file') "The reason must survive. Got: $($b.Reuse.Reason)"
        Assert-True (@($b.Reuse.ExtraInputs).Count -eq 0) 'A field with no extraInputs must give an empty list.'
    } finally {
        Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
    }
}

Invoke-TestCase 'With no pattern the selection is every suite in the suites job' {
    $entries = @(
        [pscustomobject]@{ Name = 'a.Tests.ps1'; Jobs = @('suites'); Platform = @('windows', 'linux'); Execution = 'parallel'; Reason = $null; BaselineSeconds = 1.0 }
        [pscustomobject]@{ Name = 'b.Tests.ps1'; Jobs = @('invariants', 'suites'); Platform = @('windows', 'linux'); Execution = 'parallel'; Reason = $null; BaselineSeconds = 2.0 }
        [pscustomobject]@{ Name = 'c.Tests.ps1'; Jobs = @('codex-parity'); Platform = @('windows', 'linux'); Execution = 'parallel'; Reason = $null; BaselineSeconds = $null }
    )

    $selected = @(Select-SuiteEntry -Entry $entries)
    Assert-True ($selected.Count -eq 2) "Expected two suites, got $($selected.Count)."
    Assert-True (($selected.Name -join ',') -eq 'a.Tests.ps1,b.Tests.ps1') "Got: $($selected.Name -join ',')"
}

# The runner reads the platform from the host it runs on, and takes no override. An override
# there would let a Windows caller select Linux-only suites, run them under the Windows host, and
# print "Platform: linux" over the result - a false claim about what the run proved. Only
# Select-SuiteEntry takes -Platform, so a test can ask about the other platform without lying
# about a run.
Invoke-TestCase 'The runner takes no -Platform override' {
    $root = New-SuiteFixture
    try {
        Add-FakeSuite -Root $root -Name '01-pass.Tests.ps1' -Ending 'pass'
        Set-FixtureManifest -Root $root

        $other = if ($IsWindows) { 'linux' } else { 'windows' }
        $result = Invoke-RunnerInProcess -Argument @{ SuiteRoot = $root; Platform = $other }

        Assert-True ($result.ExitCode -eq 1) "The runner must refuse -Platform. Exit code: $($result.ExitCode). Output: $($result.Output)"
        Assert-True ($result.Output -match 'Platform') "The refusal must name the parameter. Output: $($result.Output)"
        Assert-True (-not (Test-MarkerExists -Root $root -Name '01-pass.Tests.ps1')) 'No suite may run behind a refused argument.'
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

# --- -Job and -Platform, backlog 127 ---

# Three entries, one per job shape, and one of them Linux-only. Every case below reads this set,
# so a change to it changes every expectation in one place.
function New-PlatformFixtureEntry {
    return @(
        [pscustomobject]@{ Name = 'a.Tests.ps1'; Jobs = @('suites'); Platform = @('windows', 'linux'); Execution = 'parallel'; Reason = $null; BaselineSeconds = 1.0 }
        [pscustomobject]@{ Name = 'b.Tests.ps1'; Jobs = @('invariants', 'suites'); Platform = @('windows', 'linux'); Execution = 'parallel'; Reason = $null; BaselineSeconds = 2.0 }
        [pscustomobject]@{ Name = 'c.Tests.ps1'; Jobs = @('codex-parity'); Platform = @('linux'); Execution = 'parallel'; Reason = $null; BaselineSeconds = $null }
    )
}

Invoke-TestCase '-Job invariants selects exactly the invariants entries' {
    $selected = @(Select-SuiteEntry -Entry (New-PlatformFixtureEntry) -Job 'invariants' -Platform 'linux')
    Assert-True (($selected.Name -join ',') -eq 'b.Tests.ps1') "Got: $($selected.Name -join ',')"
}

Invoke-TestCase '-Job codex-parity selects the suite the suites job never sees' {
    $selected = @(Select-SuiteEntry -Entry (New-PlatformFixtureEntry) -Job 'codex-parity' -Platform 'linux')
    Assert-True (($selected.Name -join ',') -eq 'c.Tests.ps1') "Got: $($selected.Name -join ',')"
}

Invoke-TestCase 'An unknown -Job value throws and names the known jobs' {
    $threw = $false
    $message = ''
    try { Select-SuiteEntry -Entry (New-PlatformFixtureEntry) -Job 'nonsense' } catch { $threw = $true; $message = $_.Exception.Message }
    Assert-True $threw 'An unknown job must throw.'
    Assert-True ($message -match 'invariants') "The message must list the known jobs. Got: $message"
}

Invoke-TestCase 'A -Platform argument in the wrong case throws' {
    $threw = $false
    try { Select-SuiteEntry -Entry (New-PlatformFixtureEntry) -Platform 'LINUX' } catch { $threw = $true }
    Assert-True $threw "-Platform 'LINUX' must throw; only the exact spelling is allowed."
}

Invoke-TestCase 'An unknown -Platform value throws and names the known platforms' {
    $threw = $false
    $message = ''
    try { Select-SuiteEntry -Entry (New-PlatformFixtureEntry) -Platform 'macos' } catch { $threw = $true; $message = $_.Exception.Message }
    Assert-True $threw 'An unknown platform must throw.'
    Assert-True ($message -match 'windows') "The message must list the known platforms. Got: $message"
}

# The filter is a rule, not a note. Asking for the codex-parity job on Windows must select
# nothing and say so, because its one suite is Linux-only.
Invoke-TestCase 'A job whose every suite is for another platform fails the selection' {
    $threw = $false
    $message = ''
    try { Select-SuiteEntry -Entry (New-PlatformFixtureEntry) -Job 'codex-parity' -Platform 'windows' } catch { $threw = $true; $message = $_.Exception.Message }
    Assert-True $threw 'A selection emptied by the platform filter must throw.'
    Assert-True ($message -match 'another platform') "The message must say the platform emptied it. Got: $message"
    Assert-True ($message -match 'c\.Tests\.ps1') "The message must name the dropped suite. Got: $message"
}

# "No suite belongs to this job" and "every suite in it is for the other platform" need
# different fixes, so the two messages must not be the same message.
Invoke-TestCase 'An empty job and an empty platform give different messages' {
    $entries = @(
        [pscustomobject]@{ Name = 'a.Tests.ps1'; Jobs = @('suites'); Platform = @('windows', 'linux'); Execution = 'parallel'; Reason = $null; BaselineSeconds = 1.0 }
    )

    $emptyJob = ''
    try { Select-SuiteEntry -Entry $entries -Job 'codex-parity' -Platform 'linux' } catch { $emptyJob = $_.Exception.Message }
    Assert-True ($emptyJob -match 'No suite belongs to the codex-parity job') "Got: $emptyJob"

    $linuxOnly = @(
        [pscustomobject]@{ Name = 'a.Tests.ps1'; Jobs = @('suites'); Platform = @('linux'); Execution = 'parallel'; Reason = $null; BaselineSeconds = 1.0 }
    )
    $emptyPlatform = ''
    try { Select-SuiteEntry -Entry $linuxOnly -Job 'suites' -Platform 'windows' } catch { $emptyPlatform = $_.Exception.Message }
    Assert-True ($emptyPlatform -match 'another platform') "Got: $emptyPlatform"
    Assert-True ($emptyJob -ne $emptyPlatform) 'The two failures must not share one message.'
}

# A -Suite wildcard that matches a suite this platform does not run must say so. Silently
# skipping it is the failure this repository already paid for once.
Invoke-TestCase 'A -Suite wildcard dropped for its platform says so' {
    $threw = $false
    $message = ''
    try { Select-SuiteEntry -Entry (New-PlatformFixtureEntry) -Pattern @('c.Tests.ps1') -Job 'codex-parity' -Platform 'windows' } catch { $threw = $true; $message = $_.Exception.Message }
    Assert-True $threw 'A wildcard matching only the other platform must throw.'
    Assert-True ($message -match 'this platform does not run') "The message must blame the platform. Got: $message"
    Assert-True ($message -match 'c\.Tests\.ps1') "The message must name the suite. Got: $message"
}

# The older message still has to work: a name outside the job is a different mistake from a
# name this platform does not run, and the two need different fixes.
Invoke-TestCase 'A -Suite wildcard outside the job still names the job' {
    $threw = $false
    $message = ''
    try { Select-SuiteEntry -Entry (New-PlatformFixtureEntry) -Pattern @('c.Tests.ps1') -Job 'suites' -Platform 'linux' } catch { $threw = $true; $message = $_.Exception.Message }
    Assert-True $threw 'A wildcard matching only another job must throw.'
    Assert-True ($message -match 'outside the suites job') "The message must name the job. Got: $message"
}

Invoke-TestCase 'With no -Platform the selection uses the platform it is running on' {
    $entries = @(
        [pscustomobject]@{ Name = 'both.Tests.ps1'; Jobs = @('suites'); Platform = @('windows', 'linux'); Execution = 'parallel'; Reason = $null; BaselineSeconds = 1.0 }
        [pscustomobject]@{ Name = 'here.Tests.ps1'; Jobs = @('suites'); Platform = @((Get-CurrentSuitePlatform)); Execution = 'parallel'; Reason = $null; BaselineSeconds = 1.0 }
        [pscustomobject]@{ Name = 'elsewhere.Tests.ps1'; Jobs = @('suites'); Platform = @(@('windows', 'linux') | Where-Object { $_ -ne (Get-CurrentSuitePlatform) }); Execution = 'parallel'; Reason = $null; BaselineSeconds = 1.0 }
    )

    $selected = @(Select-SuiteEntry -Entry $entries)
    Assert-True (($selected.Name -join ',') -eq 'both.Tests.ps1,here.Tests.ps1') "Got: $($selected.Name -join ',')"
}

Invoke-TestCase 'The schedule puts the longest suite first and an unknown one before all of them' {
    $entries = @(
        [pscustomobject]@{ Name = 'short.Tests.ps1'; Jobs = @('suites'); Platform = @('windows', 'linux'); Execution = 'parallel'; Reason = $null; BaselineSeconds = 2.0 }
        [pscustomobject]@{ Name = 'long.Tests.ps1'; Jobs = @('suites'); Platform = @('windows', 'linux'); Execution = 'parallel'; Reason = $null; BaselineSeconds = 90.0 }
        [pscustomobject]@{ Name = 'new.Tests.ps1'; Jobs = @('suites'); Platform = @('windows', 'linux'); Execution = 'parallel'; Reason = $null; BaselineSeconds = $null }
    )

    $order = (Get-SuiteSchedule -Entry $entries -History @{}).Name -join ','
    Assert-True ($order -eq 'new.Tests.ps1,long.Tests.ps1,short.Tests.ps1') "Got: $order"
}

Invoke-TestCase 'Local history overrides the committed baseline' {
    $entries = @(
        [pscustomobject]@{ Name = 'a.Tests.ps1'; Jobs = @('suites'); Platform = @('windows', 'linux'); Execution = 'parallel'; Reason = $null; BaselineSeconds = 90.0 }
        [pscustomobject]@{ Name = 'b.Tests.ps1'; Jobs = @('suites'); Platform = @('windows', 'linux'); Execution = 'parallel'; Reason = $null; BaselineSeconds = 10.0 }
    )

    # History says a is now the quick one, so b must be scheduled first.
    $order = (Get-SuiteSchedule -Entry $entries -History @{ 'a.Tests.ps1' = 1.0 }).Name -join ','
    Assert-True ($order -eq 'b.Tests.ps1,a.Tests.ps1') "Got: $order"
}

Invoke-TestCase 'A -Suite wildcard runs only the suites it matches' {
    $root = New-SuiteFixture
    try {
        Add-FakeSuite -Root $root -Name 'Alpha.Tests.ps1' -Ending 'pass'
        Add-FakeSuite -Root $root -Name 'Beta.Tests.ps1' -Ending 'pass'
        Add-FakeSuite -Root $root -Name 'AlphaTwo.Tests.ps1' -Ending 'pass'
        Set-FixtureManifest -Root $root

        $result = Invoke-Driver -SuiteRoot $root -Suite @('Alpha*')
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True (Test-MarkerExists -Root $root -Name 'Alpha.Tests.ps1') 'Alpha must have run.'
        Assert-True (Test-MarkerExists -Root $root -Name 'AlphaTwo.Tests.ps1') 'AlphaTwo must have run.'
        Assert-True (-not (Test-MarkerExists -Root $root -Name 'Beta.Tests.ps1')) 'Beta must not have run.'
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'Two -Suite wildcards that overlap run each suite once' {
    # Deduplication lives only in Select-SuiteEntry, so ask it directly. 'A -Suite wildcard runs
    # only the suites it matches' proves the runner hands -Suite to it.
    $entries = @(
        [pscustomobject]@{ Name = 'Alpha.Tests.ps1'; Jobs = @('suites'); Platform = @('windows', 'linux'); Execution = 'parallel'; Reason = $null; BaselineSeconds = $null }
        [pscustomobject]@{ Name = 'Beta.Tests.ps1'; Jobs = @('suites'); Platform = @('windows', 'linux'); Execution = 'parallel'; Reason = $null; BaselineSeconds = $null }
    )

    $selected = @(Select-SuiteEntry -Entry $entries -Pattern @('Alpha*', 'A*'))
    Assert-True ($selected.Count -eq 1) "Alpha must be selected once. Got: $($selected.Name -join ',')"
}

Invoke-TestCase 'An unmatched -Suite wildcard fails the run' {
    $root = New-SuiteFixture
    try {
        Add-FakeSuite -Root $root -Name 'Alpha.Tests.ps1' -Ending 'pass'
        Set-FixtureManifest -Root $root

        $result = Invoke-Driver -SuiteRoot $root -Suite @('Nope*')
        Assert-True ($result.ExitCode -eq 1) "Expected exit code 1, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True ($result.Output -match 'Nope\*') "The message must name the wildcard. Output: $($result.Output)"
        Assert-True (-not (Test-MarkerExists -Root $root -Name 'Alpha.Tests.ps1')) 'No suite may run when the selection fails.'
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'A blank -Suite wildcard fails the run' {
    $root = New-SuiteFixture
    try {
        Add-FakeSuite -Root $root -Name 'Alpha.Tests.ps1' -Ending 'pass'
        Add-FakeSuite -Root $root -Name 'Beta.Tests.ps1' -Ending 'pass'
        Set-FixtureManifest -Root $root

        # PowerShell reads a one-element array as its element, so an empty string used to look like
        # "no selection argument" and quietly ran every suite. A caller who wants everything leaves
        # -Suite out.
        $result = Invoke-RunnerInProcess -Argument @{ SuiteRoot = $root; Suite = @('') }
        Assert-True ($result.ExitCode -eq 1) "Expected exit code 1, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True ($result.Output -match 'blank') "The message must say the value is blank. Output: $($result.Output)"
        foreach ($name in @('Alpha.Tests.ps1', 'Beta.Tests.ps1')) {
            Assert-True (-not (Test-MarkerExists -Root $root -Name $name)) "No suite may run when the selection fails. $name ran."
        }
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'A -Suite argument that carries no value fails the run' {
    $root = New-SuiteFixture
    try {
        Add-FakeSuite -Root $root -Name 'Alpha.Tests.ps1' -Ending 'pass'
        Add-FakeSuite -Root $root -Name 'Beta.Tests.ps1' -Ending 'pass'
        Set-FixtureManifest -Root $root

        # '-Suite $env:FILTER' with the variable unset binds $null, and '-Suite @()' binds an empty
        # array. Both ask for a subset and name none, so both must fail instead of running the lot.
        foreach ($case in @(@{ Literal = '$null'; Value = $null }, @{ Literal = '@()'; Value = @() })) {
            $literal = $case.Literal
            $result = Invoke-RunnerInProcess -Argument @{ SuiteRoot = $root; Suite = $case.Value }
            Assert-True ($result.ExitCode -eq 1) "Expected exit code 1 for -Suite $literal, got $($result.ExitCode). Output: $($result.Output)"
            Assert-True ($result.Output -match 'no value to match') "The message must say the argument named nothing. Output: $($result.Output)"
            foreach ($name in @('Alpha.Tests.ps1', 'Beta.Tests.ps1')) {
                Assert-True (-not (Test-MarkerExists -Root $root -Name $name)) "No suite may run when -Suite $literal fails. $name ran."
            }
        }
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'A -Suite wildcard that matches only a suite outside the suites job says so' {
    $root = New-SuiteFixture
    try {
        Add-FakeSuite -Root $root -Name 'Alpha.Tests.ps1' -Ending 'pass'
        Add-FakeSuite -Root $root -Name 'Elsewhere.Tests.ps1' -Ending 'pass'
        Set-FixtureManifest -Root $root -Entry @(
            [ordered]@{ name = 'Alpha.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = $null }
            [ordered]@{ name = 'Elsewhere.Tests.ps1'; jobs = @('codex-parity'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = $null }
        )

        $result = Invoke-Driver -SuiteRoot $root -Suite @('Elsewhere*')
        Assert-True ($result.ExitCode -eq 1) "Expected exit code 1, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True ($result.Output -match 'outside the suites job') "The message must explain the miss. Output: $($result.Output)"
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

# The wrapper's selection and its process boundary are proven at run time, not by reading its
# source. tests/TestFastPowerShellMode.Tests.ps1 runs the wrapper against a two-suite fixture with
# no selection argument and asserts both suites pass, and its Windows PowerShell 5.1 case asserts
# the run never reports 'ScriptRequiresUnmatchedPSVersion'. A source-text case on top of that
# breaks on harmless reformatting and passes on matching text that no longer runs.

Invoke-TestCase 'A parallel run and a sequential run reach the same verdict and the same suites' {
    $root = New-SuiteFixture
    try {
        Add-FakeSuite -Root $root -Name '01-pass.Tests.ps1' -Ending 'pass'
        Add-FakeSuite -Root $root -Name '02-fail.Tests.ps1' -Ending 'exit-one'
        Add-FakeSuite -Root $root -Name '03-dirty.Tests.ps1' -Ending 'dirty'
        Add-FakeSuite -Root $root -Name '04-throw.Tests.ps1' -Ending 'throw'
        Set-FixtureManifest -Root $root

        $sequential = Invoke-Driver -SuiteRoot $root -MaxParallel 1
        $parallel = Invoke-Driver -SuiteRoot $root -MaxParallel 4

        Assert-True ($sequential.ExitCode -eq $parallel.ExitCode) "Verdicts differ: $($sequential.ExitCode) and $($parallel.ExitCode)."
        Assert-True ($parallel.ExitCode -eq 1) "Expected exit code 1, got $($parallel.ExitCode). Output: $($parallel.Output)"
        foreach ($name in @('01-pass', '02-fail', '03-dirty', '04-throw')) {
            Assert-True ($parallel.Output -match "$name\.Tests\.ps1 \| (passed|failed)") "The table must list $name. Output: $($parallel.Output)"
        }
        # The regression test for the trap named in backlog item 066. A passing suite that leaves
        # $LASTEXITCODE at 1 must still be reported as passed, which is only true because the
        # driver runs each suite in its own process.
        Assert-True ($parallel.Output -match '03-dirty\.Tests\.ps1 \| passed') "A dirty exit code must still pass in parallel. Output: $($parallel.Output)"
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'Every suite runs in parallel even after another fails' {
    $root = New-SuiteFixture
    try {
        Add-FakeSuite -Root $root -Name '01-fail.Tests.ps1' -Ending 'exit-one'
        Add-FakeSuite -Root $root -Name '02-throw.Tests.ps1' -Ending 'throw'
        Add-FakeSuite -Root $root -Name '03-pass.Tests.ps1' -Ending 'pass'
        Add-FakeSuite -Root $root -Name '04-dirty.Tests.ps1' -Ending 'dirty'
        Set-FixtureManifest -Root $root

        $result = Invoke-Driver -SuiteRoot $root -MaxParallel 4
        Assert-True ($result.ExitCode -eq 1) "Expected exit code 1, got $($result.ExitCode). Output: $($result.Output)"
        foreach ($name in @('01-fail.Tests.ps1', '02-throw.Tests.ps1', '03-pass.Tests.ps1', '04-dirty.Tests.ps1')) {
            Assert-True (Test-MarkerExists -Root $root -Name $name) "Suite $name must still have run. Output: $($result.Output)"
        }
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'A suite whose host will not start becomes that suite''s failure' {
    # The launch error itself, which no fixture run can produce: the runner always has a working
    # pwsh, and a fixture cannot withhold it from one child. Calling Invoke-SuiteChild directly
    # with a host that does not exist is what reaches the catch. PowerShell throws
    # CommandNotFoundException before any process starts, so this is the real launch failure the
    # spec asks for, not a stand-in.
    . (Join-Path $repoRoot 'scripts/powershell-suites.common.ps1')

    $result = Invoke-SuiteChild -Path (Join-Path $repoRoot 'tests/CiPowerShellSuiteRunner.Tests.ps1') -Name '01-x.Tests.ps1' -HostExe 'ahkflow-no-such-host-executable'

    Assert-True ($result.ExitCode -eq 1) "A launch failure must be exit code 1, got $($result.ExitCode)."
    Assert-True ($result.Name -eq '01-x.Tests.ps1') "The result must carry the suite name, got '$($result.Name)'."
    Assert-True ($result.Output -match 'Could not start the suite') "The output must say the suite could not start. Output: $($result.Output)"
}

Invoke-TestCase 'A suite that cannot run at all fails alone, and the rest still run' {
    $root = New-SuiteFixture
    try {
        # An unbalanced brace. pwsh -File rejects the file before it runs a single line, so this
        # suite never starts in the sense that matters: no marker, no output of its own, and a
        # non-zero exit code from the host. The case above covers a suite that runs and then fails;
        # 'exit-one' and 'throw' both execute the script first, so neither covers this shape.
        Set-Content -LiteralPath (Join-Path $root '01-nostart.Tests.ps1') -Value 'if ($true) {' -Encoding utf8
        Add-FakeSuite -Root $root -Name '02-pass.Tests.ps1' -Ending 'pass'
        Add-FakeSuite -Root $root -Name '03-pass.Tests.ps1' -Ending 'pass'
        Set-FixtureManifest -Root $root

        $result = Invoke-Driver -SuiteRoot $root -MaxParallel 3
        Assert-True ($result.ExitCode -eq 1) "Expected exit code 1, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True ($result.Output -match '01-nostart\.Tests\.ps1 \| failed') "The suite that could not run must be reported as failed. Output: $($result.Output)"
        Assert-True (-not (Test-MarkerExists -Root $root -Name '01-nostart.Tests.ps1')) 'The suite that could not run must not have run.'
        foreach ($name in @('02-pass.Tests.ps1', '03-pass.Tests.ps1')) {
            Assert-True (Test-MarkerExists -Root $root -Name $name) "Suite $name must still have run. Output: $($result.Output)"
        }
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'Two suites'' output never interleaves' {
    $root = New-SuiteFixture
    try {
        # Each suite prints a start marker, waits, then prints an end marker. Run in parallel with
        # unbuffered output the two would cross; buffered, each block prints whole.
        foreach ($name in @('01-slow.Tests.ps1', '02-slow.Tests.ps1')) {
            $tag = $name.Substring(0, 2)
            $body = @(
                "Set-Content -LiteralPath $(ConvertTo-ScriptLiteral (Join-Path (Join-Path $root 'markers') $name)) -Value 'ran' -Encoding ascii"
                "Write-Host 'START-$tag'"
                'Start-Sleep -Milliseconds 400'
                "Write-Host 'END-$tag'"
            )
            Set-Content -LiteralPath (Join-Path $root $name) -Value ($body -join [Environment]::NewLine) -Encoding utf8
        }
        Set-FixtureManifest -Root $root

        $result = Invoke-Driver -SuiteRoot $root -MaxParallel 2
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"

        # All four markers must be there first. Without this the sweep below runs zero times on
        # empty output, $interleaved stays false, and the case passes having read nothing.
        $order = @([regex]::Matches($result.Output, '(START|END)-(\d\d)') | ForEach-Object { $_.Value })
        foreach ($marker in @('START-01', 'END-01', 'START-02', 'END-02')) {
            Assert-True ($order -contains $marker) "Missing $marker. Output: $($result.Output)"
        }
        Assert-True ($order.Count -eq 4) "Expected exactly four markers, got $($order.Count): $($order -join ' ')"

        # Every START must be followed by its own END before the other START appears.
        $interleaved = $false
        for ($i = 0; $i -lt $order.Count - 1; $i += 2) {
            if ($order[$i] -notmatch '^START-(\d\d)$') { $interleaved = $true; break }
            if ($order[$i + 1] -ne ('END-' + $Matches[1])) { $interleaved = $true; break }
        }
        Assert-True (-not $interleaved) "Output interleaved: $($order -join ' ')"
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'The final table is sorted by suite name whatever the finish order' {
    $root = New-SuiteFixture
    try {
        # The slowest suite sorts first by name, so a table in finish order would put it last.
        $slow = @(
            "Set-Content -LiteralPath $(ConvertTo-ScriptLiteral (Join-Path (Join-Path $root 'markers') '01-slow.Tests.ps1')) -Value 'ran' -Encoding ascii"
            'Start-Sleep -Milliseconds 600'
        )
        Set-Content -LiteralPath (Join-Path $root '01-slow.Tests.ps1') -Value ($slow -join [Environment]::NewLine) -Encoding utf8
        Add-FakeSuite -Root $root -Name '02-quick.Tests.ps1' -Ending 'pass'
        Set-FixtureManifest -Root $root

        $result = Invoke-Driver -SuiteRoot $root -MaxParallel 2
        $first = $result.Output.IndexOf('| 01-slow.Tests.ps1 |')
        $second = $result.Output.IndexOf('| 02-quick.Tests.ps1 |')
        Assert-True ($first -ge 0 -and $second -ge 0) "Both suites must be in the table. Output: $($result.Output)"
        Assert-True ($first -lt $second) "The table must be sorted by name. Output: $($result.Output)"
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'Two suites really do run at the same time' {
    $root = New-SuiteFixture
    try {
        # Barrier of two: no suite holds until a second suite is signed in beside it. A runner
        # that runs one at a time leaves the first suite waiting until its timeout, and the peak
        # then reads 1.
        $names = @('01-a.Tests.ps1', '02-b.Tests.ps1', '03-c.Tests.ps1')
        foreach ($name in $names) { Add-IntervalSuite -Root $root -Name $name -BarrierCount 2 }
        Set-FixtureManifest -Root $root

        $result = Invoke-Driver -SuiteRoot $root -MaxParallel 2
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"

        # Exactly two: below two the runner is sequential, above two it ignored -MaxParallel.
        $peak = Get-PeakOverlap -Root $root -Name $names
        Assert-True ($peak -eq 2) "Peak overlap must be 2 under -MaxParallel 2, got $peak."

        # The printed number is the number the pool used. Asserted here, against a count this case
        # fixes at two, rather than in a second case sized from the host: a case that reads its own
        # expectation from the code under test passes when both sides are wrong together.
        Assert-True ($result.Output -match 'Workers: 2\b') "The run must print the count it used. Output: $($result.Output)"
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'MaxParallel 1 runs nothing at the same time' {
    $root = New-SuiteFixture
    try {
        # The same barrier as the case above, and for the same reason. Fixed 300 ms windows and no
        # barrier would let a runner that ignores -MaxParallel 1 pass: start three workers more
        # than 300 ms apart and no two windows meet, so the peak reads 1 on a broken runner.
        #
        # With the barrier the two implementations separate. One worker: the first suite waits for
        # a second sign-in that cannot arrive, times out, and holds alone; the two after it find
        # enough sign-ins already on disk and hold alone too. Peak 1. More than one worker: the
        # barrier releases them together and the peak goes above 1.
        #
        # A shorter timeout than the default here. The timeout is pure cost on the passing path in
        # this case, and it is only reached on the failing path in the case above. Two seconds is
        # still far longer than starting a second child takes, and a broken runner still shows a
        # peak above 1, because the later suites release together.
        $names = @('01-a.Tests.ps1', '02-b.Tests.ps1', '03-c.Tests.ps1')
        foreach ($name in $names) { Add-IntervalSuite -Root $root -Name $name -BarrierCount 2 -TimeoutSeconds 2 }
        Set-FixtureManifest -Root $root

        $result = Invoke-Driver -SuiteRoot $root -MaxParallel 1
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"

        $peak = Get-PeakOverlap -Root $root -Name $names
        Assert-True ($peak -eq 1) "-MaxParallel 1 must never overlap, got $peak."
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'An exclusive suite never overlaps another suite' {
    $root = New-SuiteFixture
    try {
        # All three sign in under one tag, and all three wait for three sign-ins. The exclusive
        # suite's wait is the assertion turned into behaviour: it holds its window open until the
        # other two are alive beside it. The pair's wait is what makes their own overlap certain.
        #
        # A count of two for the pair looks like enough and is not. The runner starts the exclusive
        # suite first, and its sign-in file stays on disk afterwards. The first parallel suite would
        # then see two files the moment it signs in - its own and that leftover - and release before
        # its partner had even started. A partner slower than the 300 ms hold would miss the window
        # and the overlap assertion below would fail, at random, on a correct runner.
        #
        # An earlier draft gave the exclusive suite no barrier and a fixed 300 ms window. A
        # scheduler that wrongly admitted it into the shared pool could then start the pair after
        # that window closed, and every assertion still passed. With the three-count barrier that
        # scheduler is caught: the pair signs in while the exclusive suite is still waiting, all
        # three release together, and the peak reads 3.
        #
        # A correct scheduler pays exactly one timeout. It runs every exclusive suite before the
        # shared pool, so 01-alone starts alone, waits the full timeout because the pair cannot
        # start beside it, and holds alone. The pair then starts together, and the third sign-in
        # arrives as soon as the second of them does, so they release each other with no wait. That
        # one timeout is pure cost on the passing path, so 01-alone gets the same five seconds the
        # MaxParallel 1 case once used instead of the default ten.
        $names = @('01-alone.Tests.ps1', '02-other.Tests.ps1', '03-other.Tests.ps1')
        Add-IntervalSuite -Root $root -Name '01-alone.Tests.ps1' -BarrierCount 3 -BarrierTag 'pair' -TimeoutSeconds 5
        Add-IntervalSuite -Root $root -Name '02-other.Tests.ps1' -BarrierCount 3 -BarrierTag 'pair'
        Add-IntervalSuite -Root $root -Name '03-other.Tests.ps1' -BarrierCount 3 -BarrierTag 'pair'
        Set-FixtureManifest -Root $root -Entry @(
            [ordered]@{ name = '01-alone.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'exclusive'; reason = 'The test needs one suite that may not share.'; baselineSeconds = $null }
            [ordered]@{ name = '02-other.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = $null }
            [ordered]@{ name = '03-other.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = $null }
        )

        $result = Invoke-Driver -SuiteRoot $root -MaxParallel 3
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"

        # The two parallel suites must still overlap. Without this the case passes on a runner that
        # simply never parallelises, which is the whole failure being guarded against.
        $pair = Get-PeakOverlap -Root $root -Name @('02-other.Tests.ps1', '03-other.Tests.ps1')
        Assert-True ($pair -eq 2) "The two parallel suites must overlap each other, got $pair."

        $all = Get-PeakOverlap -Root $root -Name $names
        Assert-True ($all -eq 2) "The exclusive suite must not raise peak overlap above 2, got $all."

        $mine = @(Get-Content -LiteralPath (Join-Path (Join-Path $root 'markers') '01-alone.Tests.ps1.interval'))
        $start = [long] $mine[0]
        $end = [long] $mine[1]
        foreach ($other in @('02-other.Tests.ps1', '03-other.Tests.ps1')) {
            $theirs = @(Get-Content -LiteralPath (Join-Path (Join-Path $root 'markers') ($other + '.interval')))
            $overlaps = ([long] $theirs[0]) -lt $end -and ([long] $theirs[1]) -gt $start
            Assert-True (-not $overlaps) "$other ran inside the exclusive window."
        }
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'A bad AHKFLOW_SUITE_MAX_PARALLEL fails the run and names the variable' {
    $root = New-SuiteFixture
    try {
        Add-FakeSuite -Root $root -Name '01-pass.Tests.ps1' -Ending 'pass'
        Set-FixtureManifest -Root $root

        # 'Resolve-SuiteWorkerCount refuses a bad variable and names it' checks every bad value in
        # process. This one run proves the runner hands the variable over and stops on the refusal.
        $result = Invoke-RunnerInProcess -Argument @{ SuiteRoot = $root } -EnvVar @{ AHKFLOW_SUITE_MAX_PARALLEL = 'lots' }
        Assert-True ($result.ExitCode -eq 1) "Value 'lots' must fail the run, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True ($result.Output -match 'AHKFLOW_SUITE_MAX_PARALLEL') "The message must name the variable. Output: $($result.Output)"
        Assert-True ($result.Output -match 'lots') "The message must name the value. Output: $($result.Output)"
        Assert-True (-not (Test-MarkerExists -Root $root -Name '01-pass.Tests.ps1')) "No suite may run for value 'lots'."
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'A -MaxParallel that is not a whole number of at least one fails the run' {
    $root = New-SuiteFixture
    try {
        Add-FakeSuite -Root $root -Name '01-pass.Tests.ps1' -Ending 'pass'
        Set-FixtureManifest -Root $root

        # '1.5': the parameter promises a whole number. An [int] parameter would not enforce that:
        # PowerShell rounds '1.5' to 2 and '2.5' to 2 while binding, so both typos would run and
        # neither would run the number the caller wrote. The message must quote what was typed.
        #
        # $null: '-MaxParallel $null' is what an unset variable becomes at a call site. PowerShell
        # binds $null to '' for a text parameter, so the run must answer with its own message. The
        # sibling '-Suite $null' case covers the same accident on the other parameter.
        $values = @(
            @{ Value = '-1'; Expected = @('MaxParallel') }
            @{ Value = '1.5'; Expected = @('MaxParallel', '1\.5') }
            @{ Value = $null; Expected = @('MaxParallel must be a whole number') }
        )
        foreach ($case in $values) {
            $shown = if ($null -eq $case.Value) { '$null' } else { $case.Value }
            $result = Invoke-RunnerInProcess -Argument @{ SuiteRoot = $root; MaxParallel = $case.Value }
            Assert-True ($result.ExitCode -eq 1) "-MaxParallel $($shown): expected exit code 1, got $($result.ExitCode). Output: $($result.Output)"
            foreach ($pattern in $case.Expected) {
                Assert-True ($result.Output -match $pattern) "-MaxParallel $($shown): the message must match '$pattern'. Output: $($result.Output)"
            }
        }
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'An all-exclusive selection still reports a capped worker count' {
    $root = New-SuiteFixture
    try {
        # Nothing shares the pool here, so the count the run prints must still be a count it could
        # use. Capping only when at least one suite shares would print [int]::MaxValue instead,
        # which contradicts "the run never starts more workers than it has suites to share out".
        Add-FakeSuite -Root $root -Name '01-alone.Tests.ps1' -Ending 'pass'
        Add-FakeSuite -Root $root -Name '02-alone.Tests.ps1' -Ending 'pass'
        Set-FixtureManifest -Root $root -Entry @(
            [ordered]@{ name = '01-alone.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'exclusive'; reason = 'The case needs a selection that shares nothing.'; baselineSeconds = $null }
            [ordered]@{ name = '02-alone.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'exclusive'; reason = 'The case needs a selection that shares nothing.'; baselineSeconds = $null }
        )

        $result = Invoke-Driver -SuiteRoot $root -MaxParallel 2147483647
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True ($result.Output -match 'All 2 suite\(s\) passed\.') "Expected the all-passed summary line. Output: $($result.Output)"
        Assert-True ($result.Output -match 'Workers: 1\b') "An all-exclusive run must report one worker. Output: $($result.Output)"
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'A -MaxParallel far above the suite count still runs the suites' {
    $root = New-SuiteFixture
    try {
        # ForEach-Object -ThrottleLimit sizes its runspace pool from the number it is given, so a
        # large one throws 'Array dimensions exceeded supported range' before any suite starts.
        # [int]::MaxValue is a value the validation above accepts, which made it a green-looking
        # argument that killed the run. More workers than suites can never help, so the runner
        # caps the count at the number of shared suites.
        Add-FakeSuite -Root $root -Name '01-pass.Tests.ps1' -Ending 'pass'
        Add-FakeSuite -Root $root -Name '02-pass.Tests.ps1' -Ending 'pass'
        Set-FixtureManifest -Root $root

        $result = Invoke-Driver -SuiteRoot $root -MaxParallel 2147483647
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True ($result.Output -match 'All 2 suite\(s\) passed\.') "Expected the all-passed summary line. Output: $($result.Output)"

        # The printed count must be the one the run used, not the one the caller asked for.
        Assert-True ($result.Output -match 'Workers: 2\b') "The run must report the capped worker count. Output: $($result.Output)"
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'A run inside GitHub Actions wraps each suite in one pair of group markers' {
    $root = New-SuiteFixture
    try {
        Add-FakeSuite -Root $root -Name '01-pass.Tests.ps1' -Ending 'pass'
        Add-FakeSuite -Root $root -Name '02-pass.Tests.ps1' -Ending 'pass'
        Set-FixtureManifest -Root $root

        # 'An explicit -MaxParallel is named on the Workers line' checks that a run outside Actions
        # emits no group markers.
        $inside = Invoke-Driver -SuiteRoot $root -EnvVar @{ GITHUB_ACTIONS = 'true' }
        Assert-True (([regex]::Matches($inside.Output, '::group::')).Count -eq 2) "Expected two group markers. Output: $($inside.Output)"
        Assert-True (([regex]::Matches($inside.Output, '::endgroup::')).Count -eq 2) "Expected two endgroup markers. Output: $($inside.Output)"
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'A targeted run keeps the stored timings of every suite it did not select' {
    # A copy of the runner in a temporary tree, so this is a real run that saves timings without
    # touching the store the real runs read.
    $fakeRepo = Join-Path ([System.IO.Path]::GetTempPath()) ('ahkflow-suiterepo-' + [guid]::NewGuid().ToString('N'))
    try {
        New-Item -ItemType Directory -Path (Join-Path $fakeRepo 'scripts') -Force | Out-Null
        New-Item -ItemType Directory -Path (Join-Path $fakeRepo 'tests') -Force | Out-Null
        New-Item -ItemType Directory -Path (Join-Path $fakeRepo 'markers') -Force | Out-Null

        foreach ($name in @('run-powershell-suites.ps1', 'progress.common.ps1', 'progress.parallel.ps1', 'powershell-suites.common.ps1', 'suite-worker-count.common.ps1', 'test-lanes.common.ps1', 'gate-evidence.common.ps1', 'suite-budget.common.ps1')) {
            Copy-Item -LiteralPath (Join-Path $repoRoot "scripts/$name") -Destination (Join-Path $fakeRepo "scripts/$name")
        }

        foreach ($name in @('01-one.Tests.ps1', '02-two.Tests.ps1')) {
            Add-FakeSuite -Root $fakeRepo -Name $name -Ending 'pass'
            Move-Item -LiteralPath (Join-Path $fakeRepo $name) -Destination (Join-Path $fakeRepo "tests/$name")
        }

        $manifest = [ordered]@{ suites = @(
                [ordered]@{ name = '01-one.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = $null }
                [ordered]@{ name = '02-two.Tests.ps1'; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = $null }
            ) }
        Set-Content -LiteralPath (Join-Path $fakeRepo 'tests/powershell-suites.json') -Value ($manifest | ConvertTo-Json -Depth 6) -Encoding utf8

        $driver = Join-Path $fakeRepo 'scripts/run-powershell-suites.ps1'
        $timings = Join-Path $fakeRepo 'TestResults/progress/run-powershell-suites.json'

        # The seeded file is written directly. 'A run over the repository's own tests folder saves
        # its timings' already proves that a full run stores timings.
        #
        # Sentinels, so the run has to prove it did something. Checking only that both properties
        # exist would pass on a targeted run that failed before it started a suite: the seeded
        # file already holds both names. No fake suite takes anywhere near this long, so a value
        # that survives was copied and a value that changed was measured.
        # The third entry names a suite file that no longer exists, and the run must drop it.
        New-Item -ItemType Directory -Path (Split-Path -Parent $timings) -Force | Out-Null
        $seeded = [ordered]@{ '01-one.Tests.ps1' = 4242.4; '02-two.Tests.ps1' = 8484.8; 'deleted.Tests.ps1' = 42 }
        Set-Content -LiteralPath $timings -Value (([pscustomobject] $seeded) | ConvertTo-Json) -Encoding UTF8

        $targeted = Invoke-RunnerProcess -ArgumentList @('-NoProfile', '-File', $driver, '-Suite', '01-one*')
        Assert-True ($targeted.ExitCode -eq 0) "The targeted run must succeed, got exit code $($targeted.ExitCode). Output: $($targeted.Output)"

        $after = Get-Content -LiteralPath $timings -Raw | ConvertFrom-Json
        Assert-True ($null -ne $after.PSObject.Properties['02-two.Tests.ps1']) 'A targeted run must keep the other suite''s history.'
        Assert-True ($after.'02-two.Tests.ps1' -eq 8484.8) "The unselected suite's stored seconds must not change, got $($after.'02-two.Tests.ps1')."
        Assert-True ($null -ne $after.PSObject.Properties['01-one.Tests.ps1']) 'A targeted run must store the suite it ran.'
        Assert-True ($after.'01-one.Tests.ps1' -ne 4242.4) 'The selected suite must be measured again, not copied from the store.'
        Assert-True ($null -eq $after.PSObject.Properties['deleted.Tests.ps1']) 'An entry whose suite file is gone must be dropped.'
    } finally {
        Remove-Item -LiteralPath $fakeRepo -Recurse -Force -ErrorAction SilentlyContinue
    }
}

# A storing run needs a tree the runner treats as a repository of its own, with no -NoStore. The
# case above builds that same shape inline; this helper is the reusable form of it. Moving that
# case onto it is optional tidying, and this contract is what the new case below needs.
# -Suite names the suites, each of which gets a plain passing body. -Body overrides the body of any
# of them, as an array of script lines.
function New-StoringRepoFixture {
    param([string[]] $Suite, [hashtable] $Body = @{}, [switch] $CountSaves, [switch] $CountCoreProbes)

    $repo = Join-Path ([System.IO.Path]::GetTempPath()) ('ahkflow-suiterepo-' + [guid]::NewGuid().ToString('N'))
    try {
        foreach ($folder in @('scripts', 'tests', 'markers', 'TestResults/progress')) {
            New-Item -ItemType Directory -Path (Join-Path $repo $folder) -Force | Out-Null
        }
        foreach ($name in @('run-powershell-suites.ps1', 'progress.common.ps1', 'progress.parallel.ps1', 'powershell-suites.common.ps1', 'suite-worker-count.common.ps1', 'test-lanes.common.ps1', 'gate-evidence.common.ps1', 'suite-budget.common.ps1')) {
            Copy-Item -LiteralPath (Join-Path $repoRoot "scripts/$name") -Destination (Join-Path $repo "scripts/$name")
        }

        if ($CountSaves) {
            # Append a counting wrapper to the *copy* of the module, so a run in this fixture
            # records every actual call to Save-ProgressTimings. Reading the timings file proves
            # when the save landed; this proves how many times it ran, which no reading of the file
            # and no reading of the source can establish on its own. The real module is untouched.
            Add-Content -LiteralPath (Join-Path $repo 'scripts/progress.common.ps1') -Value @'

$global:AhkflowSaveTimingsInner = ${function:Save-ProgressTimings}
function Save-ProgressTimings {
    Add-Content -LiteralPath (Join-Path $PSScriptRoot '..\markers\savecalls') -Value 'called'
    & $global:AhkflowSaveTimingsInner @args
}
'@
        }

        if ($CountCoreProbes) {
            # The same trick as -CountSaves, on the reader this time. Reading the Workers line tells
            # you which number a branch chose; it cannot tell you whether the run asked the machine
            # to get there. Only a count can, and only a count fails when the probe drifts back
            # above the precedence chain. The real module is untouched.
            Add-Content -LiteralPath (Join-Path $repo 'scripts/suite-worker-count.common.ps1') -Value @'

$global:AhkflowCoreProbeInner = ${function:Get-PhysicalCoreCount}
function Get-PhysicalCoreCount {
    Add-Content -LiteralPath (Join-Path $PSScriptRoot '../markers/coreprobes') -Value 'called'
    & $global:AhkflowCoreProbeInner @args
}
'@
        }

        $entries = foreach ($name in $Suite) {
            if ($Body.ContainsKey($name)) {
                Set-Content -LiteralPath (Join-Path $repo "tests/$name") -Value ($Body[$name] -join [Environment]::NewLine) -Encoding utf8
            } else {
                Add-FakeSuite -Root $repo -Name $name -Ending 'pass'
                Move-Item -LiteralPath (Join-Path $repo $name) -Destination (Join-Path $repo "tests/$name")
            }
            [ordered]@{ name = $name; jobs = @('suites'); platform = @('windows', 'linux'); execution = 'parallel'; baselineSeconds = $null }
        }
        $manifest = [ordered]@{ suites = @($entries) }
        Set-Content -LiteralPath (Join-Path $repo 'tests/powershell-suites.json') -Value ($manifest | ConvertTo-Json -Depth 6) -Encoding utf8

        return $repo
    } catch {
        # The caller's try block only starts once this function has returned, so a failure part way
        # through here would otherwise leave the half-built tree in the temporary folder for good.
        Remove-Item -LiteralPath $repo -Recurse -Force -ErrorAction SilentlyContinue
        throw
    }
}

# Invoke-Driver runs the repository's own runner against a fixture suite folder. This runs the
# copy inside a fixture repository instead, so the run stores its timings there.
#
# The invocation is built as a -Command string, the same way Invoke-Driver builds its own. A
# "pwsh -File" call cannot carry a multi-value [string[]] argument: "-Suite a b" binds only "a",
# and "-Suite a,b" binds the single string "a,b". Passing the array inside "-Suite @('a','b')"
# is the only form that binds every pattern.
function Invoke-DriverAt {
    param([string] $Repo, [int] $MaxParallel = 0, [string[]] $Suite = @(), [hashtable] $EnvVar = @{})

    $command = "& $(ConvertTo-ScriptLiteral (Join-Path $Repo 'scripts/run-powershell-suites.ps1'))"
    if ($PSBoundParameters.ContainsKey('MaxParallel')) { $command += " -MaxParallel $MaxParallel" }
    if ($Suite.Count -gt 0) {
        $command += ' -Suite @(' + (($Suite | ForEach-Object { ConvertTo-ScriptLiteral $_ }) -join ',') + ')'
    }
    $command += '; exit $LASTEXITCODE'

    Invoke-WithEnvironment -EnvVar $EnvVar -Action {
        return Invoke-RunnerProcess -ArgumentList @('-NoProfile', '-Command', $command)
    }
}

Invoke-TestCase 'A missing manifest refuses the runner before any Suite starts' {
    $repo = New-StoringRepoFixture -Suite @('one.Tests.ps1')
    try {
        Remove-Item -LiteralPath (Join-Path $repo 'tests/powershell-suites.json')
        $result = Invoke-DriverAt -Repo $repo -MaxParallel 1
        Assert-True ($result.ExitCode -ne 0) 'A missing manifest must refuse the runner.'
        Assert-True ($result.Output -match 'powershell-suites\.json') 'The refusal must name the manifest.'
        Assert-True (-not (Test-Path (Join-Path $repo 'markers/one.Tests.ps1'))) 'No Suite may start without its manifest.'
    } finally { Remove-SuiteFixture $repo }
}

Invoke-TestCase 'Only the adaptive default asks the machine about its hardware' {
    # Backlog 145 review round 2, finding 1. The cases that read the Workers line prove which number
    # each branch picks. None of them would notice the probe moving back above the precedence chain,
    # because the number would not change - only the wasted CIM query would come back. So count the
    # calls instead of reading the output.
    # One suite is enough: the probe count does not depend on how many suites run.
    $repo = New-StoringRepoFixture -Suite @('01-a.Tests.ps1') -CountCoreProbes
    $probes = Join-Path $repo 'markers/coreprobes'
    try {
        $overrides = @(
            @{ Name = 'An explicit -MaxParallel'; MaxParallel = 2; Env = @{ AHKFLOW_SUITE_MAX_PARALLEL = $null; GITHUB_ACTIONS = $null } }
            @{ Name = 'AHKFLOW_SUITE_MAX_PARALLEL'; Env = @{ AHKFLOW_SUITE_MAX_PARALLEL = '2'; GITHUB_ACTIONS = $null } }
            @{ Name = 'GitHub Actions'; Env = @{ AHKFLOW_SUITE_MAX_PARALLEL = $null; GITHUB_ACTIONS = 'true' } }
        )

        foreach ($case in $overrides) {
            Remove-Item -LiteralPath $probes -Force -ErrorAction SilentlyContinue

            $result = if ($case.ContainsKey('MaxParallel')) {
                Invoke-DriverAt -Repo $repo -MaxParallel $case.MaxParallel -EnvVar $case.Env
            } else {
                Invoke-DriverAt -Repo $repo -EnvVar $case.Env
            }

            Assert-True ($result.ExitCode -eq 0) "$($case.Name): expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"

            $calls = @(if (Test-Path -LiteralPath $probes) { Get-Content -LiteralPath $probes }).Count
            Assert-True ($calls -eq 0) "$($case.Name) settles the count on its own, so it must not read the hardware. Got $calls call(s)."
        }

        Remove-Item -LiteralPath $probes -Force -ErrorAction SilentlyContinue
        $result = Invoke-DriverAt -Repo $repo -EnvVar @{ AHKFLOW_SUITE_MAX_PARALLEL = $null; GITHUB_ACTIONS = $null }
        Assert-True ($result.ExitCode -eq 0) "The default run must pass. Output: $($result.Output)"

        # Exactly one. Zero would mean the default stopped reading the machine; more than one would
        # mean the run pays for the query again on a path nobody intended.
        $calls = @(if (Test-Path -LiteralPath $probes) { Get-Content -LiteralPath $probes }).Count
        Assert-True ($calls -eq 1) "The adaptive default must read the hardware exactly once, got $calls call(s)."
    } finally {
        Remove-Item -LiteralPath $repo -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Invoke-TestCase 'The timings file is written once, after the last suite ends' {
    # The acceptance claim is "written once, after every selected suite ends". It takes three
    # checks, and this case carries two of them. Read them together with the position case below;
    # no single one of the three is the proof.
    #
    # The watcher is the behavioural half of "after". One suite finishes early; the other stays
    # alive and looks at the timings file after it has. A runner that saves from a per-suite
    # completion handler writes the file the moment 01-first ends, and the watcher then sees it.
    # The grace period only ever helps that bug show itself: a correct runner cannot write the file
    # during it, because the run has not ended, so a longer wait produces no false failure.
    #
    # What the watcher does not give is "after" in full. It samples at one instant, so a save
    # landing in the gap between that sample and the watcher's own exit would pass here. The gap is
    # milliseconds wide and it cannot be closed by sampling - any chain of watchers has a last one,
    # with the same gap after it. The position case below closes it from the source side instead.
    #
    # "Once" is the call count, and neither the watcher nor the source position gives it: two saves
    # that both land at the end look exactly like one, and a single call site can run twice. The
    # fixture's -CountSaves wrapper records every call, so the count is read rather than inferred.
    $fake = New-StoringRepoFixture -Suite @('01-first.Tests.ps1', '02-watcher.Tests.ps1') -CountSaves
    try {
        # Both bodies embed the fixture's own path, which only exists once the fixture is built, so
        # they are written here and not above. Every embedded path goes through
        # ConvertTo-ScriptLiteral, and the watcher times out on the monotonic counter for the same
        # reason Add-IntervalSuite does.
        $first = @(
            'Start-Sleep -Milliseconds 200'
            "Set-Content -LiteralPath $(ConvertTo-ScriptLiteral (Join-Path $fake 'markers\01-first.done')) -Value 'done' -Encoding ascii"
        )
        $watcher = @(
            "`$done = $(ConvertTo-ScriptLiteral (Join-Path $fake 'markers\01-first.done'))"
            "`$watch = [System.Diagnostics.Stopwatch]::StartNew()"
            'while ($watch.Elapsed.TotalSeconds -lt 15 -and -not (Test-Path -LiteralPath $done)) { Start-Sleep -Milliseconds 25 }'
            'if (-not (Test-Path -LiteralPath $done)) { throw ''01-first never finished; the watcher proved nothing.'' }'
            # Allow scheduling delays before checking for an incorrect per-suite save.
            'Start-Sleep -Milliseconds 1500'
            "`$timings = $(ConvertTo-ScriptLiteral (Join-Path $fake 'TestResults\progress\run-powershell-suites.json'))"
            "`$seen = if (Test-Path -LiteralPath `$timings) { 'present' } else { 'absent' }"
            "Set-Content -LiteralPath $(ConvertTo-ScriptLiteral (Join-Path $fake 'markers\sawtimings')) -Value `$seen -Encoding ascii"
        )
        Set-Content -LiteralPath (Join-Path $fake 'tests\01-first.Tests.ps1') -Value ($first -join [Environment]::NewLine) -Encoding utf8
        Set-Content -LiteralPath (Join-Path $fake 'tests\02-watcher.Tests.ps1') -Value ($watcher -join [Environment]::NewLine) -Encoding utf8

        $timings = Join-Path $fake 'TestResults\progress\run-powershell-suites.json'
        Assert-True (-not (Test-Path -LiteralPath $timings)) 'The fixture must start with no timings file.'

        $result = Invoke-DriverAt -Repo $fake -MaxParallel 2
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"

        $sawtimings = Join-Path $fake 'markers\sawtimings'
        Assert-True (Test-Path -LiteralPath $sawtimings) "The watcher suite never reached its sample. Output: $($result.Output)"
        $seen = (Get-Content -Raw -LiteralPath $sawtimings).Trim()
        Assert-True ($seen -eq 'absent') 'The timings file existed while a suite was still running; the save must land once, at the end.'

        # Exactly one call, counted at run time. A per-suite save writes one line per suite, and a
        # call site that runs twice writes two lines, whatever the file's final contents look like.
        $saveCalls = @(Get-Content -LiteralPath (Join-Path $fake 'markers\savecalls') -ErrorAction SilentlyContinue)
        Assert-True ($saveCalls.Count -eq 1) "Save-ProgressTimings ran $($saveCalls.Count) times; it must run exactly once per run."

        Assert-True (Test-Path -LiteralPath $timings) 'The run must write the timings file when it ends.'
        $stored = (Get-Content -Raw -LiteralPath $timings | ConvertFrom-Json)
        foreach ($name in @('01-first.Tests.ps1', '02-watcher.Tests.ps1')) {
            Assert-True ($stored.PSObject.Properties.Name -contains $name) "The timings file must carry $name."
        }
    } finally {
        Remove-Item -LiteralPath $fake -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Invoke-TestCase 'The one Save-ProgressTimings call sits at the top level, after the parallel loop' {
    # Position, which is what the two runtime checks cannot give. The watcher proves the file did
    # not exist at the instant it sampled, and the counter proves the save ran once. Neither rules
    # out a save that lands in the gap between the watcher's sample and the watcher's exit. That
    # gap is milliseconds wide, but it is real, and a claim of "only after every suite ends"
    # deserves better than a narrow window.
    #
    # This closes it from the other side. The call is at the script's top level: not in a function,
    # not in a script block, not in a loop. So it runs where it is written, and it is written after
    # the parallel pipeline. That pipeline does not return until every child has been processed, so
    # a call after it cannot run before the last suite ends. Position plus a counted single call is
    # the whole claim.
    $runner = Join-Path $repoRoot 'scripts/run-powershell-suites.ps1'
    $ast = [System.Management.Automation.Language.Parser]::ParseFile($runner, [ref] $null, [ref] $null)

    $calls = @($ast.FindAll({
                param($node)
                $node -is [System.Management.Automation.Language.CommandAst] -and
                $node.GetCommandName() -eq 'Save-ProgressTimings'
            }, $true))
    Assert-True ($calls.Count -eq 1) "Expected exactly one Save-ProgressTimings call site, found $($calls.Count)."

    # Walk to the root, not to the first named block. A function body has a named block of its own,
    # so stopping there would read a call inside Show-SuiteResult as top level.
    $nested = @()
    $node = $calls[0].Parent
    while ($null -ne $node) {
        if ($node -is [System.Management.Automation.Language.FunctionDefinitionAst] -or
            $node -is [System.Management.Automation.Language.ScriptBlockExpressionAst] -or
            $node -is [System.Management.Automation.Language.LoopStatementAst]) {
            $nested += $node.GetType().Name
        }
        $node = $node.Parent
    }
    Assert-True ($nested.Count -eq 0) "Save-ProgressTimings must be called at the top level of the script, but it is inside: $($nested -join ', ')."

    $parallel = @($ast.FindAll({
                param($node)
                $node -is [System.Management.Automation.Language.CommandAst] -and
                $node.GetCommandName() -eq 'ForEach-Object' -and
                $node.Extent.Text -like '*-Parallel*'
            }, $true))
    Assert-True ($parallel.Count -eq 1) "Expected exactly one parallel pipeline, found $($parallel.Count)."
    Assert-True ($calls[0].Extent.StartOffset -gt $parallel[0].Extent.EndOffset) 'The save must be written after the parallel loop, not before it.'
}

# --- Checks over this repository's own manifest ---

# One list of invariant suites, not two. Until backlog 127 the invariant job kept its own copy of
# the five names, and a case here compared the two copies and kept them in step. The copy is gone:
# scripts/ci/check-repo-invariants.ps1 now calls the runner with -Job invariants, so the manifest
# is the only list. tests/RepoInvariantsCiJob.Tests.ps1 reads that invocation.
#
# What is left to check here is that the second copy stays gone. A future edit that reintroduces a
# suite-name list inside that script would put the drift back without failing anything else.
Invoke-TestCase 'check-repo-invariants.ps1 holds no second copy of the suite list' {
    $checkScript = Join-Path (Split-Path -Parent $PSScriptRoot) 'scripts/ci/check-repo-invariants.ps1'
    $ast = [System.Management.Automation.Language.Parser]::ParseFile($checkScript, [ref] $null, [ref] $null)

    # Read the syntax tree, never the file text. The parser drops comments, so the description
    # block at the top may name a suite freely without counting as a second list.
    $named = @($ast.FindAll({
                param($node)
                $node -is [System.Management.Automation.Language.StringConstantExpressionAst] -and
                $node.Value -like '*.Tests.ps1'
            }, $true) | ForEach-Object { $_.Value })

    Assert-True ($named.Count -eq 0) "check-repo-invariants.ps1 must name no suite in code; the manifest is the list. Found: $($named -join ', ')"
}

# The Codex suite runs on Linux in its own job, because the bash setup script it compares against
# refuses to run under Windows Git Bash. It is the only suite outside the suites job.
Invoke-TestCase 'CodexSkillsHashParity is the only suite outside the suites job' {
    $manifestPath = Join-Path $PSScriptRoot 'powershell-suites.json'
    $onDisk = @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.Tests.ps1' -File | ForEach-Object { $_.Name })
    $outside = @(Read-SuiteManifest -Path $manifestPath -DiscoveredName $onDisk |
            Where-Object { $_.Jobs -notcontains 'suites' } | ForEach-Object { $_.Name })

    Assert-True ($outside.Count -eq 1) "Expected one suite outside the suites job, got: $($outside -join ', ')"
    Assert-True ($outside[0] -eq 'CodexSkillsHashParity.Tests.ps1') "Got: $($outside[0])"
}

# Every case here passes -LogicalProcessorCount. The parameter defaults to the real machine, which
# is 16 on the laptop this rule was measured on and 4 on a GitHub runner, and the count is now
# capped by it. A case that left it out would assert a different number in each place.
Invoke-TestCase 'The default worker count is 75% of the physical cores, rounded down' {
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount 8 -LogicalProcessorCount 16) -eq 6) 'Eight physical cores must give six workers.'
    # Five is the case that tells 75% from 80%: three workers, where 80% would give four.
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount 5 -LogicalProcessorCount 16) -eq 3) 'Five physical cores must give three workers, not four.'
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount 4 -LogicalProcessorCount 16) -eq 3) 'Four physical cores must give three workers.'
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount 3 -LogicalProcessorCount 16) -eq 2) 'Three physical cores must give two workers, not two and a quarter.'
}

Invoke-TestCase 'The default worker count never rises above eight or drops below one' {
    # The ceiling is the number this repository has run with for months. Nobody has measured a
    # machine bigger than eight cores, so the rule stops there rather than guessing.
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount 16 -LogicalProcessorCount 32) -eq 8) 'Sixteen physical cores must cap at eight, not twelve.'
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount 64 -LogicalProcessorCount 128) -eq 8) 'A large machine must cap at eight.'
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount 2 -LogicalProcessorCount 16) -eq 1) 'Two physical cores round down to one, not to zero.'
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount 1 -LogicalProcessorCount 16) -eq 1) 'One physical core must give one worker.'
}

Invoke-TestCase 'The default worker count never exceeds the processors the run may actually use' {
    # Win32_Processor and /proc/cpuinfo both describe the machine. Neither knows about process
    # affinity or a container CPU limit, and [Environment]::ProcessorCount does: .NET reports the
    # processors available to this process. Eight cores behind a two-processor limit must start
    # two workers, not six.
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount 8 -LogicalProcessorCount 2) -eq 2) 'Eight cores behind two processors must give two workers.'
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount 16 -LogicalProcessorCount 4) -eq 4) 'The processor limit wins over the ceiling of eight.'
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount 8 -LogicalProcessorCount 1) -eq 1) 'A single available processor must give one worker.'
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount 8 -LogicalProcessorCount 16) -eq 6) 'A machine with room to spare keeps the 75% number.'
}

Invoke-TestCase 'A refused hardware query reports nothing rather than failing the run' {
    # The reader promises never to throw. These two cases are the only deterministic proof of that
    # promise: the real machine always answers, so the catch blocks would otherwise never run.
    Assert-True ((Get-WindowsPhysicalCoreCount -Query { throw 'Access denied' }) -eq 0) 'A refused CIM query must report zero.'
    Assert-True ((Get-LinuxPhysicalCoreCount -ReadCpuInfo { throw 'No such file or directory' }) -eq 0) 'An unreadable /proc/cpuinfo must report zero.'
    Assert-True ((Get-WindowsPhysicalCoreCount -Query { @() }) -eq 0) 'A CIM query that names no processor must report zero.'
}

Invoke-TestCase 'The Windows reader sums the cores of every processor package' {
    # NumberOfCores is per package, so a two-socket machine needs the sum, not the first row.
    $twoSockets = { @([pscustomobject]@{ NumberOfCores = 4 }, [pscustomobject]@{ NumberOfCores = 4 }) }
    Assert-True ((Get-WindowsPhysicalCoreCount -Query $twoSockets) -eq 8) 'Two four-core packages must report eight.'

    $onePackage = { @([pscustomobject]@{ NumberOfCores = 8 }) }
    Assert-True ((Get-WindowsPhysicalCoreCount -Query $onePackage) -eq 8) 'One eight-core package must report eight.'
}

Invoke-TestCase 'The Linux reader counts the cores its cpuinfo text names' {
    $text = @(
        'processor : 0', 'physical id : 0', 'core id : 0', ''
        'processor : 1', 'physical id : 0', 'core id : 1', ''
    ) -join "`n"

    Assert-True ((Get-LinuxPhysicalCoreCount -ReadCpuInfo { $text }) -eq 2) 'Two distinct core ids must report two.'
}

Invoke-TestCase 'The printed reason names the bound that actually decided the number' {
    # Backlog 145 review finding 4. Printing 75% of 16 physical cores next to a worker count of 8
    # invites the reader to check the arithmetic and conclude the run is broken.
    $plain = Get-DefaultSuiteWorkerReason -PhysicalCoreCount 8 -LogicalProcessorCount 16
    Assert-True ($plain -eq '75% of 8 physical cores') "Unbounded case must state the rule alone. Got: $plain"

    $ceiling = Get-DefaultSuiteWorkerReason -PhysicalCoreCount 16 -LogicalProcessorCount 32
    Assert-True ($ceiling -match 'is 12, capped at the ceiling of eight') "The ceiling must be named. Got: $ceiling"

    $processors = Get-DefaultSuiteWorkerReason -PhysicalCoreCount 8 -LogicalProcessorCount 2
    Assert-True ($processors -match 'is 6, capped at 2 available processors') "The processor limit must be named. Got: $processors"

    $floor = Get-DefaultSuiteWorkerReason -PhysicalCoreCount 1 -LogicalProcessorCount 16
    Assert-True ($floor -match 'is 0, raised to the floor of one') "The floor must be named. Got: $floor"

    # The unreadable branch has two bounds of its own: the ceiling of eight and the logical
    # processor count. The reason must name whichever one set the number, not always say "eight".
    $unreadableCeiling = Get-DefaultSuiteWorkerReason -PhysicalCoreCount 0 -LogicalProcessorCount 16
    Assert-True ($unreadableCeiling -match 'physical cores unreadable') "The fallback must say why. Got: $unreadableCeiling"
    Assert-True ($unreadableCeiling -match 'capped at the ceiling of eight') "The fallback ceiling must be named when it decided the count. Got: $unreadableCeiling"

    $unreadableProcessors = Get-DefaultSuiteWorkerReason -PhysicalCoreCount 0 -LogicalProcessorCount 4
    Assert-True ($unreadableProcessors -match 'physical cores unreadable') "The fallback must say why. Got: $unreadableProcessors"
    Assert-True ($unreadableProcessors -notmatch 'eight') "The fallback must not name a cap of eight when four processors decided the count. Got: $unreadableProcessors"
    Assert-True ($unreadableProcessors -match '4 available processors') "The fallback must name the processor count that decided it. Got: $unreadableProcessors"
}

Invoke-TestCase 'An unreadable physical core count falls back to the logical count capped at eight' {
    # The fallback is the rule this change replaces. A machine we cannot measure keeps the number
    # it has been running with all along.
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount 0 -LogicalProcessorCount 16) -eq 8) 'The fallback must cap at eight.'
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount 0 -LogicalProcessorCount 4) -eq 4) 'The fallback must use the logical count below the cap.'
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount -1 -LogicalProcessorCount 4) -eq 4) 'A negative count is unreadable too.'
}

Invoke-TestCase 'AllProcessors uses every logical processor and ignores the physical count' {
    # A GitHub runner is nobody's desk. Nothing there needs the machine kept usable, so the run
    # takes what the machine has. The physical count is passed and must make no difference.
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount 2 -LogicalProcessorCount 4 -AllProcessors) -eq 4) 'A four-processor runner must use four workers.'
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount 8 -LogicalProcessorCount 16 -AllProcessors) -eq 16) 'AllProcessors must not cap at eight.'
    Assert-True ((Get-DefaultSuiteWorkerCount -PhysicalCoreCount 0 -LogicalProcessorCount 0 -AllProcessors) -eq 1) 'The floor of one still holds.'
}

# Backlog 195. The precedence chain is tested here, in process, branch by branch. The runner cases
# further down keep one run each for the Actions branch and a bad variable, and the -MaxParallel
# cases keep theirs, so a runner that stops calling this function, or calls it wrongly, still fails.
Invoke-TestCase 'Resolve-SuiteWorkerCount picks -MaxParallel over the variable and GitHub Actions' {
    $sizing = Resolve-SuiteWorkerCount -MaxParallel '3' -MaxParallelGiven -EnvMaxParallel '2' -InActions
    Assert-True ($null -eq $sizing.Error) "No error expected. Got: $($sizing.Error)"
    Assert-True ($sizing.Count -eq 3) "The explicit value must win. Got: $($sizing.Count)"
    Assert-True ($sizing.Source -eq '-MaxParallel') "The source must name the parameter. Got: $($sizing.Source)"
    Assert-True ($null -eq $sizing.PhysicalCoreCount) 'An explicit value must not read the hardware.'
}

Invoke-TestCase 'Resolve-SuiteWorkerCount picks the variable over GitHub Actions' {
    # Once on each side of the Actions branch, so the variable is proved to win over both defaults.
    foreach ($inActions in @($false, $true)) {
        $sizing = Resolve-SuiteWorkerCount -EnvMaxParallel '2' -InActions:$inActions
        Assert-True ($null -eq $sizing.Error) "InActions=$($inActions): no error expected. Got: $($sizing.Error)"
        Assert-True ($sizing.Count -eq 2) "InActions=$($inActions): the variable must win. Got: $($sizing.Count)"
        Assert-True ($sizing.Source -eq 'AHKFLOW_SUITE_MAX_PARALLEL') "InActions=$($inActions): the source must name the variable. Got: $($sizing.Source)"
        Assert-True ($null -eq $sizing.PhysicalCoreCount) "InActions=$($inActions): the variable must not read the hardware."
    }
}

Invoke-TestCase 'Resolve-SuiteWorkerCount refuses a bad variable and names it' {
    foreach ($bad in @('lots', '0', '-2', '2.5')) {
        $sizing = Resolve-SuiteWorkerCount -EnvMaxParallel $bad
        Assert-True ($sizing.Error -match 'AHKFLOW_SUITE_MAX_PARALLEL') "Value '$bad': the message must name the variable. Got: $($sizing.Error)"
        Assert-True ($sizing.Error -match [regex]::Escape($bad)) "Value '$bad': the message must name the value. Got: $($sizing.Error)"
        Assert-True ($sizing.Count -eq 0) "Value '$bad': a refused value must leave the count at 0. Got: $($sizing.Count)"
    }
}

Invoke-TestCase 'Resolve-SuiteWorkerCount uses every logical processor inside GitHub Actions' {
    # A hosted runner has fewer physical cores than processors, and 75% of them would cut the CI
    # job to a quarter of the lanes it uses today.
    $sizing = Resolve-SuiteWorkerCount -InActions
    Assert-True ($sizing.Count -eq [Math]::Max(1, [Environment]::ProcessorCount)) "Actions must take every processor. Got: $($sizing.Count)"
    Assert-True ($sizing.Source -match 'GitHub Actions') "The source must name GitHub Actions. Got: $($sizing.Source)"
    Assert-True ($null -eq $sizing.PhysicalCoreCount) 'The Actions branch must not read the hardware.'
}

Invoke-TestCase 'Resolve-SuiteWorkerCount reads the hardware only by default' {
    # A blank variable is no value, so it must fall through to the default.
    $sizing = Resolve-SuiteWorkerCount -EnvMaxParallel '   '
    $expected = Get-DefaultSuiteWorkerCount -PhysicalCoreCount (Get-PhysicalCoreCount) -LogicalProcessorCount ([Environment]::ProcessorCount)
    Assert-True ($null -eq $sizing.Error) "No error expected. Got: $($sizing.Error)"
    Assert-True ($sizing.Count -eq $expected) "Expected the default worker count $expected. Got: $($sizing.Count)"
    Assert-True ($sizing.Source.StartsWith('default: ')) "The source must say the number came from the default. Got: $($sizing.Source)"
    Assert-True ($null -ne $sizing.PhysicalCoreCount) 'The default must hand back the core count it read, for the Lane proposal.'
}

Invoke-TestCase 'The cpuinfo parser counts physical cores, not hardware threads' {
    # Two cores, two threads each. Four processor blocks, two distinct core ids.
    $text = @(
        'processor : 0', 'physical id : 0', 'core id : 0', ''
        'processor : 1', 'physical id : 0', 'core id : 1', ''
        'processor : 2', 'physical id : 0', 'core id : 0', ''
        'processor : 3', 'physical id : 0', 'core id : 1', ''
    ) -join "`n"

    $count = ConvertFrom-ProcCpuInfoCoreCount -Text $text
    Assert-True ($count -eq 2) "Expected two cores, got $count."
}

Invoke-TestCase 'The cpuinfo parser counts a second socket separately' {
    # Core id 0 exists on both sockets and must not collapse into one core.
    $text = @(
        'processor : 0', 'physical id : 0', 'core id : 0', ''
        'processor : 1', 'physical id : 1', 'core id : 0', ''
    ) -join "`n"

    $count = ConvertFrom-ProcCpuInfoCoreCount -Text $text
    Assert-True ($count -eq 2) "Two sockets with one core each must give two, got $count."
}

Invoke-TestCase 'The cpuinfo parser reports nothing when the text names no cores' {
    # An ARM board lists processors and no core id. Nothing there says how many physical cores sit
    # behind them, so the answer is zero and the caller falls back.
    $arm = @('processor : 0', 'model name : Cortex-A72', '', 'processor : 1', 'model name : Cortex-A72', '') -join "`n"

    Assert-True ((ConvertFrom-ProcCpuInfoCoreCount -Text $arm) -eq 0) 'Text with no core id must report zero.'
    Assert-True ((ConvertFrom-ProcCpuInfoCoreCount -Text '') -eq 0) 'Empty text must report zero.'
    Assert-True ((ConvertFrom-ProcCpuInfoCoreCount -Text 'nonsense') -eq 0) 'Text that is not cpuinfo must report zero.'
}

Invoke-TestCase 'A run inside GitHub Actions uses every logical processor' {
    # The whole point of the branch: a hosted runner has fewer physical cores than processors, and
    # 75% of them would cut the CI job to a quarter of the lanes it uses today.
    #
    # The Resolve-SuiteWorkerCount cases prove the branch in process. This run proves the runner
    # passes -InActions on. DOTNET_PROCESSOR_COUNT makes the child report two processors, fewer
    # than the three suites, so the shared-suite cap cannot hide a wrong count.
    # AHKFLOW_SUITE_MAX_PARALLEL is cleared because a developer may have set it in their own
    # shell, and it would win over the Actions branch.
    $root = New-SuiteFixture
    try {
        foreach ($name in @('01-a.Tests.ps1', '02-b.Tests.ps1', '03-c.Tests.ps1')) {
            Add-FakeSuite -Root $root -Name $name -Ending 'pass'
        }
        Set-FixtureManifest -Root $root

        $result = Invoke-Driver -SuiteRoot $root -EnvVar @{ AHKFLOW_SUITE_MAX_PARALLEL = $null; GITHUB_ACTIONS = 'true'; DOTNET_PROCESSOR_COUNT = '2' }
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True ($result.Output -match 'Workers: 2 \(GitHub Actions: all 2 logical processors\)') "Actions must take every processor. Output: $($result.Output)"
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

Invoke-TestCase 'An explicit -MaxParallel is named on the Workers line' {
    $root = New-SuiteFixture
    try {
        foreach ($name in @('01-a.Tests.ps1', '02-b.Tests.ps1', '03-c.Tests.ps1')) {
            Add-FakeSuite -Root $root -Name $name -Ending 'pass'
        }
        Set-FixtureManifest -Root $root

        # The variable is unusable, so a run that read it would fail. The explicit value must win
        # before the variable is even considered. GITHUB_ACTIONS is cleared, so this run also
        # proves that a run outside Actions emits no group markers.
        $result = Invoke-Driver -SuiteRoot $root -MaxParallel 2 -EnvVar @{ AHKFLOW_SUITE_MAX_PARALLEL = 'lots'; GITHUB_ACTIONS = $null }
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True ($result.Output -match 'Workers: 2 \(-MaxParallel\)') "The parameter must win and be named. Output: $($result.Output)"
        Assert-True ($result.Output -notmatch '::group::') "A run outside Actions must emit no group markers. Output: $($result.Output)"
    } finally {
        Remove-SuiteFixture -Root $root
    }
}

# Lane runner integration cases. All pools and runner copies are temporary.
. (Join-Path $repoRoot 'scripts/test-lanes.common.ps1')
. (Join-Path $repoRoot 'tests/LanePool.Common.ps1')

function New-LaneRunnerFixture {
    param([int] $Count = 2, [switch] $Bypass)
    $root = New-StoringRepoFixture -Suite @(1..$Count | ForEach-Object { "suite-$_.Tests.ps1" })
    $items = [Collections.Generic.List[object]]::new()
    foreach ($i in 1..$Count) {
        $base = Join-Path $root "tests/suite-$i"
        Add-LaneIntervalSuite -Suite $items -Tag "suite-$i" -StartPath "$base.start" -ReleasePath "$base.release" -FinishPath "$base.finish"
    }
    # Each signal acknowledges a real acquisition retry in a distinct Worker.
    Add-Content -LiteralPath (Join-Path $root 'scripts/test-lanes.common.ps1') -Value @'
$fixtureRegister = ${function:Register-AhkFlowLaneRun}
function Register-AhkFlowLaneRun {
    param($PoolRoot, $Mode, $Checkout)
    $run = & $fixtureRegister -PoolRoot $PoolRoot -Mode $Mode -Checkout $Checkout
    $run | Add-Member -NotePropertyName ParentIdentity -NotePropertyValue $run
    $run | Add-Member -NotePropertyName ParentPrinted -NotePropertyValue $run.Printed
    $run
}
function Wait-AhkFlowLaneRetry {
    param($Run)
    if ($null -eq $Run) { throw 'The Worker retry lost its parent run.' }
    if (-not [object]::ReferenceEquals($Run, $Run.ParentIdentity)) { throw 'The Worker retry cloned its parent run.' }
    if (-not [object]::ReferenceEquals($Run.Printed, $Run.ParentPrinted)) { throw 'The Worker retry cloned its parent Printed dictionary.' }
    $thread = [Threading.Thread]::CurrentThread.ManagedThreadId
    $signal = Join-Path $PSScriptRoot ("../markers/wait-$thread")
    if (-not [IO.File]::Exists($signal)) {
        $winner = $Run.Printed.TryAdd('fixture-worker-race', $true)
        $pending = Join-Path $PSScriptRoot ("../markers/pending-$thread")
        [IO.File]::WriteAllText($pending, [string]$winner)
        [IO.File]::Move($pending, $signal)
    }
    Write-AhkFlowLaneSharingLine -Run $Run
    Start-Sleep -Milliseconds 50
}
'@
    if ($Bypass) {
        Add-Content -LiteralPath (Join-Path $root 'scripts/test-lanes.common.ps1') -Value 'function Enter-AhkFlowLanes { param($PoolRoot, $Share, $Proposal, $Run); return $null }'
    }
    [pscustomobject]@{ Root = $root; Items = $items }
}

function Start-LaneRunnerFixture {
    param($Fixture, $Pool, [int] $Workers = 2, [switch] $Off)
    Use-LaneEnvironment -Value @{ AHKFLOW_TEST_LANES_ROOT = $Pool.Root; AHKFLOW_TEST_LANES = $(if ($Off) { 'off' } else { '' }) } -Body {
        $driver = ConvertTo-ScriptLiteral (Join-Path $Fixture.Root 'scripts/run-powershell-suites.ps1')
        $summary = ConvertTo-ScriptLiteral (Join-Path $Fixture.Root 'summary.md')
        $command = '$env:GITHUB_STEP_SUMMARY=' + $summary + '; & ' + $driver + " -MaxParallel $Workers; exit " + '$LASTEXITCODE'
        Start-LaneChildProcess -ArgumentList @('-NoProfile', '-EncodedCommand', (ConvertTo-LaneEncodedCommand $command))
    }
}

function Wait-LaneRunnerState {
    param($Fixture, [int] $Starts, [int] $Waiters = 0, $Child)
    $watch = [Diagnostics.Stopwatch]::StartNew()
    while ($watch.Elapsed.TotalSeconds -lt 20) {
        $started = @($Fixture.Items | Where-Object { Test-Path -LiteralPath "$($_.StartPath).done" })
        $waits = @(Get-ChildItem -LiteralPath (Join-Path $Fixture.Root 'markers') -Filter 'wait-*')
        if ($started.Count -gt $Starts) { throw "Admission cap violated: expected $Starts starts, got $($started.Count)." }
        if ($started.Count -eq $Starts -and $waits.Count -ge $Waiters) { return ,$started }
        if ($Child.Process.HasExited) { throw "Runner exited before controlled state: $($Child.Stdout.Result) $($Child.Stderr.Result)" }
        Start-Sleep -Milliseconds 50
    }
    throw "Runner never acknowledged $Starts starts and $Waiters acquisition waits."
}

function Assert-LaneRunnerCompleted {
    param([object[]] $Fixtures, [object[]] $Children, [int] $Peak, [switch] $Off)
    $intervals = foreach ($fixture in $Fixtures) {
        foreach ($item in $fixture.Items) {
            [pscustomobject]@{ Start = [long](Wait-LanePath $item.StartPath 20); End = [long](Wait-LanePath $item.FinishPath 20) }
        }
    }
    Assert-True ((Get-LanePeakOverlap -Intervals @($intervals)) -eq $Peak) "Expected combined peak $Peak."
    $holders = @()
    foreach ($fixture in $Fixtures) {
        $markers = @($fixture.Items | ForEach-Object { [string](Get-Content -LiteralPath "$($_.StartPath).holder" -Raw) } | ForEach-Object { $_.Trim() } | Sort-Object -Unique)
        Assert-True ($markers.Count -eq 1) 'Each runner must propagate one marker to every Suite.'
        if (-not $Off) { Assert-True ($markers[0] -match '^\d+$') 'Owner marker must be a PID.' }
        $holders += $markers
    }
    if ($Fixtures.Count -eq 2) { Assert-True ($holders[0] -ne $holders[1]) 'Independent runners need different holder markers.' }
    foreach ($child in $Children) {
        $result = Wait-LaneChildProcess $child 20
        Assert-True ($result.ExitCode -eq 0) "Runner failed: $($result.Output) $($result.Error)"
        if (-not $Off) { Assert-True ($result.Output -match '(?m)^Lanes: shared pool; one per Suite\s*$') 'Owner status must not claim a proposed capacity.' }
        Assert-True (([regex]::Matches($result.Output, 'Sharing the test Lane pool with:')).Count -le 1) 'Workers must share the once-only diagnostic dictionary.'
    }
}

function Invoke-TwoRunnerLaneProof {
    param([switch] $Bypass)
    $pool = New-PinnedLanePool 2
    $a = $null; $b = $null; $childA = $null; $childB = $null
    try {
        $a = New-LaneRunnerFixture
        $b = New-LaneRunnerFixture -Bypass:$Bypass
        $childA = Start-LaneRunnerFixture $a $pool
        $null = Wait-LaneRunnerState $a 2 -Child $childA
        Assert-True ((Get-RunLaneCount $pool) -eq 2) 'A must hold both Lane locks.'
        $childB = Start-LaneRunnerFixture $b $pool
        $null = Wait-LaneRunnerState $b 0 -Waiters 2 -Child $childB
        $votes = @(Get-ChildItem (Join-Path $b.Root 'markers') -Filter 'wait-*' | ForEach-Object { Get-Content $_.FullName -Raw })
        Assert-True ($votes.Count -eq 2 -and @($votes | Where-Object { $_ -eq 'True' }).Count -eq 1 -and @($votes | Where-Object { $_ -eq 'False' }).Count -eq 1) 'The two blocked Workers must produce one dictionary winner and one loser.'
        foreach ($item in $a.Items) { Publish-LaneSignal $item.ReleasePath }
        $null = Wait-LaneRunnerState $b 2 -Child $childB
        foreach ($item in $b.Items) { Publish-LaneSignal $item.ReleasePath }
        Assert-LaneRunnerCompleted -Fixtures @($a, $b) -Children @($childA, $childB) -Peak 2
        Assert-True (([regex]::Matches($childB.Stdout.Result, 'Sharing the test Lane pool with:')).Count -eq 1) 'Runner B must print exactly one sharing line.'
    } finally {
        Stop-LaneChildProcess $childA
        Stop-LaneChildProcess $childB
        foreach ($fixture in @($a, $b)) { if ($fixture) { Remove-SuiteFixture $fixture.Root } }
        Remove-PinnedLanePool $pool
    }
}

# Lanes on only. The acquisition-failure case stubs Open-AhkFlowLaneFile to throw and runs the off
# role, so off mode cannot touch the pool, and a peak of 4 at -MaxParallel 4 is plain pool sizing.
Invoke-TestCase 'Lane one runner admits exactly two of four Workers' {
    foreach ($off in @($false)) {
        $pool = New-PinnedLanePool 2; $fixture = $null; $child = $null
        try {
            $fixture = New-LaneRunnerFixture -Count 4
            $child = Start-LaneRunnerFixture $fixture $pool -Workers 4 -Off:$off
            $expected = if ($off) { 4 } else { 2 }
            $waiters = if ($off) { 0 } else { 2 }
            $started = Wait-LaneRunnerState $fixture $expected -Waiters $waiters -Child $child
            Assert-True ((Get-RunLaneCount $pool) -eq $(if ($off) { 0 } else { 2 })) 'Lane locks must match admission.'
            foreach ($item in $started) { Publish-LaneSignal $item.ReleasePath }
            # Release each Suite once. A second write can hit the file while the Suite reads it, and Windows refuses that write.
            foreach ($item in $fixture.Items) {
                Wait-LanePath $item.StartPath 20 -Child $child | Out-Null
                if (-not (Test-Path -LiteralPath "$($item.ReleasePath).done")) { Publish-LaneSignal $item.ReleasePath }
            }
            Assert-LaneRunnerCompleted -Fixtures @($fixture) -Children @($child) -Peak $expected -Off:$off
        } finally {
            Stop-LaneChildProcess $child
            if ($fixture) { Remove-SuiteFixture $fixture.Root }
            Remove-PinnedLanePool $pool
        }
    }
}
Invoke-TestCase 'Lane two checkout runners enforce one combined cap' { Invoke-TwoRunnerLaneProof }
Invoke-TestCase 'Lane owner hardware query is once with adaptive sizing or explicit Workers' {
    $pool = New-PinnedLanePool 2
    $repo = New-StoringRepoFixture -Suite @('one.Tests.ps1') -CountCoreProbes
    try {
        foreach ($explicit in @($false, $true)) {
            $probes = Join-Path $repo 'markers/coreprobes'
            Remove-Item -LiteralPath $probes -Force -ErrorAction SilentlyContinue
            $argsForRun = @{ Repo = $repo; EnvVar = @{ AHKFLOW_TEST_LANES_ROOT = $pool.Root; AHKFLOW_TEST_LANES_HOLDER = ''; AHKFLOW_TEST_LANES = ''; GITHUB_ACTIONS = ''; AHKFLOW_SUITE_MAX_PARALLEL = '' } }
            if ($explicit) { $argsForRun.MaxParallel = 2 }
            $result = Invoke-DriverAt @argsForRun
            Assert-True ($result.ExitCode -eq 0) $result.Output
            $calls = @(if (Test-Path $probes) { Get-Content $probes }).Count
            Assert-True ($calls -eq 1) "Owner needs exactly one hardware query, got $calls (explicit=$explicit)."
        }
    } finally { Remove-SuiteFixture $repo; Remove-PinnedLanePool $pool }
}
Invoke-TestCase 'Lane nested and off preserve incoming marker and never open pool files' {
    $repo = New-StoringRepoFixture -Suite @('one.Tests.ps1') -Body @{ 'one.Tests.ps1' = @('Write-Host "inherited=$env:AHKFLOW_TEST_LANES_HOLDER"') } -CountCoreProbes
    $pool = New-PinnedLanePool 2
    try {
        Add-Content -LiteralPath (Join-Path $repo 'scripts/test-lanes.common.ps1') -Value 'function Open-AhkFlowLaneFile { throw "Unexpected pool open" }'
        foreach ($role in @('nested', 'off')) {
            $result = Invoke-DriverAt -Repo $repo -MaxParallel 2 -EnvVar @{ AHKFLOW_TEST_LANES_ROOT = $pool.Root; AHKFLOW_TEST_LANES_HOLDER = '12345'; AHKFLOW_TEST_LANES = $(if ($role -eq 'off') { 'off' } else { '' }) }
            Assert-True ($result.ExitCode -eq 0) $result.Output
            Assert-True ($result.Output -match 'inherited=12345') 'Incoming marker must be preserved.'
            Assert-True ($result.Output -match $(if ($role -eq 'off') { 'Lanes:.*AHKFLOW_TEST_LANES=off' } else { 'Lanes:.*12345' })) "Missing $role status. $($result.Output)"
        }
        Assert-True (-not (Test-Path (Join-Path $repo 'markers/coreprobes'))) 'Nested/off explicit Workers must not query hardware.'
    } finally { Remove-SuiteFixture $repo; Remove-PinnedLanePool $pool }
}
Invoke-TestCase 'Lane invalid opt-out fails before any Suite starts' {
    $repo = New-StoringRepoFixture -Suite @('one.Tests.ps1')
    $pool = New-PinnedLanePool 2
    try {
        $result = Invoke-RunnerInProcess -RunnerPath (Join-Path $repo 'scripts/run-powershell-suites.ps1') -Argument @{ MaxParallel = '1' } -EnvVar @{ AHKFLOW_TEST_LANES_ROOT = $pool.Root; AHKFLOW_TEST_LANES_HOLDER = ''; AHKFLOW_TEST_LANES = 'false' }
        Assert-True ($result.ExitCode -ne 0) 'Invalid opt-out must fail.'
        # Every exception becomes exit code 1 in the runspace, so only the text proves which refusal ran.
        Assert-True ($result.Output -match "AHKFLOW_TEST_LANES must be empty or 'off'\. Got 'false'\.") "Invalid opt-out must name the setting. $($result.Output)"
        Assert-True (-not (Test-Path (Join-Path $repo 'markers/one.Tests.ps1'))) 'Invalid opt-out started a Suite.'
    } finally { Remove-SuiteFixture $repo; Remove-PinnedLanePool $pool }
}
Invoke-TestCase 'Lane acquisition failures produce named failures in exclusive and parallel execution' {
    # Two entries per path prove the runner continues after each refusal. The missing-result
    # fallback also prints FAILED for a Suite, so the catch-path message must appear once per Suite.
    $pool = New-PinnedLanePool 2
    $repo = New-StoringRepoFixture -Suite @('one.Tests.ps1', 'two.Tests.ps1', 'three.Tests.ps1', 'four.Tests.ps1')
    try {
        $manifestPath = Join-Path $repo 'tests/powershell-suites.json'
        $manifest = Get-Content $manifestPath -Raw | ConvertFrom-Json
        foreach ($exclusive in @($manifest.suites | Where-Object { $_.name -in @('one.Tests.ps1', 'two.Tests.ps1') })) {
            $exclusive.execution = 'exclusive'
            $exclusive | Add-Member -NotePropertyName reason -NotePropertyValue 'Controlled exclusive acquisition fixture.'
        }
        $manifest | ConvertTo-Json -Depth 6 | Set-Content $manifestPath
        Add-Content -LiteralPath (Join-Path $repo 'scripts/test-lanes.common.ps1') -Value 'function Enter-AhkFlowLanes { param($PoolRoot, $Share, $Proposal, $Run); throw "injected acquisition failure" }'
        $result = Invoke-DriverAt -Repo $repo -MaxParallel 2 -EnvVar @{ AHKFLOW_TEST_LANES_ROOT = $pool.Root; AHKFLOW_TEST_LANES_HOLDER = ''; AHKFLOW_TEST_LANES = '' }
        Assert-True ($result.ExitCode -ne 0) 'Acquisition failure must fail the runner.'
        foreach ($name in @('one.Tests.ps1', 'two.Tests.ps1', 'three.Tests.ps1', 'four.Tests.ps1')) { Assert-True ($result.Output -match "FAILED: $([regex]::Escape($name))") "Missing named failure for $name. $($result.Output)" }
        Assert-True ($result.Output -notmatch 'All \d+ suite\(s\) passed') 'Missing results cannot summarize as success.'
        $shown = [regex]::Matches($result.Output, 'Could not run the suite: injected acquisition failure').Count
        Assert-True ($shown -eq 4) "Every entry on both paths must attempt acquisition and show its error, got $shown. $($result.Output)"
    } finally { Remove-SuiteFixture $repo; Remove-PinnedLanePool $pool }
}
Invoke-TestCase 'Lane missing Worker results cannot produce a passing summary' {
    $pool = New-PinnedLanePool 2
    $repo = New-StoringRepoFixture -Suite @('one.Tests.ps1', 'two.Tests.ps1')
    try {
        Add-Content -LiteralPath (Join-Path $repo 'scripts/powershell-suites.common.ps1') -Value 'function Invoke-SuiteChild { param($Path, $Name, $HostExe) }'
        $result = Invoke-DriverAt -Repo $repo -MaxParallel 2 -EnvVar @{ AHKFLOW_TEST_LANES_ROOT = $pool.Root; AHKFLOW_TEST_LANES_HOLDER = ''; AHKFLOW_TEST_LANES = '' }
        Assert-True ($result.ExitCode -ne 0) "Missing Worker results must fail the run. $($result.Output)"
        foreach ($name in @('one.Tests.ps1', 'two.Tests.ps1')) { Assert-True ($result.Output.Contains("FAILED: $name")) "Missing failure for $name." }
        Assert-True ($result.Output -notmatch 'All \d+ suite\(s\) passed') 'Missing work was summarized as success.'
    } finally { Remove-SuiteFixture $repo; Remove-PinnedLanePool $pool }
}
Invoke-TestCase 'Lane acquisition uses changed capacity and excludes admission wait from Suite timing' {
    $pool = New-PinnedLanePool 2
    $repo = New-StoringRepoFixture -Suite @('one.Tests.ps1')
    $runner = $null; $holder = $null
    try {
        $pool.Pin.Dispose(); $pool.Pin = $null
        $common = ConvertTo-ScriptLiteral (Join-Path $repoRoot 'tests/LanePool.Common.ps1')
        Add-Content -LiteralPath (Join-Path $repo 'scripts/test-lanes.common.ps1') -Value ('. ' + $common)
        Add-Content -LiteralPath (Join-Path $repo 'scripts/test-lanes.common.ps1') -Value @'
$realEnter = ${function:Enter-AhkFlowLanes}
function Enter-AhkFlowLanes {
    param($PoolRoot, $Share, $Proposal, $Run)
    Publish-LaneSignal (Join-Path $PSScriptRoot '../markers/before') ([string]$Proposal)
    Wait-LanePath (Join-Path $PSScriptRoot '../markers/resume') 20 | Out-Null
    $handle = & $realEnter -PoolRoot $PoolRoot -Share $Share -Proposal $Proposal -Run $Run
    Publish-LaneSignal (Join-Path $PSScriptRoot '../markers/capacity') ([string]$handle.Capacity)
    $handle
}
'@
        $runner = Start-LaneRunnerFixture ([pscustomobject]@{ Root = $repo }) $pool -Workers 1
        $proposal = [int](Wait-LanePath (Join-Path $repo 'markers/before') 20 -Child $runner)
        $capacity = if ($proposal -eq 3) { 4 } else { 3 }
        $signals = @{ Acquired = Join-Path $pool.Root 'acquired'; Release = Join-Path $pool.Root 'release' }
        $watch = [Diagnostics.Stopwatch]::StartNew()
        $holder = Start-LaneHolder -PoolRoot $pool.Root -Signals $signals -Tag changed -Share One -Proposal $capacity
        Wait-LanePath $signals.Acquired 20 -Child $holder | Out-Null
        # Intentional measured admission time, not an overlap assertion.
        Start-Sleep -Milliseconds 1500
        Publish-LaneSignal (Join-Path $repo 'markers/resume')
        Assert-True (([int](Wait-LanePath (Join-Path $repo 'markers/capacity') 20 -Child $runner)) -eq $capacity) 'Handle must use the capacity recorded after startup.'
        $result = Wait-LaneChildProcess $runner 20
        $watch.Stop()
        Assert-True ($result.ExitCode -eq 0) "$($result.Output) $($result.Error)"
        Assert-True ($result.Output -match '(?m)^Lanes: shared pool; one per Suite\s*$') 'Startup must not claim the discarded proposal.'
        $timing = Get-Content (Join-Path $repo 'TestResults/progress/run-powershell-suites.json') -Raw | ConvertFrom-Json
        Assert-True (($watch.Elapsed.TotalSeconds - $timing.'one.Tests.ps1') -gt 1.3) 'Suite duration includes admission wait.'
        Publish-LaneSignal $signals.Release
        $holderResult = Wait-LaneChildProcess $holder 20
        Assert-True ($holderResult.ExitCode -eq 0) $holderResult.Error
    } finally {
        Stop-LaneChildProcess $runner
        Stop-LaneChildProcess $holder
        Remove-SuiteFixture $repo
        Remove-PinnedLanePool $pool
    }
}
Invoke-TestCase 'Lane exclusive Suites acquire One and release it before the next Suite' {
    $pool = New-PinnedLanePool 2
    $fixture = $null; $child = $null
    try {
        $fixture = New-LaneRunnerFixture
        $manifestPath = Join-Path $fixture.Root 'tests/powershell-suites.json'
        $manifest = Get-Content $manifestPath -Raw | ConvertFrom-Json
        foreach ($entry in $manifest.suites) {
            $entry.execution = 'exclusive'
            $entry | Add-Member -NotePropertyName reason -NotePropertyValue 'Controlled exclusive Lane fixture.'
        }
        $manifest | ConvertTo-Json -Depth 6 | Set-Content $manifestPath
        $child = Start-LaneRunnerFixture $fixture $pool
        $started = Wait-LaneRunnerState $fixture 1 -Child $child
        Assert-True ((Get-RunLaneCount $pool) -eq 1) 'An exclusive Suite needs exactly One Lane.'
        Publish-LaneSignal $started[0].ReleasePath
        $other = @($fixture.Items | Where-Object { $_.Tag -ne $started[0].Tag })[0]
        Wait-LanePath $other.StartPath 20 -Child $child | Out-Null
        Assert-True ((Get-RunLaneCount $pool) -eq 1) 'The first Lane must be released before the next Suite.'
        Publish-LaneSignal $other.ReleasePath
        Assert-LaneRunnerCompleted -Fixtures @($fixture) -Children @($child) -Peak 1
        Assert-True ((Get-RunLaneCount $pool) -eq 0) 'Runner completion must release its Lanes.'
        Assert-True (@(Get-ChildItem (Join-Path $pool.Root 'runs') -File).Count -eq 0) 'Runner completion must unregister.'
    } finally {
        Stop-LaneChildProcess $child
        if ($fixture) { Remove-SuiteFixture $fixture.Root }
        Remove-PinnedLanePool $pool
    }
}
Invoke-TestCase 'Lane stopped runner settles children before unregistering and restores its marker' {
    $pool = New-PinnedLanePool 2
    $fixture = $null
    $state = [pscustomobject]@{ Shell = $null; Runspace = $null }
    $suiteProcesses = [Collections.Generic.List[object]]::new()
    try {
        $fixture = New-LaneRunnerFixture
        foreach ($item in $fixture.Items) {
            $prefix = 'Set-Content -LiteralPath ' + (ConvertTo-ScriptLiteral ($item.StartPath + '.pid')) + ' -Value $PID' + [Environment]::NewLine
            Set-Content -LiteralPath $item.Path -Value ($prefix + (Get-Content -LiteralPath $item.Path -Raw))
        }

        Add-Content -LiteralPath (Join-Path $fixture.Root 'scripts/test-lanes.common.ps1') -Value @'
function Assert-FixtureChildrenSettled {
    param([string] $Operation)
    foreach ($file in @(Get-ChildItem (Join-Path $PSScriptRoot '../tests') -Filter '*.start.pid')) {
        $childId = [int](Get-Content $file.FullName)
        $child = $null
        try {
            try { $child = [Diagnostics.Process]::GetProcessById($childId) } catch [ArgumentException] { continue }
            if (-not $child.HasExited) {
                Add-Content -LiteralPath (Join-Path $PSScriptRoot '../markers/cleanup-violation') -Value "$Operation while Suite PID $childId was alive."
            }
        } finally { if ($child) { $child.Dispose() } }
    }
    Add-Content -LiteralPath (Join-Path $PSScriptRoot '../markers/cleanup-observed') -Value $Operation
}
$fixtureUnregister = ${function:Unregister-AhkFlowLaneRun}
function Unregister-AhkFlowLaneRun {
    param($Run)
    Assert-FixtureChildrenSettled -Operation unregister
    & $fixtureUnregister -Run $Run
}
$fixtureExitOwnership = ${function:Exit-AhkFlowLaneOwnership}
function Exit-AhkFlowLaneOwnership {
    param($Previous)
    Assert-FixtureChildrenSettled -Operation restore
    & $fixtureExitOwnership -Previous $Previous
}
'@
        Use-LaneEnvironment -Value @{ AHKFLOW_TEST_LANES_ROOT = $pool.Root } -Body {
            $state.Runspace = [RunspaceFactory]::CreateRunspace()
            $state.Runspace.Open()
            $state.Shell = [PowerShell]::Create()
            $state.Shell.Runspace = $state.Runspace
            [void]$state.Shell.AddCommand((Join-Path $fixture.Root 'scripts/run-powershell-suites.ps1')).AddParameter('MaxParallel', '2')
            $pending = $state.Shell.BeginInvoke()
            foreach ($item in $fixture.Items) {
                Wait-LanePath $item.StartPath 20 | Out-Null
                $suiteProcesses.Add([Diagnostics.Process]::GetProcessById([int](Get-Content -LiteralPath ($item.StartPath + '.pid'))))
            }
            Assert-True ((Get-RunLaneCount $pool) -eq 2) 'Both Suites must hold Lanes before cancellation.'
            $stopping = $state.Shell.BeginStop($null, $null)
            Assert-True ($stopping.AsyncWaitHandle.WaitOne(15000)) 'Runner cancellation did not settle.'
            $state.Shell.EndStop($stopping)
            $violation = Join-Path $fixture.Root 'markers/cleanup-violation'
            Assert-True (-not (Test-Path $violation)) "Ownership cleanup ran before children settled: $(if (Test-Path $violation) { Get-Content $violation -Raw })"
            $observed = @(Get-Content (Join-Path $fixture.Root 'markers/cleanup-observed'))
            Assert-True (($observed -join ',') -eq 'unregister,restore') 'The fixture must observe both parent cleanup operations.'
            foreach ($process in $suiteProcesses) { Assert-True ($process.WaitForExit(1000)) 'Cancellation released ownership before its child exited.' }
            Assert-True ((Get-RunLaneCount $pool) -eq 0) 'Cancellation must release every Lane.'
            Assert-True (@(Get-ChildItem (Join-Path $pool.Root 'runs') -File).Count -eq 0) 'Cancellation must unregister the run.'
            Assert-True ([string]::IsNullOrWhiteSpace($env:AHKFLOW_TEST_LANES_HOLDER)) 'Cancellation must restore the incoming blank marker.'
        }
    } finally {
        if ($fixture) { foreach ($item in $fixture.Items) { Publish-LaneSignal $item.ReleasePath } }
        if ($state.Shell) { $state.Shell.Dispose() }
        if ($state.Runspace) { $state.Runspace.Dispose() }
        foreach ($process in $suiteProcesses) {
            if (-not $process.HasExited) { $process.Kill($true) }
            Assert-True ($process.WaitForExit(5000)) "Suite PID $($process.Id) could not be reaped before fixture cleanup."
            $process.Dispose()
        }
        if ($fixture) { Remove-SuiteFixture $fixture.Root }
        Remove-PinnedLanePool $pool
    }
}
Invoke-TestCase 'Lane registration failure returns nonzero and restores the owner marker' {
    $pool = New-PinnedLanePool 2
    $repo = New-StoringRepoFixture -Suite @('one.Tests.ps1')
    try {
        $invalidRoot = Join-Path $pool.Root 'not-a-directory'
        Set-Content -LiteralPath $invalidRoot -Value occupied
        Add-Content -LiteralPath (Join-Path $repo 'scripts/test-lanes.common.ps1') -Value @'
$realExitOwnership = ${function:Exit-AhkFlowLaneOwnership}
function Exit-AhkFlowLaneOwnership {
    param($Previous)
    & $realExitOwnership -Previous $Previous
    Set-Content -LiteralPath (Join-Path $PSScriptRoot '../markers/restored') -Value ([string]$env:AHKFLOW_TEST_LANES_HOLDER)
}
'@
        $result = Invoke-DriverAt -Repo $repo -MaxParallel 1 -EnvVar @{ AHKFLOW_TEST_LANES_ROOT = $invalidRoot; AHKFLOW_TEST_LANES_HOLDER = ''; AHKFLOW_TEST_LANES = '' }
        Assert-True ($result.ExitCode -ne 0) "Registration failure must fail the runner. $($result.Output)"
        Assert-True (-not (Test-Path (Join-Path $repo 'markers/one.Tests.ps1'))) 'Registration failure started a Suite.'
        $restored = Join-Path $repo 'markers/restored'
        Assert-True (Test-Path $restored) 'Registration failure did not restore the marker.'
        Assert-True ([string]::IsNullOrWhiteSpace((Get-Content $restored -Raw))) 'Registration failure left an owner marker.'
    } finally { Remove-SuiteFixture $repo; Remove-PinnedLanePool $pool }
}
# End Task 5 Lane runner integration cases.


Write-Host ''
if ($script:Failures.Count -gt 0) {
    Write-Host "FAILED: $($script:Failures.Count) test(s)" -ForegroundColor Red
    foreach ($failure in $script:Failures) { Write-Host "  - $failure" -ForegroundColor Red }
    exit 1
}

Write-Host 'CI PowerShell suite runner tests passed.' -ForegroundColor Green
exit 0
