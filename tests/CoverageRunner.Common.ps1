#Requires -Version 7.0

# The fixture and the helpers of the four coverage runner Suites:
#
#   tests/CoverageRunnerProgress.Tests.ps1
#   tests/CoverageRunnerSlices.Tests.ps1
#   tests/CoverageRunnerLanes.Tests.ps1
#   tests/CoverageRunnerLifecycle.Tests.ps1
#
# Each Suite dot-sources this file. The file holds no case, and its name does not end in
# '.Tests.ps1', so the Suite runner never runs it.
#
# The Suites drive scripts/run-coverage.ps1 itself. The runner resolves its repository root
# from $PSScriptRoot, so it gets a repository of its own under the temp folder. Everything it
# dot-sources is copied in, and four stub commands go earlier on PATH: dotnet, docker,
# reportgenerator and python. Nothing real is built, started, or measured.

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# A non-zero exit code from the child runner is data here, not a terminating error.
$PSNativeCommandUseErrorActionPreference = $false

$repoRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$hostExe = [System.Diagnostics.Process]::GetCurrentProcess().Path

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

# The three fixed phases that come before the projects, and the one that comes after. Written out
# here rather than derived, so a change to the runner's list fails this suite instead of quietly
# agreeing with itself.
$script:LeadingUnit = @('restore', 'build', 'sql container')
$script:TrailingUnit = @('report')

function Get-ExpectedUnit {
    param([string[]] $ProjectName)
    return @($script:LeadingUnit + $ProjectName + $script:TrailingUnit)
}

# --- The fixture ---

