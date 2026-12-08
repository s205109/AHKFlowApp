#Requires -Version 7.0

# Backlog 124. scripts/run-coverage.ps1 wraps its work in the progress module: it reads the
# coverage projects first, builds a tracker over a mixed unit list, starts and stops a unit around
# each step, and saves the timings after the report step.
#
# The unit list is the point. It is not one kind of thing, the way the other two runners' lists
# are. Three fixed phases, then one unit per coverage project read at run time, then one more
# fixed phase. tests/Progress.Tests.ps1 builds trackers by hand, which proves the module and says
# nothing about this wiring. Backlog 123 measured that gap: removing every progress call from
# test-fast.ps1 left the module suite green.
#
# So this suite drives scripts/run-coverage.ps1 itself. The fixture and the helpers are in
# tests/CoverageRunner.Common.ps1. That file also names the other Suites, which hold the Slice,
# Lane and lifecycle cases. Backlog 223 split them out.
#
# Run it by hand with:  pwsh ./tests/CoverageRunnerProgress.Tests.ps1

[CmdletBinding()]
param()

. (Join-Path $PSScriptRoot 'CoverageRunner.Common.ps1')

Write-Host "Testing $(Join-Path $repoRoot 'scripts/run-coverage.ps1')"

# --- The cases ---

