#Requires -Version 7.0

# Backlog 204. The coverage step and the test-fast.ps1 Integration Mode run their dotnet test
# calls as Slices, through the Slice runner. These cases drive both scripts in a fixture
# repository. The fixture and the helpers are in tests/CoverageRunner.Common.ps1. Backlog 223
# split these cases out of tests/CoverageRunnerProgress.Tests.ps1.
#
# Run it by hand with:  pwsh ./tests/CoverageRunnerSlices.Tests.ps1

[CmdletBinding()]
param()

. (Join-Path $PSScriptRoot 'CoverageRunner.Common.ps1')

Write-Host "Testing $(Join-Path $repoRoot 'scripts/run-coverage.ps1')"

# --- Backlog 204: the coverage Slices run through the Slice runner ---

Invoke-TestCase 'Every coverage Slice writes a TRX file and its own log' {
    $root = New-CoverageFixture
    try {
        $result = Invoke-CoverageRun -Root $root
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"
        foreach ($name in @('Alpha.Tests', 'Beta.Tests')) {
            $folder = Join-Path $root "TestResults/coverage/$name"
            Assert-True (Test-Path -LiteralPath (Join-Path $folder "$name.trx")) "No $name.trx in $folder."
            Assert-True (Test-Path -LiteralPath (Join-Path $folder "$name.log")) "No $name.log in $folder."
        }
        Assert-True (Test-Path -LiteralPath (Join-Path $root 'TestResults/coverage/slices.json')) 'No slices.json.'
        $tests = @(Get-StubCall $root | Where-Object { $_ -match '^test ' })
        Assert-True ($tests.Count -eq 2) "Expected 2 test calls, got $($tests.Count)."
        foreach ($line in $tests) {
            $name = [regex]::Match($line, '([A-Za-z0-9.]+)\.csproj').Groups[1].Value
            Assert-True ($line.Contains("--logger trx;LogFileName=$name.trx")) "The call for $name has no TRX logger: $line"
        }
    }
    finally { Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'A coverage Slice that ran zero tests fails the run and names itself' {
    $root = New-CoverageFixture
    try {
        Set-StubMarker $root 'zero-tests.txt' 'Beta.Tests'
        $result = Invoke-CoverageRun -Root $root
        Assert-True ($result.ExitCode -ne 0) "An empty Slice must fail the run. Output: $($result.Output)"
        Assert-True ($result.Output.Contains('Beta.Tests discovered zero tests')) "The failure must name the Slice. Output: $($result.Output)"
    }
    finally { Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'A failing test still builds the report when every project has coverage' {
    $root = New-CoverageFixture -ProjectName @('Alpha.Tests')
    try {
        Set-StubMarker $root 'fail-after-coverage.txt' 'Alpha.Tests'
        $result = Invoke-CoverageRun -Root $root
        Assert-True ($result.ExitCode -ne 0) "A failing test must fail the run. Output: $($result.Output)"
        Assert-True ($result.Output.Contains('dotnet test failed for: Alpha.Tests')) "The failure must name the Slice. Output: $($result.Output)"
        Assert-True (@(Get-StubCall $root 'reportgenerator-calls.txt').Count -eq 1) 'The report must still be built once.'
        Assert-True (@(Get-StubCall $root 'python-calls.txt').Count -eq 0) 'The threshold gate must not run.'
        Assert-True ($result.Output.Contains('=== Alpha.Tests:')) "The failing log must be printed. Output: $($result.Output)"
    }
    finally { Remove-CoverageFixture -Root $root }
}

Invoke-TestCase "At the value 1 the coverage step keeps today's order" {
    $root = New-CoverageFixture
    try {
        $folder = Get-ProgressHistoryFolder -Root $root
        New-Item -ItemType Directory -Path $folder -Force | Out-Null
        Set-Content -LiteralPath (Join-Path $folder 'run-coverage.json') -Value '{ "Beta.Tests": 90, "Alpha.Tests": 10 }' -Encoding utf8
        $result = Invoke-InFixture -Root $root -ScriptName 'run-coverage.ps1' -Argument @('-SlicesAtOnce', '1')
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"
        $order = (Get-StartOrder $result.Output) -join ','
        Assert-True ($order -eq 'Alpha.Tests,Beta.Tests') "Start order: $order"
    }
    finally { Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'test-fast refuses -SlicesAtOnce outside Integration and Coverage' {
    $root = New-CoverageFixture -ProjectName @('Alpha.Tests')
    try {
        $result = Invoke-InFixture -Root $root -ScriptName 'test-fast.ps1' -Argument @('-Mode', 'Fast', '-SlicesAtOnce', '2')
        Assert-True ($result.ExitCode -ne 0) "Expected a failure. Output: $($result.Output)"
        Assert-True ($result.Output.Contains('-SlicesAtOnce works only with -Mode Integration or -Mode Coverage.')) "Output: $($result.Output)"
        Assert-True (@(Get-StubCall $root).Count -eq 0) 'test-fast called dotnet before it refused.'
    }
    finally { Remove-CoverageFixture -Root $root }
}


# --- test-fast.ps1 Integration Mode ---

Invoke-TestCase 'Integration without -NoBuild builds once, before any Slice' {
    $root = New-CoverageFixture -ProjectName @('Alpha.Tests')
    try {
        Add-IntegrationProject $root
        $result = Invoke-IntegrationRun $root
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"
        $calls = @(Get-StubCall $root)
        Assert-True ($calls.Count -gt 0 -and $calls[0].StartsWith('build ')) "The first call is not the build: $($calls -join ' | ')"
        Assert-True (@($calls | Where-Object { $_.StartsWith('build ') }).Count -eq 1) "Expected one build: $($calls -join ' | ')"
    }
    finally { Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'Every Integration Slice runs with --no-build' {
    foreach ($noBuild in @($false, $true)) {
        $root = New-CoverageFixture
        try {
            Add-IntegrationProject $root
            $argument = @()
            if ($noBuild) { $argument = @('-NoBuild') }
            $result = Invoke-IntegrationRun $root $argument
            Assert-True ($result.ExitCode -eq 0) "NoBuild=${noBuild}: expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"
            $calls = @(Get-StubCall $root)
            $tests = @($calls | Where-Object { $_.StartsWith('test ') })
            Assert-True ($tests.Count -eq 4) "NoBuild=${noBuild}: expected 4 test calls, got $($tests.Count)."
            foreach ($line in $tests) { Assert-True ($line.Contains('--no-build')) "NoBuild=${noBuild}: a test call has no --no-build: $line" }
            if ($noBuild) {
                Assert-True (@($calls | Where-Object { $_.StartsWith('build ') }).Count -eq 0) 'A -NoBuild run built the solution.'
            }
        }
        finally { Remove-CoverageFixture -Root $root }
    }
}

Invoke-TestCase 'A failing Integration Slice does not stop the others, and the run names every failure' {
    $root = New-CoverageFixture
    try {
        Add-IntegrationProject $root
        Set-StubMarker $root 'fail-projects.txt' "AHKFlowApp.API.Tests`nAHKFlowApp.Infrastructure.Tests"
        $result = Invoke-IntegrationRun $root
        Assert-True ($result.ExitCode -ne 0) "Expected a failure. Output: $($result.Output)"
        Assert-True (@(Get-StubCall $root | Where-Object { $_.StartsWith('test ') }).Count -eq 4) 'Not every Slice ran.'
        Assert-True ($result.Output.Contains('dotnet test failed for: AHKFlowApp.API.Tests, AHKFlowApp.Infrastructure.Tests.')) "Output: $($result.Output)"
        # Backlog 221. A failing test still stops the server.
        $stops = @(Get-StubCall $root 'docker-calls.txt' | Where-Object { $_.StartsWith('stop ') })
        Assert-True ($stops.Count -eq 1) "A failing run must still stop the server once. Docker calls: $((Get-StubCall $root 'docker-calls.txt') -join ' | ')"
    }
    finally { Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'Each Integration Slice keeps its own results folder and log' {
    $root = New-CoverageFixture
    try {
        Add-IntegrationProject $root
        $result = Invoke-IntegrationRun $root
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"
        foreach ($name in $script:IntegrationProject) {
            $folder = Join-Path $root "TestResults/test-fast/Integration/$name"
            Assert-True (Test-Path -LiteralPath (Join-Path $folder "$name.trx")) "No $name.trx in $folder."
            Assert-True (Test-Path -LiteralPath (Join-Path $folder "$name.log")) "No $name.log in $folder."
        }
    }
    finally { Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'The Integration Mode marks its results with the attempt it belongs to' {
    $root = New-CoverageFixture -ProjectName @('Alpha.Tests')
    try {
        Add-IntegrationProject $root
        $attemptPath = Join-Path $root 'TestResults/test-fast/Integration/attempt.txt'
        $with = Use-RunAttempt 'attempt-204' { Invoke-IntegrationRun $root }
        Assert-True ($with.ExitCode -eq 0) "Expected exit code 0, got $($with.ExitCode). Output: $($with.Output)"
        Assert-True ((Get-Content -LiteralPath $attemptPath -Raw).Trim() -eq 'attempt-204') 'attempt.txt does not hold attempt-204.'
        $without = Use-RunAttempt $null { Invoke-IntegrationRun $root }
        Assert-True ($without.ExitCode -eq 0) "Expected exit code 0, got $($without.ExitCode). Output: $($without.Output)"
        Assert-True (-not (Test-Path -LiteralPath $attemptPath)) 'A run with no attempt left an attempt.txt.'
    }
    finally { Remove-CoverageFixture -Root $root }
}

Complete-CoverageRunnerSuite -Name 'Coverage runner Slice'