function New-CoverageFixture {
    param([string[]] $ProjectName = @('Alpha.Tests', 'Beta.Tests'))

    $root = Join-Path ([System.IO.Path]::GetTempPath()) ('coverage-progress-' + [guid]::NewGuid().ToString('N'))
    $scriptFolder = Join-Path $root 'scripts'
    $stubFolder = Join-Path $root 'stub'
    New-Item -ItemType Directory -Path $scriptFolder -Force | Out-Null
    New-Item -ItemType Directory -Path (Join-Path $scriptFolder 'ci') -Force | Out-Null
    New-Item -ItemType Directory -Path $stubFolder -Force | Out-Null

    # The container script asks git whether this is a linked worktree or a main checkout, and stops
    # when git cannot answer. A bare 'git init' answers: no linked worktree, so this is a main
    # checkout. Its Compose project is the base name followed by a token standing for this clone,
    # and its repository label is this fixture's own path, so neither can be written out here. The
    # fixture asks the real helpers for both once the scripts are copied, below.
    & git -C $root init --quiet 2>&1 | Out-Null

    foreach ($name in @(
            'run-coverage.ps1'
            'test-fast.ps1'
            'Common.ps1'
            'test-sql-container.common.ps1'
            'worktree-docker.common.ps1'
            'worktree-git.common.ps1'
            'test-run-lock.common.ps1'
            'test-lanes.common.ps1'
            'suite-worker-count.common.ps1'
            'coverage-inputs.common.ps1'
            'code-change-filter.common.ps1'
            'progress.common.ps1'
            'progress.parallel.ps1'
            'slice-runner.common.ps1'
            'test-results.common.ps1'
        )) {
        Copy-Item -LiteralPath (Join-Path (Join-Path $repoRoot 'scripts') $name) `
            -Destination (Join-Path $scriptFolder $name)
    }

    # The runner builds this path and hands it to python. The python stub ignores its arguments,
    # so the content never matters, but a path that names nothing would be a lie in the fixture.
    Set-Content -LiteralPath (Join-Path (Join-Path $scriptFolder 'ci') 'check-coverage-thresholds.py') `
        -Value '# stub threshold gate' -Encoding utf8

    Set-CoverageFixtureProject -Root $root -ProjectName $ProjectName

    Set-Content -LiteralPath (Join-Path $stubFolder 'dotnet.ps1') -Encoding utf8 -Value @'
$stubFolder = Split-Path -Parent $PSCommandPath
# Side-by-side Slices append to the same call log at the same moment, and an append can meet a
# file another stub holds open. So every stub appends through this retry loop.
function Add-CallLine([string] $Path, [string] $Line) {
    for ($try = 1; $try -le 50; $try++) {
        try { [System.IO.File]::AppendAllText($Path, $Line + [Environment]::NewLine); return }
        catch { if ($try -eq 50) { throw }; Start-Sleep -Milliseconds 20 }
    }
}
Add-CallLine (Join-Path $stubFolder 'calls.txt') ($args -join ' ')

# The project list is a file, not a literal, so a test case can make the solution drop a project
# between two runs in the same fixture.
if ($args[0] -eq 'sln') {
    Write-Output 'Project(s)'
    Write-Output '----------'
    foreach ($line in (Get-Content -LiteralPath (Join-Path $stubFolder 'projects.txt'))) {
        Write-Output $line
    }
    exit 0
}

if ($args[0] -eq 'restore' -or $args[0] -eq 'build') {
    Write-Output "stub dotnet $($args[0])"
    exit 0
}

if ($args[0] -eq 'test') {
    # The project name, and two tick markers, so a case can tell which Slices ran at the same time.
    $project = [System.IO.Path]::GetFileNameWithoutExtension([string]$args[1])
    Set-Content -LiteralPath (Join-Path $stubFolder "start-$project.txt") -Value ([DateTime]::UtcNow.Ticks)

    # A test case drops this marker to make one project fail. Nothing else creates it.
    if (Test-Path -LiteralPath (Join-Path $stubFolder 'test-fail.txt')) {
        Write-Output 'stub dotnet test: forced failure'
        exit 1
    }

    # Each marker names one project. zero-tests.txt makes its TRX file count no test.
    # fail-after-coverage.txt makes it write its coverage file and its TRX file, then exit 1.
    function Test-NamedBy([string] $Marker) {
        $path = Join-Path $stubFolder $Marker
        if (-not (Test-Path -LiteralPath $path)) { return $false }
        return ((Get-Content -LiteralPath $path -Raw).Trim() -eq $project)
    }

    $resultsDirectory = $null
    $logFileName = $null
    for ($i = 0; $i -lt $args.Count; $i++) {
        if ($args[$i] -eq '--results-directory' -and $i + 1 -lt $args.Count) {
            $resultsDirectory = $args[$i + 1]
        }
        if ($args[$i] -eq '--logger' -and $i + 1 -lt $args.Count -and $args[$i + 1] -match 'LogFileName=(.+)$') {
            $logFileName = $Matches[1]
        }
    }

    # coverlet writes the file under a run-specific folder, and the completeness check searches
    # recursively, so the stub writes it the same way.
    if ($resultsDirectory) {
        $runFolder = Join-Path $resultsDirectory ([guid]::NewGuid().ToString())
        New-Item -ItemType Directory -Path $runFolder -Force | Out-Null
        Set-Content -LiteralPath (Join-Path $runFolder 'coverage.cobertura.xml') `
            -Value '<coverage />' -Encoding utf8
        if ($logFileName) {
            $total = 1
            if (Test-NamedBy 'zero-tests.txt') { $total = 0 }
            Set-Content -LiteralPath (Join-Path $resultsDirectory $logFileName) -Encoding utf8 `
                -Value "<TestRun><ResultSummary outcome=`"Completed`"><Counters total=`"$total`" executed=`"$total`" passed=`"$total`" failed=`"0`" /></ResultSummary></TestRun>"
        }
    }

    Write-Output 'stub dotnet test'
    Set-Content -LiteralPath (Join-Path $stubFolder "end-$project.txt") -Value ([DateTime]::UtcNow.Ticks)
    if (Test-NamedBy 'fail-after-coverage.txt') { exit 1 }

    # fail-projects.txt lists, one per line, the projects whose test call exits 1.
    $failList = Join-Path $stubFolder 'fail-projects.txt'
    if ((Test-Path -LiteralPath $failList) -and @(Get-Content -LiteralPath $failList | ForEach-Object { $_.Trim() }) -contains $project) { exit 1 }
    exit 0
}

Write-Output "stub dotnet: $($args -join ' ')"
exit 0
'@

    Set-Content -LiteralPath (Join-Path $stubFolder 'docker.ps1') -Encoding utf8 -Value @'
$stubFolder = Split-Path -Parent $PSCommandPath
# Side-by-side Slices append to the same call log at the same moment, and an append can meet a
# file another stub holds open. So every stub appends through this retry loop.
function Add-CallLine([string] $Path, [string] $Line) {
    for ($try = 1; $try -le 50; $try++) {
        try { [System.IO.File]::AppendAllText($Path, $Line + [Environment]::NewLine); return }
        catch { if ($try -eq 50) { throw }; Start-Sleep -Milliseconds 20 }
    }
}
Add-CallLine (Join-Path $stubFolder 'docker-calls.txt') ($args -join ' ')

# The shapes Start-AhkFlowTestSqlContainer needs. 'inspect' answers one blob carrying every field
# the verification reads: the id, the running state, the image, both memory limits, the three
# ownership labels, and the published port. A non-zero exit from 'inspect' means the container does not exist, which is how
# the script decides to build one.
#
# Both ownership labels are read from files the fixture writes, and the fixture asks the real
# helpers for them rather than spelling them out. They have to match what the script derives from
# this fixture's own git repository, or the ownership check refuses the container, and the
# repository one is a path that is different every run.
$project = (Get-Content -LiteralPath (Join-Path $stubFolder 'compose-project.txt') -Raw).Trim()
$repository = (Get-Content -LiteralPath (Join-Path $stubFolder 'repository-id.txt') -Raw).Trim()

switch ($args[0]) {
    'run' { Write-Output 'stubcontainerid'; exit 0 }
    'inspect' {
        # The repository label is a Windows path, so every separator in it has to be escaped before
        # it goes into JSON.
        $repositoryJson = $repository.Replace('\', '\\').Replace('"', '\"')
        # A case writes wrong-image.txt to make verification fail, which is the way to make the
        # start throw after the container exists.
        $image = 'mcr.microsoft.com/mssql/server:2022-CU14-ubuntu-22.04'
        $wrongImagePath = Join-Path $stubFolder 'wrong-image.txt'
        if (Test-Path -LiteralPath $wrongImagePath) { $image = (Get-Content -LiteralPath $wrongImagePath -Raw).Trim() }
        Write-Output ('[{"Id":"stubcontainerid0000000000000000000000000000000000000000000000000000",' +
            '"State":{"Running":true},' +
            '"HostConfig":{"Memory":2684354560},' +
            '"Config":{"Image":"' + $image + '",' +
            '"Env":["ACCEPT_EULA=Y","MSSQL_MEMORY_LIMIT_MB=2048"],' +
            '"Labels":{"com.ahkflowapp.role":"test-sql","com.ahkflowapp.compose-project":"' + $project + '"' +
            ',"com.ahkflowapp.repository":"' + $repositoryJson + '"}},' +
            '"NetworkSettings":{"Ports":{"1433/tcp":[{"HostIp":"127.0.0.1","HostPort":"14399"}]}}}]')
        exit 0
    }
    'ps' { exit 0 }
    'start' { exit 0 }
    'stop' {
        # Backlog 221. What the run still holds when it stops the server. The owner file says
        # whether it holds the test-run lock, for the reason the dotnet stub gives. With a Lane
        # pool, the count is the Lane files another process holds open, the same test
        # Test-AhkFlowLaneFileHeld makes, written out here so the stub loads nothing it tests.
        $owner = Test-Path -LiteralPath (Join-Path (Split-Path -Parent $stubFolder) '.test-run.lock.owner')
        Add-CallLine (Join-Path $stubFolder 'stop-owner.txt') ([string] $owner)
        if (-not [string]::IsNullOrWhiteSpace($env:AHKFLOW_TEST_LANES_ROOT)) {
            $held = 0
            foreach ($lane in @(Get-ChildItem -LiteralPath $env:AHKFLOW_TEST_LANES_ROOT -Filter 'lane-*.lock' -File)) {
                try { [System.IO.File]::Open($lane.FullName, 'OpenOrCreate', 'ReadWrite', 'None').Dispose() }
                catch { $held++ }
            }
            Add-CallLine (Join-Path $stubFolder 'stop-lanes.txt') ([string] $held)
        }
        $stopExitPath = Join-Path $stubFolder 'stop-exit.txt'
        if (Test-Path -LiteralPath $stopExitPath) {
            Write-Output 'stub docker: refused to stop'
            exit ([int] (Get-Content -LiteralPath $stopExitPath -Raw).Trim())
        }
        exit 0
    }
    'exec' { exit 0 }
    'logs' { Write-Output 'stub docker logs'; exit 0 }
    'rm' { exit 0 }
    default { exit 0 }
}
'@

    # Asked of the real helpers, against this fixture's own git repository, rather than written out
    # here. The Compose project carries a hash of the fixture's path and the repository label is
    # that path, so both are different on every run and neither can be a literal. Asking also keeps
    # the stub honest: if the naming rule changes, the stub follows it instead of disagreeing.
    $ownership = & pwsh -NoProfile -Command (
        ". '$(Join-Path $scriptFolder 'worktree-docker.common.ps1')'; " +
        ". '$(Join-Path $scriptFolder 'worktree-git.common.ps1')'; " +
        ". '$(Join-Path $scriptFolder 'test-sql-container.common.ps1')'; " +
        "Write-Output (Get-AhkFlowTestSqlComposeProject -RepoRoot '$root'); " +
        "Write-Output (Get-WorktreeRepositoryId -RepoRoot '$root')")

    if (@($ownership).Count -lt 2) {
        throw "Could not resolve the fixture's container ownership from the real helpers. Got: $($ownership -join '; ')"
    }

    Set-Content -LiteralPath (Join-Path $stubFolder 'compose-project.txt') -Encoding utf8 -Value ([string] $ownership[0]).Trim()
    Set-Content -LiteralPath (Join-Path $stubFolder 'repository-id.txt') -Encoding utf8 -Value ([string] $ownership[1]).Trim()

    Set-Content -LiteralPath (Join-Path $stubFolder 'reportgenerator.ps1') -Encoding utf8 -Value @'
$stubFolder = Split-Path -Parent $PSCommandPath
# Side-by-side Slices append to the same call log at the same moment, and an append can meet a
# file another stub holds open. So every stub appends through this retry loop.
function Add-CallLine([string] $Path, [string] $Line) {
    for ($try = 1; $try -le 50; $try++) {
        try { [System.IO.File]::AppendAllText($Path, $Line + [Environment]::NewLine); return }
        catch { if ($try -eq 50) { throw }; Start-Sleep -Milliseconds 20 }
    }
}
Add-CallLine (Join-Path $stubFolder 'reportgenerator-calls.txt') ($args -join ' ')

# A test case drops this marker to fail the report step. Nothing else creates it.
if (Test-Path -LiteralPath (Join-Path $stubFolder 'report-fail.txt')) {
    Write-Output 'stub reportgenerator: forced failure'
    exit 1
}

# -targetdir is relative, and the runner pushes its repository root, so this is the same folder
# the runner reads back afterwards.
$reportFolder = Join-Path (Get-Location).Path 'CoverageReport'
New-Item -ItemType Directory -Path $reportFolder -Force | Out-Null
Set-Content -LiteralPath (Join-Path $reportFolder 'index.html') -Value '<html></html>' -Encoding utf8
Set-Content -LiteralPath (Join-Path $reportFolder 'Cobertura.xml') -Value '<coverage />' -Encoding utf8
Set-Content -LiteralPath (Join-Path $reportFolder 'SummaryGithub.md') -Value '# stub summary' -Encoding utf8
Set-Content -LiteralPath (Join-Path $reportFolder 'Summary.json') -Encoding utf8 `
    -Value '{ "summary": { "linecoverage": 90.1, "branchcoverage": 80.2 } }'

Write-Output 'stub reportgenerator'
exit 0
'@

    Set-Content -LiteralPath (Join-Path $stubFolder 'python.ps1') -Encoding utf8 -Value @'
$stubFolder = Split-Path -Parent $PSCommandPath
# Side-by-side Slices append to the same call log at the same moment, and an append can meet a
# file another stub holds open. So every stub appends through this retry loop.
function Add-CallLine([string] $Path, [string] $Line) {
    for ($try = 1; $try -le 50; $try++) {
        try { [System.IO.File]::AppendAllText($Path, $Line + [Environment]::NewLine); return }
        catch { if ($try -eq 50) { throw }; Start-Sleep -Milliseconds 20 }
    }
}
Add-CallLine (Join-Path $stubFolder 'python-calls.txt') ($args -join ' ')
Write-Output 'stub coverage footer'
exit 0
'@

    return $root
}

function Set-CoverageFixtureProject {
    <#
      Write the fixture's project set: one .csproj per name, and the projects.txt the dotnet stub
      answers 'sln list' from. Called again on an existing fixture to change the set between runs.

      Forward slashes on purpose. Join-Path in Get-AhkFlowCoverageProject resolves them on Windows
      and on Linux; backslashes would only work on Windows.
    #>
    param(
        [Parameter(Mandatory)][string] $Root,
        [Parameter(Mandatory)][string[]] $ProjectName
    )

    $relative = @()
    foreach ($name in $ProjectName) {
        $folder = Join-Path (Join-Path $Root 'tests') $name
        New-Item -ItemType Directory -Path $folder -Force | Out-Null

        # The coverlet.collector reference is what makes Get-AhkFlowCoverageProject keep a project.
        Set-Content -LiteralPath (Join-Path $folder "$name.csproj") -Encoding utf8 -Value @"
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup>
    <PackageReference Include="coverlet.collector" />
  </ItemGroup>
</Project>
"@

        $relative += "tests/$name/$name.csproj"
    }

    Set-Content -LiteralPath (Join-Path (Join-Path $Root 'stub') 'projects.txt') `
        -Value $relative -Encoding utf8
}

function Remove-CoverageFixture {
    param([string] $Root)
    if ($Root -and (Test-Path -LiteralPath $Root)) {
        Remove-Item -LiteralPath $Root -Recurse -Force -ErrorAction SilentlyContinue
    }
}

function Invoke-InFixture {
    param(
        [Parameter(Mandatory)][string] $Root,
        [Parameter(Mandatory)][string] $ScriptName,
        [string[]] $Argument = @()
    )

    $previousHolder = $env:AHKFLOW_TEST_LANES_HOLDER
    if ([string]::IsNullOrWhiteSpace($env:AHKFLOW_TEST_LANES_ROOT) -and [string]::IsNullOrWhiteSpace($env:AHKFLOW_TEST_LANES_HOLDER)) {
        $env:AHKFLOW_TEST_LANES_HOLDER = [string]$PID
    }
    $previousPath = $env:PATH
    $env:PATH = (Join-Path $Root 'stub') + [System.IO.Path]::PathSeparator + $previousPath
    try {
        $scriptPath = Join-Path (Join-Path $Root 'scripts') $ScriptName
        $output = & $hostExe -NoProfile -File $scriptPath @Argument 2>&1 | Out-String
        return [pscustomobject]@{ ExitCode = $LASTEXITCODE; Output = $output }
    }
    finally {
        $env:PATH = $previousPath
        $env:AHKFLOW_TEST_LANES_HOLDER = $previousHolder
    }
}

function Invoke-CoverageRun {
    param([Parameter(Mandatory)][string] $Root)
    # The cases that use this helper check the progress lines of a run in sequence. Since
    # backlog 204 the default is Budget, and side by side the Slices end in any order, so the
    # helper asks for 1. The side-by-side cases pass their own -SlicesAtOnce.
    return Invoke-InFixture -Root $Root -ScriptName 'run-coverage.ps1' -Argument @('-SlicesAtOnce', '1')
}

function Get-ProgressHistoryFolder {
    param([Parameter(Mandatory)][string] $Root)
    # The same expression the module uses, so the folder matches on Windows and on Linux.
    return (Join-Path $Root 'TestResults\progress')
}

function Get-SavedTiming {
    param([Parameter(Mandatory)][string] $Root, [string] $RunnerKey = 'run-coverage')

    $path = Join-Path (Get-ProgressHistoryFolder -Root $Root) "$RunnerKey.json"
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { return $null }
    return (Get-Content -LiteralPath $path -Raw | ConvertFrom-Json)
}

function Get-ProgressLine {
    <# Every progress line in a run's output, in the order it printed them. #>
    param([Parameter(Mandatory)][string] $Output)
    return @(($Output -split "`r?`n") | Where-Object { $_ -match '^\[\s*\d+/\d+(?: done)?\]\s' })
}

function Get-StubCall {
    param([string] $Root, [string] $Name = 'calls.txt')
    $path = Join-Path (Join-Path $Root 'stub') $Name
    if (-not (Test-Path -LiteralPath $path)) { return @() }
    return @(Get-Content -LiteralPath $path)
}

function Get-StubTick {
    param([string] $Root, [string] $File)
    return [long](Get-Content -LiteralPath (Join-Path (Join-Path $Root 'stub') $File) -Raw).Trim()
}

function Set-StubMarker {
    param([string] $Root, [string] $Name, [string] $Value)
    Set-Content -LiteralPath (Join-Path (Join-Path $Root 'stub') $Name) -Value $Value -Encoding utf8
}

function Get-StartOrder {
    param([string] $Output)
    return @(($Output -split "`r?`n") | Where-Object { $_ -match '^start (\S+)  log ' } | ForEach-Object { ($_ -split ' ')[1] })
}

function Use-RunAttempt {
    param([AllowNull()][string] $Value, [scriptblock] $Body)
    $previous = $env:AHKFLOW_RUN_ATTEMPT
    try {
        if ($null -eq $Value) { Remove-Item Env:\AHKFLOW_RUN_ATTEMPT -ErrorAction SilentlyContinue }
        else { $env:AHKFLOW_RUN_ATTEMPT = $Value }
        & $Body
    }
    finally {
        if ($null -eq $previous) { Remove-Item Env:\AHKFLOW_RUN_ATTEMPT -ErrorAction SilentlyContinue }
        else { $env:AHKFLOW_RUN_ATTEMPT = $previous }
    }
}

$script:IntegrationProject = @(
    'AHKFlowApp.Application.Tests'
    'AHKFlowApp.CLI.Tests'
    'AHKFlowApp.API.Tests'
    'AHKFlowApp.Infrastructure.Tests'
)

# Each Slice checks that its project file exists, so the fixture writes the four that the
# Integration Mode names.
function Add-IntegrationProject {
    param([string] $Root)
    foreach ($name in $script:IntegrationProject) {
        $folder = Join-Path (Join-Path $Root 'tests') $name
        New-Item -ItemType Directory -Path $folder -Force | Out-Null
        Set-Content -LiteralPath (Join-Path $folder "$name.csproj") -Value '<Project />' -Encoding utf8
    }
}

function Invoke-IntegrationRun {
    param([string] $Root, [string[]] $Argument = @())
    return Invoke-InFixture -Root $Root -ScriptName 'test-fast.ps1' -Argument (@('-Mode', 'Integration') + $Argument)
}

function Complete-CoverageRunnerSuite {
    <# Print the result of the Suite, and exit 1 when a case failed. #>
    param([Parameter(Mandatory)][string] $Name)

    if ($script:Failures.Count -gt 0) {
        Write-Host ''
        Write-Host "FAILED: $($script:Failures.Count) test(s)" -ForegroundColor Red
        foreach ($failure in $script:Failures) {
            Write-Host "  - $failure" -ForegroundColor Red
        }
        exit 1
    }

    Write-Host ''
    Write-Host "$Name tests passed." -ForegroundColor Green
}
