#Requires -Version 7.0

# The coverage routes and the Lane pool: every Lane route, and cancellation. The fixture and the
# helpers are in tests/CoverageRunner.Common.ps1. Backlog 223 split these cases out of
# tests/CoverageRunnerProgress.Tests.ps1.
#
# Run it by hand with:  pwsh ./tests/CoverageRunnerLanes.Tests.ps1

[CmdletBinding()]
param()

. (Join-Path $PSScriptRoot 'CoverageRunner.Common.ps1')

Write-Host "Testing $(Join-Path $repoRoot 'scripts/run-coverage.ps1')"

. (Join-Path $PSScriptRoot 'DotnetLane.Common.ps1')
foreach ($route in @('direct', 'delegated')) {
    foreach ($nested in @($false, $true)) {
        Invoke-TestCase "Coverage Lane route: $route nested=$nested" {
            $root = New-CoverageFixture
            try {
                $name = if ($route -eq 'direct') { 'run-coverage.ps1' } else { 'test-fast.ps1' }
                # The route steps through each dotnet test call in turn, so it runs the Slices in
                # sequence. Since backlog 204 the default is Budget, which starts them together.
                $arguments = if ($route -eq 'direct') { @{ SlicesAtOnce = '1' } } else { @{ Mode = 'Coverage'; Force = $true; SlicesAtOnce = '1' } }
                Test-DotnetLaneRoute -Root $root -ScriptName $name -Arguments $arguments -Calls 2 -Nested:$nested
            } finally { Remove-CoverageFixture $root }
        }
    }
}

Invoke-TestCase 'Coverage Lane route: direct failure' {
    $root = New-CoverageFixture
    try { Test-DotnetLaneRoute -Root $root -ScriptName 'run-coverage.ps1' -Arguments @{ SlicesAtOnce = '1' } -Calls 2 -Fail }
    finally { Remove-CoverageFixture $root }
}


Invoke-TestCase 'Cancellation releases Lane and checkout ownership in a surviving host' {
    $root = New-CoverageFixture -ProjectName @('Alpha.Tests')
    try { Test-DotnetLaneCancellation -Root $root -ScriptName 'run-coverage.ps1' }
    finally { Remove-CoverageFixture $root }
}

Complete-CoverageRunnerSuite -Name 'Coverage runner Lane'
