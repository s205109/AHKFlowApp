#Requires -Version 7.0

# What a coverage run does around its Slices: the attempt marker, the Budget default and its start
# order, and the server stop. The fixture and the helpers are in tests/CoverageRunner.Common.ps1.
# Backlog 223 split these cases out of tests/CoverageRunnerProgress.Tests.ps1.
#
# Run it by hand with:  pwsh ./tests/CoverageRunnerLifecycle.Tests.ps1

[CmdletBinding()]
param()

. (Join-Path $PSScriptRoot 'CoverageRunner.Common.ps1')

Write-Host "Testing $(Join-Path $repoRoot 'scripts/run-coverage.ps1')"

. (Join-Path $PSScriptRoot 'DotnetLane.Common.ps1')

Invoke-TestCase 'The coverage step marks its results with the attempt it belongs to' {
    $root = New-CoverageFixture -ProjectName @('Alpha.Tests')
    try {
        $attemptPath = Join-Path $root 'TestResults/coverage/attempt.txt'
        $with = Use-RunAttempt 'attempt-204' { Invoke-CoverageRun -Root $root }
        Assert-True ($with.ExitCode -eq 0) "Expected exit code 0, got $($with.ExitCode). Output: $($with.Output)"
        Assert-True ((Get-Content -LiteralPath $attemptPath -Raw).Trim() -eq 'attempt-204') 'attempt.txt does not hold attempt-204.'

        $without = Use-RunAttempt $null { Invoke-CoverageRun -Root $root }
        Assert-True ($without.ExitCode -eq 0) "Expected exit code 0, got $($without.ExitCode). Output: $($without.Output)"
        Assert-True (-not (Test-Path -LiteralPath $attemptPath)) 'A run with no attempt left an attempt.txt.'

        Set-Content -LiteralPath $attemptPath -Value 'attempt-old' -Encoding utf8
        $checkout = Enter-AhkFlowTestRunLock $root Fresh
        try { $locked = Use-RunAttempt 'attempt-204' { Invoke-CoverageRun -Root $root } }
        finally { Exit-AhkFlowTestRunLock $checkout }
        Assert-True ($locked.ExitCode -ne 0) "A run that cannot take the lock must fail. Output: $($locked.Output)"
        Assert-True ((Get-Content -LiteralPath $attemptPath -Raw).Trim() -eq 'attempt-old') 'A run that failed before it cleared changed attempt.txt.'
    }
    finally { Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'Side by side the coverage step starts the longest Slice first' {
    $root = New-CoverageFixture -ProjectName @('Alpha.Tests', 'Beta.Tests', 'Gamma.Tests')
    $pool = New-PinnedLanePool 4
    try {
        $folder = Get-ProgressHistoryFolder -Root $root
        New-Item -ItemType Directory -Path $folder -Force | Out-Null
        Set-Content -LiteralPath (Join-Path $folder 'run-coverage.json') -Value '{ "Beta.Tests": 90, "Alpha.Tests": 10 }' -Encoding utf8
        $result = Use-LaneEnvironment -Value @{ AHKFLOW_TEST_LANES_ROOT = $pool.Root; AHKFLOW_TEST_LANES_HOLDER = '  ' } -Body {
            Invoke-InFixture -Root $root -ScriptName 'run-coverage.ps1' -Argument @('-SlicesAtOnce', 'Budget')
        }
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"
        Assert-True ($result.Output.Contains('Slices at once: 2 (asked for Budget, budget 2)')) "Output: $($result.Output)"
        $order = (Get-StartOrder $result.Output) -join ','
        Assert-True ($order -eq 'Gamma.Tests,Beta.Tests,Alpha.Tests') "Start order: $order"
    }
    finally { Remove-PinnedLanePool $pool; Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'The coverage step and the Integration Mode run at Budget by default' {
    # Backlog 204 measured Budget and made it the default. Every other case passes its own value.
    $root = New-CoverageFixture -ProjectName @('Alpha.Tests')
    $pool = New-PinnedLanePool 4
    try {
        Add-IntegrationProject $root
        foreach ($call in @(
                @{ Script = 'run-coverage.ps1'; Argument = @() },
                @{ Script = 'test-fast.ps1'; Argument = @('-Mode', 'Integration') })) {
            $result = Use-LaneEnvironment -Value @{ AHKFLOW_TEST_LANES_ROOT = $pool.Root; AHKFLOW_TEST_LANES_HOLDER = '  ' } -Body {
                Invoke-InFixture -Root $root -ScriptName $call.Script -Argument $call.Argument
            }
            Assert-True ($result.ExitCode -eq 0) "$($call.Script): expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"
            Assert-True ($result.Output.Contains('(asked for Budget, budget ')) "$($call.Script) did not ask for Budget. Output: $($result.Output)"
        }
    }
    finally { Remove-PinnedLanePool $pool; Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'A run stops the server under the lock after a failed start, and a refused stop keeps the run result' {
    # Backlog 221. Each script that prepares the server stops it in its finally block, before it
    # releases its Lanes and the test-run lock. A start that throws after the container runs must
    # still stop it. A refused stop only warns, so the run keeps its own result.
    $rowFailures = New-Object System.Collections.Generic.List[string]

    function Assert-StoppedUnderLock {
        param([string] $Root, [string] $Row)
        $stops = @(Get-StubCall $Root 'docker-calls.txt' | Where-Object { $_.StartsWith('stop stubcontainerid') })
        Assert-True ($stops.Count -eq 1) "${Row}: expected one docker stop by the inspected ID. Docker calls: $((Get-StubCall $Root 'docker-calls.txt') -join ' | ')"
        $owners = @(Get-StubCall $Root 'stop-owner.txt')
        Assert-True ($owners.Count -ge 1 -and @($owners | Where-Object { $_ -ne 'True' }).Count -eq 0) "${Row}: the stop must run while the lock is held. Owner at stop: $($owners -join ', ')"
        Assert-True (-not (Test-Path -LiteralPath (Get-AhkFlowTestRunLockOwnerPath -RepoRoot $Root))) "${Row}: the lock owner file must be gone after the run."
    }

    $rows = @(
        @{ Name = 'Failed start, Integration'; Body = {
                param($root)
                Add-IntegrationProject $root
                Set-StubMarker $root 'wrong-image.txt' 'mcr.microsoft.com/mssql/server:2022-latest'
                $result = Invoke-IntegrationRun $root
                Assert-True ($result.ExitCode -ne 0) "Failed start, Integration: expected a failure. Output: $($result.Output)"
                Assert-True ($result.Output.Contains('failed verification')) "Failed start, Integration: the output must name the failed verification. Output: $($result.Output)"
            }
        },
        @{ Name = 'Failed start, Coverage'; Body = {
                param($root)
                Set-StubMarker $root 'wrong-image.txt' 'mcr.microsoft.com/mssql/server:2022-latest'
                $result = Invoke-CoverageRun -Root $root
                Assert-True ($result.ExitCode -ne 0) "Failed start, Coverage: expected a failure. Output: $($result.Output)"
                Assert-True ($result.Output.Contains('failed verification')) "Failed start, Coverage: the output must name the failed verification. Output: $($result.Output)"
            }
        },
        @{ Name = 'Refused stop, passing Coverage run'; Body = {
                param($root)
                Set-StubMarker $root 'stop-exit.txt' '1'
                $pool = New-PinnedLanePool 4
                try {
                    $result = Use-LaneEnvironment -Value @{ AHKFLOW_TEST_LANES_ROOT = $pool.Root; AHKFLOW_TEST_LANES_HOLDER = '  ' } -Body {
                        Invoke-CoverageRun -Root $root
                    }
                    Assert-True ($result.ExitCode -eq 0) "Refused stop, passing run: expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"
                    Assert-True ($result.Output.Contains('was not stopped')) "Refused stop, passing run: the output must warn. Output: $($result.Output)"
                    # The pin holds lane-99, so more than 1 means the run still held a Lane of its
                    # own when docker stop ran. And none once the run has ended.
                    $lanes = @(Get-StubCall $root 'stop-lanes.txt')
                    Assert-True ($lanes.Count -eq 1 -and [int] $lanes[0] -gt 1) "Refused stop, passing run: the run must still hold a Lane at the stop. Held at stop: $($lanes -join ', ')"
                    $after = Get-RunLaneCount $pool
                    Assert-True ($after -eq 0) "Refused stop, passing run: the run must release its Lanes. Still held: $after"
                }
                finally { Remove-PinnedLanePool $pool }
            }
        },
        @{ Name = 'Refused stop, failing Integration run'; Body = {
                param($root)
                Add-IntegrationProject $root
                Set-StubMarker $root 'fail-projects.txt' 'AHKFlowApp.API.Tests'
                Set-StubMarker $root 'stop-exit.txt' '1'
                $result = Invoke-IntegrationRun $root
                Assert-True ($result.ExitCode -ne 0) "Refused stop, failing run: expected a failure. Output: $($result.Output)"
                Assert-True ($result.Output.Contains('dotnet test failed for: AHKFlowApp.API.Tests')) "Refused stop, failing run: the output must name the failing project. Output: $($result.Output)"
                Assert-True ($result.Output.Contains('was not stopped')) "Refused stop, failing run: the output must warn. Output: $($result.Output)"
            }
        }
    )

    # Every row runs, and every failure is reported, so one broken row cannot hide another.
    foreach ($row in $rows) {
        $root = New-CoverageFixture -ProjectName @('Alpha.Tests')
        try {
            & $row.Body $root
            Assert-StoppedUnderLock -Root $root -Row $row.Name
        }
        catch { $rowFailures.Add($_.Exception.Message) }
        finally { Remove-CoverageFixture -Root $root }
    }

    Assert-True ($rowFailures.Count -eq 0) ($rowFailures -join [Environment]::NewLine)
}

Complete-CoverageRunnerSuite -Name 'Coverage runner lifecycle'