Invoke-TestCase 'A coverage run prints one progress line per unit, in order' {
    $root = New-CoverageFixture
    try {
        $result = Invoke-CoverageRun -Root $root
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"

        $expected = Get-ExpectedUnit -ProjectName @('Alpha.Tests', 'Beta.Tests')
        $lines = @(Get-ProgressLine -Output $result.Output)

        Assert-True ($lines.Count -eq $expected.Count) `
            "Expected $($expected.Count) progress lines, got $($lines.Count): $($lines -join ' | ')"

        for ($i = 0; $i -lt $expected.Count; $i++) {
            $position = $i + 1
            $pattern = '^\[' + $position + '/' + $expected.Count + '(?: done)?\] ' + [regex]::Escape($expected[$i])
            Assert-True ($lines[$i] -match $pattern) `
                "Line $position must read '[$position/$($expected.Count)] $($expected[$i])', got: $($lines[$i])"
        }
    }
    finally { Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'The project part of the unit list is read at run time' {
    # The mixed list is what backlog 123 kept out of scope, so this is the case that covers it.
    # Three projects instead of two must make the list one longer, with no change to the runner.
    $root = New-CoverageFixture -ProjectName @('Alpha.Tests', 'Beta.Tests', 'Gamma.Tests')
    try {
        $result = Invoke-CoverageRun -Root $root
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"

        $expected = Get-ExpectedUnit -ProjectName @('Alpha.Tests', 'Beta.Tests', 'Gamma.Tests')
        Assert-True ($expected.Count -eq 7) "The fixture must produce 7 units, got $($expected.Count)."

        $lines = @(Get-ProgressLine -Output $result.Output)
        Assert-True ($lines.Count -eq 7) `
            "Expected 7 progress lines, got $($lines.Count): $($lines -join ' | ')"

        foreach ($line in $lines) {
            Assert-True ($line -match '^\[\d/7(?: done)?\]') "Every line must count out of 7, got: $line"
        }

        Assert-True ($result.Output -match '\[6/7(?: done)?\] Gamma\.Tests') `
            "The third project must have its own unit. Output: $($result.Output)"
    }
    finally { Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'The run saves a timing for every unit under its own key' {
    $root = New-CoverageFixture
    try {
        $result = Invoke-CoverageRun -Root $root
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"

        $saved = Get-SavedTiming -Root $root
        Assert-True ($null -ne $saved) `
            "Expected saved timings at run-coverage.json. Output: $($result.Output)"

        foreach ($unit in (Get-ExpectedUnit -ProjectName @('Alpha.Tests', 'Beta.Tests'))) {
            Assert-True ($null -ne $saved.PSObject.Properties[$unit]) `
                "Expected a saved timing for '$unit', got: $(($saved.PSObject.Properties.Name) -join ', ')"
        }
    }
    finally { Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'The coverage store never mixes with a test-fast store' {
    $root = New-CoverageFixture -ProjectName @('Alpha.Tests')
    try {
        # A real test-fast store, seeded before the run. The coverage run must not read it, write
        # it, or add a key of its own beside it.
        $folder = Get-ProgressHistoryFolder -Root $root
        New-Item -ItemType Directory -Path $folder -Force | Out-Null
        $fastPath = Join-Path $folder 'test-fast.Fast.json'
        Set-Content -LiteralPath $fastPath -Value '{ "Fast[Category!=Integration]": 42.5 }' -Encoding utf8

        # The file's bytes, not the text a reader would compare. Set-Content appends a line ending
        # that Get-Content -Raw then reads back, so a text comparison against the value written
        # fails on a file nothing touched.
        $fastBefore = (Get-FileHash -LiteralPath $fastPath -Algorithm SHA256).Hash

        $result = Invoke-CoverageRun -Root $root
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"

        $fastAfter = (Get-FileHash -LiteralPath $fastPath -Algorithm SHA256).Hash
        Assert-True ($fastAfter -ceq $fastBefore) `
            "The test-fast store must be untouched. Before: $fastBefore After: $fastAfter"

        $written = @(Get-ChildItem -LiteralPath $folder -Filter '*.json' -File | ForEach-Object { $_.Name } | Sort-Object)
        Assert-True (($written -join ', ') -ceq 'run-coverage.json, test-fast.Fast.json') `
            "Only run-coverage.json may be added, got: $($written -join ', ')"
    }
    finally { Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'A second run reads the first run timings back as an estimate' {
    $root = New-CoverageFixture -ProjectName @('Alpha.Tests')
    try {
        $first = Invoke-CoverageRun -Root $root
        Assert-True ($first.ExitCode -eq 0) "First run: expected exit code 0, got $($first.ExitCode). Output: $($first.Output)"

        $second = Invoke-CoverageRun -Root $root
        Assert-True ($second.ExitCode -eq 0) "Second run: expected exit code 0, got $($second.ExitCode). Output: $($second.Output)"

        Assert-True ($second.Output -match 'remaining ~') `
            "The second run must estimate the time left. Output: $($second.Output)"
        Assert-True (-not ($second.Output -match 'no history')) `
            "The second run must not report missing history. Output: $($second.Output)"
    }
    finally { Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'A project the solution dropped leaves the store' {
    # This is what -KnownUnit buys. Without it a renamed or deleted test project keeps a place in
    # the store forever, and its seconds keep inflating every later estimate.
    $root = New-CoverageFixture -ProjectName @('Alpha.Tests', 'Beta.Tests', 'Gamma.Tests')
    try {
        $first = Invoke-CoverageRun -Root $root
        Assert-True ($first.ExitCode -eq 0) "First run: expected exit code 0, got $($first.ExitCode). Output: $($first.Output)"

        $afterFirst = Get-SavedTiming -Root $root
        Assert-True ($null -ne $afterFirst.PSObject.Properties['Gamma.Tests']) `
            'The first run must save the third project.'

        Set-CoverageFixtureProject -Root $root -ProjectName @('Alpha.Tests', 'Beta.Tests')

        $second = Invoke-CoverageRun -Root $root
        Assert-True ($second.ExitCode -eq 0) "Second run: expected exit code 0, got $($second.ExitCode). Output: $($second.Output)"

        $afterSecond = Get-SavedTiming -Root $root
        Assert-True ($null -eq $afterSecond.PSObject.Properties['Gamma.Tests']) `
            "A project the solution no longer has must be dropped, got: $(($afterSecond.PSObject.Properties.Name) -join ', ')"
        foreach ($unit in (Get-ExpectedUnit -ProjectName @('Alpha.Tests', 'Beta.Tests'))) {
            Assert-True ($null -ne $afterSecond.PSObject.Properties[$unit]) `
                "'$unit' still exists and must survive, got: $(($afterSecond.PSObject.Properties.Name) -join ', ')"
        }
    }
    finally { Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'Coverage through test-fast prints one sequence, not two' {
    # Acceptance criterion 4. test-fast.ps1 delegates Coverage mode to run-coverage.ps1 and must
    # add no tracker of its own. A nested one would show up twice: extra lines, and a second file.
    #
    # -Force skips the changed-file question, which the fixture cannot answer because it is not a
    # git repository. Without it the run would still go ahead, but it would print warnings that
    # say nothing about this item.
    $root = New-CoverageFixture
    try {
        $result = Invoke-InFixture -Root $root -ScriptName 'test-fast.ps1' -Argument @('-Mode', 'Coverage', '-Force')
        Assert-True ($result.ExitCode -eq 0) "Expected exit code 0, got $($result.ExitCode). Output: $($result.Output)"

        $expected = Get-ExpectedUnit -ProjectName @('Alpha.Tests', 'Beta.Tests')
        $lines = @(Get-ProgressLine -Output $result.Output)
        Assert-True ($lines.Count -eq $expected.Count) `
            "Expected exactly $($expected.Count) progress lines, got $($lines.Count): $($lines -join ' | ')"

        foreach ($line in $lines) {
            Assert-True ($line -match ('^\[\d/' + $expected.Count + '(?: done)?\]')) `
                "Every line must belong to the one sequence, got: $line"
        }

        $written = @(Get-ChildItem -LiteralPath (Get-ProgressHistoryFolder -Root $root) -Filter '*.json' -File |
            ForEach-Object { $_.Name })
        Assert-True (($written -join ', ') -ceq 'run-coverage.json') `
            "Coverage through test-fast must write only run-coverage.json, got: $($written -join ', ')"
    }
    finally { Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'A failing report step saves no timings' {
    # The save sits behind the report step, not in a finally. An interrupted run must teach the
    # store nothing, which is the rule the module already keeps for a single unit.
    $root = New-CoverageFixture -ProjectName @('Alpha.Tests')
    try {
        Set-Content -LiteralPath (Join-Path (Join-Path $root 'stub') 'report-fail.txt') `
            -Value 'fail' -Encoding utf8

        $result = Invoke-CoverageRun -Root $root
        Assert-True ($result.ExitCode -ne 0) `
            "A failing report step must fail the run. Output: $($result.Output)"
        Assert-True ($result.Output -match 'reportgenerator failed') `
            "The failure must name the step. Output: $($result.Output)"

        Assert-True ($null -eq (Get-SavedTiming -Root $root)) `
            'A run that never reached the save must write no timings file.'
    }
    finally { Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'A failing project still records its own seconds' {
    # The loop keeps going after a failing project, and the time that project took is real. The
    # run fails afterwards, so the only thing this proves is that the unit was stopped, not
    # abandoned. The store stays empty because the run never reaches the save.
    $root = New-CoverageFixture
    try {
        Set-Content -LiteralPath (Join-Path (Join-Path $root 'stub') 'test-fail.txt') `
            -Value 'fail' -Encoding utf8

        $result = Invoke-CoverageRun -Root $root
        Assert-True ($result.ExitCode -ne 0) `
            "A failing project must fail the run. Output: $($result.Output)"
        Assert-True ($result.Output -match 'dotnet test failed') `
            "The failure must name the step. Output: $($result.Output)"

        # Both projects still got a line. A run that stopped at the first failure would print one.
        $lines = @(Get-ProgressLine -Output $result.Output)
        Assert-True ($lines.Count -eq 5) `
            "Expected 5 progress lines before the failure, got $($lines.Count): $($lines -join ' | ')"
    }
    finally { Remove-CoverageFixture -Root $root }
}

Invoke-TestCase 'A solution with no coverage project fails before it restores' {
    # Reading the project list first is what makes the mixed unit list possible. It also moves
    # this check ahead of the restore, the build, and the container, so the run fails in seconds
    # rather than minutes.
    $root = New-CoverageFixture -ProjectName @('Alpha.Tests')
    try {
        Set-Content -LiteralPath (Join-Path (Join-Path $root 'stub') 'projects.txt') `
            -Value '' -Encoding utf8

        $result = Invoke-CoverageRun -Root $root
        Assert-True ($result.ExitCode -ne 0) `
            "A solution with nothing to measure must fail. Output: $($result.Output)"
        Assert-True ($result.Output -match 'references coverlet\.collector') `
            "The failure must say what is missing. Output: $($result.Output)"

        $calls = @()
        $callsPath = Join-Path (Join-Path $root 'stub') 'calls.txt'
        if (Test-Path -LiteralPath $callsPath) { $calls = @(Get-Content -LiteralPath $callsPath) }

        Assert-True (@($calls | Where-Object { $_ -match '^restore' }).Count -eq 0) `
            "The run must fail before it restores. Calls: $($calls -join ' | ')"
        Assert-True (@($calls | Where-Object { $_ -match '^build ' }).Count -eq 0) `
            "The run must fail before it builds. Calls: $($calls -join ' | ')"
    }
    finally { Remove-CoverageFixture -Root $root }
}

Complete-CoverageRunnerSuite -Name 'Coverage runner progress wiring'
