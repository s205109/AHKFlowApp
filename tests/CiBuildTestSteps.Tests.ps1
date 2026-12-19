#Requires -Version 7.0

# Reads every workflow under .github/workflows that ends in .yml or .yaml, as text, with regular
# expressions. That is the way tests/ShippingPrClosesItemWorkflow.Tests.ps1 reads its workflow,
# because PowerShell ships no YAML parser.
#
# It reads a job in one layout only: the job key alone on its line at the two-space indent, and
# each step starting with '- ' at the six-space indent. A test step is a step of such a job whose
# run: command starts with the words dotnet test. The suite pins the test steps, and the runner, of
# every job that has one.
#
# YAML allows other layouts, as in '  build: # deploy', or steps at the indent of steps:. The suite
# cannot read those. So it also counts the words dotnet test, case-sensitive, in each workflow
# outside whole-line comments. It fails when that count is higher than the number of test steps it
# found. A test run that the workflow text does not name, such as one inside a script the workflow
# calls, is not counted. Backlog 234 added the count.
#
# Backlog 156 found two faults, and this suite pins both fixes. Backlog 232 found that both fixes
# had reached the build-test job in ci.yml only, because this suite read only that job. So the
# suite now reads every job in the layout above.
#
# One result file name. The step named every result file test-results.trx. All eight test projects
# wrote that one name, each overwrote the one before, and Publish test results read a single file.
#
# E2E beside Docker. One dotnet test call ran every test project at the same time on one runner.
# One project left its SQL container for Ryuk, which removed it 10 seconds after that project
# exited. The removal changed the runner's network. Chromium then failed the downloads of an E2E
# page that was booting at that moment, with net::ERR_NETWORK_CHANGED. So the E2E project now runs
# in a step of its own, before the other test projects.
#
# The runner. ubuntu-latest became Ubuntu 26.04, where Playwright 1.59.0 could not install
# Chromium. Backlog 232 pinned the jobs to ubuntu-24.04. Backlog 233 upgraded Playwright and moved
# them back. Every job that runs dotnet test runs the E2E tests, so each one must run on the
# runner of the build-test job in ci.yml. The suite holds no runner label of its own.
#
# Run it by hand with:  pwsh ./tests/CiBuildTestSteps.Tests.ps1

[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$failures = @()
function Assert-True {
    param([bool] $Condition, [string] $Message)
    if (-not $Condition) { $script:failures += $Message }
}

$E2EProject = 'tests/AHKFlowApp.E2E.Tests/AHKFlowApp.E2E.Tests.csproj'
$E2EExclusion = 'FullyQualifiedName!~AHKFlowApp.E2E.Tests.'

# The workflow's comments name dotnet test and the E2E project while they explain the steps. A
# match on the raw text would count a comment as part of a test step. Drop every whole-line
# comment first.
function Remove-CommentLine {
    param([AllowEmptyString()][string] $Text)
    $kept = @(($Text -split "`r?`n") | Where-Object { $_ -notmatch '^\s*#' })
    return ($kept -join "`n")
}

# The name of the job that a line starts, or $null. A job key stands alone on its line at the
# two-space indent, optionally in quotes. A key with anything after its colon, even a comment, is
# not a key the suite can read.
function Get-JobKeyName {
    param([AllowEmptyString()][string] $Line)
    $match = [regex]::Match($Line, '^  [''"]?(?<name>[A-Za-z0-9_-]+)[''"]?:\s*$')
    if ($match.Success) { return $match.Groups['name'].Value }
    return $null
}

# The steps of one job, in file order, one string each. A step starts at a line that opens with
# '- ' at the six-space step indent, and runs until the next step or the end of the job. A job ends
# at every line at the two-space indent or less. So a key the suite cannot read starts no job, and
# its steps are not added to the job above it.
function Get-JobStep {
    param([AllowEmptyString()][string] $Text, [string] $Job)

    $steps = @()
    $inJob = $false
    $current = $null
    foreach ($line in ($Text -split "`r?`n")) {
        if ($line -match '^\s{0,2}\S') {
            if ($null -ne $current) { $steps += $current; $current = $null }
            $inJob = (Get-JobKeyName -Line $line) -eq $Job
            continue
        }
        if (-not $inJob) { continue }
        if ($line -match '^      - ') {
            if ($null -ne $current) { $steps += $current }
            $current = $line
            continue
        }
        if ($null -ne $current) { $current += "`n" + $line }
    }
    if ($null -ne $current) { $steps += $current }
    return @($steps)
}

# The value of one key of a step, or $null when the step has no such key. A block value, as in
# 'run: >' or 'run: |', continues on every following line indented deeper than the key.
#
# A folded block whose lines share one indent reaches the shell as one line, so it comes back as
# one line. YAML keeps the line breaks of a literal block, of a more-indented line, and of a blank
# line inside a folded block, so those come back as separate lines.
function Get-StepValue {
    param([string] $StepText, [string] $Key)

    $lines = @($StepText -split "`n")
    for ($i = 0; $i -lt $lines.Count; $i++) {
        $match = [regex]::Match($lines[$i], '^(?<indent>\s*(?:-\s+)?)' + [regex]::Escape($Key) + ':\s*(?<rest>.*)$')
        if (-not $match.Success) { continue }

        $rest = $match.Groups['rest'].Value.Trim()
        if ($rest -notmatch '^[>|][+-]?$') { return $rest }

        $keyColumn = $match.Groups['indent'].Length
        $block = @()
        $oneLine = $rest.StartsWith('>')
        $contentIndent = -1
        $sawBlank = $false
        for ($j = $i + 1; $j -lt $lines.Count; $j++) {
            if ($lines[$j].Trim() -eq '') { $sawBlank = $true; continue }
            $indent = $lines[$j].Length - $lines[$j].TrimStart().Length
            if ($indent -le $keyColumn) { break }
            if ($contentIndent -lt 0) { $contentIndent = $indent }
            elseif ($sawBlank -or $indent -ne $contentIndent) { $oneLine = $false }
            $sawBlank = $false
            $block += $lines[$j].Trim()
        }
        $separator = if ($oneLine) { ' ' } else { "`n" }
        return ($block -join $separator)
    }
    return $null
}

# The words of a shell command. A double-quoted part stays inside its word, the way the shell reads
# it, so --collect:"XPlat Code Coverage" is one word.
function Split-CommandWord {
    param([string] $Command)
    return @([regex]::Matches($Command, '(?:[^\s"]+|"[^"]*")+') | ForEach-Object { $_.Value })
}

# The steps of one job whose run: command starts with dotnet test. A step name or a comment that
# mentions dotnet test does not make a test step. Neither does a command that holds the words later,
# as 'echo dotnet test' does: that step runs no test.
#
# Arguments are the words after 'dotnet test'. Project is the first of them when it is not an
# option: dotnet test takes its project or solution there, and with none it runs the solution in
# the working directory. Filters holds every --filter value without its quotes. Condition is the
# step's if: expression without its ${{ }} wrapper, or $null when the step has no if:.
# SingleCommand is true when the run: value is one shell command: no line break reaches the shell,
# and no ;, & or | stands outside quotes.
function Get-DotnetTestStep {
    param([AllowEmptyString()][string] $WorkflowText, [string] $Job)

    $steps = @(Get-JobStep -Text (Remove-CommentLine -Text $WorkflowText) -Job $Job)
    $testSteps = @()
    for ($i = 0; $i -lt $steps.Count; $i++) {
        $run = Get-StepValue -StepText $steps[$i] -Key 'run'
        if ($null -eq $run) { continue }

        $words = @(Split-CommandWord -Command $run)
        if ($words.Count -lt 2 -or $words[0] -cne 'dotnet' -or $words[1] -cne 'test') { continue }

        $arguments = @($words | Select-Object -Skip 2)

        $project = $null
        if ($arguments.Count -gt 0 -and -not $arguments[0].StartsWith('-')) { $project = $arguments[0] }

        $filters = @()
        for ($a = 0; $a -lt $arguments.Count; $a++) {
            if ($arguments[$a] -ceq '--filter' -and $a + 1 -lt $arguments.Count) {
                $filters += $arguments[$a + 1]
            }
            elseif ($arguments[$a] -match '^--filter[:=](?<value>.+)$') {
                $filters += $Matches.value
            }
        }
        $filters = @($filters | ForEach-Object { $_ -replace '^"(.*)"$', '$1' })

        $condition = Get-StepValue -StepText $steps[$i] -Key 'if'
        if ($null -ne $condition) {
            $condition = ($condition -replace '^\$\{\{\s*(.*?)\s*\}\}$', '$1') -replace '\s+', ' '
        }

        $unquoted = ($run -replace '"[^"]*"', '') -replace "'[^']*'", ''
        $singleCommand = (-not $run.Contains("`n")) -and ($unquoted -notmatch '[;&|]')

        $testSteps += [pscustomobject] @{
            Index         = $i
            Text          = $steps[$i]
            Command       = $run
            Arguments     = $arguments
            Project       = $project
            Filters       = $filters
            Condition     = $condition
            SingleCommand = $singleCommand
        }
    }
    return @($testSteps)
}

# The names of the jobs below the top-level jobs: line, in file order. A job is a key that
# Get-JobKeyName can read; a key it cannot read is left out. A comment at the start of a line would
# end the jobs: block, so drop them first.
function Get-WorkflowJobName {
    param([AllowEmptyString()][string] $WorkflowText)

    $names = @()
    $inJobs = $false
    foreach ($line in ((Remove-CommentLine -Text $WorkflowText) -split "`n")) {
        if ($line -match '^\S') { $inJobs = $line -match '^jobs:\s*$'; continue }
        if (-not $inJobs) { continue }
        $name = Get-JobKeyName -Line $line
        if ($null -ne $name) { $names += $name }
    }
    return @($names)
}

# The runs-on: value of one job, at the four-space indent, or $null when the job has none. As in
# Get-JobStep, the job ends at the next line at the two-space indent or less.
function Get-JobRunner {
    param([AllowEmptyString()][string] $WorkflowText, [string] $Job)

    $inJobs = $false
    $inJob = $false
    foreach ($line in ((Remove-CommentLine -Text $WorkflowText) -split "`n")) {
        if ($line -match '^\S') { $inJobs = $line -match '^jobs:\s*$'; $inJob = $false; continue }
        if (-not $inJobs) { continue }
        if ($line -match '^\s{0,2}\S') {
            $inJob = (Get-JobKeyName -Line $line) -eq $Job
            continue
        }
        if (-not $inJob) { continue }
        $match = [regex]::Match($line, '^    runs-on:\s*(?<runner>\S.*?)\s*$')
        if ($match.Success) { return $match.Groups['runner'].Value }
    }
    return $null
}

# Every job that runs dotnet test, whatever the step passes to it. A step can name the E2E tests in
# many forms: the .csproj, its folder, the solution, or no argument at all. A rule that looks for
# one of those forms misses the others, and a missed job is the fault backlog 232 fixed. So every
# such job counts. A job that runs only other test projects, with the E2E tests excluded, would
# need a narrower rule here.
function Get-TestJobName {
    param([AllowEmptyString()][string] $WorkflowText)

    return @(Get-WorkflowJobName -WorkflowText $WorkflowText | Where-Object {
            @(Get-DotnetTestStep -WorkflowText $WorkflowText -Job $_).Count -gt 0
        })
}

# One problem when the text names dotnet test more often than the suite found test steps, else none.
# The suite reads one layout only. A job in another layout yields no test step, so it would skip
# every check without this count. Whole-line comments do not count; every other mention does, so a
# step name or an echo that names dotnet test fails too.
function Get-UnreadTestCallProblem {
    param([AllowEmptyString()][string] $WorkflowText)

    $pattern = '\bdotnet\s+test\b'
    $named = [regex]::Matches((Remove-CommentLine -Text $WorkflowText), $pattern).Count
    $found = 0
    foreach ($job in @(Get-WorkflowJobName -WorkflowText $WorkflowText)) {
        $found += @(Get-DotnetTestStep -WorkflowText $WorkflowText -Job $job).Count
    }
    if ($named -le $found) { return @() }

    return @("The text names dotnet test $named time(s) outside comment lines, but the suite found only $found test step(s) in jobs it can read. A test step is a step whose run: command starts with dotnet test. Write each job key alone on its line at the two-space indent, and start each step with '- ' at the six-space indent, as ci.yml does. Any other text that names dotnet test counts too, such as a step name, an echo, or a comment after a command.")
}

# One problem when the job runs on another runner than the build-test job in ci.yml, else none.
function Get-RunnerProblem {
    param([AllowEmptyString()][string] $WorkflowText, [string] $Job, [string] $Expected)

    $runner = Get-JobRunner -WorkflowText $WorkflowText -Job $Job
    if ($runner -cne $Expected) {
        return @("The $Job job runs the E2E tests, so it must run on the same runner as the build-test job in ci.yml. Expected: $Expected. Found: $runner")
    }
    return @()
}

# Every problem the dotnet test steps have, one line of text each. No problems means they are right.
function Get-TestStepProblem {
    param([AllowEmptyString()][string] $WorkflowText, [string] $Job)

    $problems = @()
    $testSteps = @(Get-DotnetTestStep -WorkflowText $WorkflowText -Job $Job)

    foreach ($step in $testSteps) {
        if ($step.Command.Contains('LogFileName=')) {
            $problems += "The $Job job: " + 'A dotnet test step must not set LogFileName. Every test project then writes that one file, and each overwrites the one before. Pass --logger trx and let VSTest name each file.'
        }

        # The checks below read one dotnet test call. A second command in the same step would run
        # unchecked, and a second dotnet test with no filter runs the E2E tests beside the Docker
        # projects again.
        if (-not $step.SingleCommand) {
            $problems += "The $Job job: " + 'Every dotnet test step must run exactly one command: one dotnet test call, with no second line and no ;, & or | outside quotes. A second command runs without these checks.'
        }
    }

    if ($testSteps.Count -lt 2) {
        $problems += "The $Job job must run dotnet test in two steps: the E2E project alone, then every other test project."
        return @($problems)
    }

    # An argument of the command, not text anywhere in the step. A step name can hold the path while
    # the command runs the whole solution.
    $e2eSteps = @($testSteps | Where-Object { $_.Arguments -ccontains $E2EProject })
    if ($e2eSteps.Count -ne 1) {
        $problems += "The $Job job: Exactly one dotnet test step must pass $E2EProject as an argument. Found $($e2eSteps.Count)."
        return @($problems)
    }
    $e2e = $e2eSteps[0]

    if ($e2e.Project -cne $E2EProject) {
        $problems += "The $Job job: The E2E step must pass $E2EProject as the first argument of dotnet test, so dotnet test runs that project and no other."
    }

    $e2eId = [regex]::Match($e2e.Text, '(?m)^\s+id:\s*(?<id>[A-Za-z0-9_-]+)\s*$')
    if (-not $e2eId.Success) {
        $problems += "The $Job job: " + 'The E2E step must carry an id:, so the steps after it can read its outcome.'
    }

    foreach ($other in @($testSteps | Where-Object { $_.Index -ne $e2e.Index })) {
        # The whole value, not a part of it. A longer filter can bring the E2E tests back:
        # FullyQualifiedName!~AHKFlowApp.E2E.Tests.|FullyQualifiedName~AHKFlowApp.E2E.Tests. still
        # holds the exclusion, and runs every E2E test.
        if ($other.Filters.Count -ne 1 -or $other.Filters[0] -cne $E2EExclusion) {
            $problems += "The $Job job: Every other dotnet test step must pass exactly one filter, --filter `"$E2EExclusion`". Any other filter can run the E2E tests again, beside the projects that remove Docker containers. Found: $($other.Filters -join ' ; ')"
        }

        # First, not last. Ryuk removes a finished project's containers 10 seconds after that
        # project exits. With E2E last, those removals land while the E2E step starts its boots.
        if ($other.Index -lt $e2e.Index) {
            $problems += "The $Job job: " + 'The E2E step must run before every other dotnet test step. Ryuk removes the containers of the other projects after they exit.'
        }

        # The whole expression, compared exactly. The expression language has many ways to say
        # "only after success", and no pattern rules them all out. Each part is there for a reason.
        # !cancelled() replaces the implicit success(): without a status function, a failed E2E
        # step skips this step. always() would also run it on a cancelled run. The two outcomes
        # run it after E2E passed or failed, and skip it when E2E was skipped, as after a failed
        # build or when the path filter in ci.yml found no code change.
        if ($e2eId.Success) {
            $id = $e2eId.Groups['id'].Value
            $expected = "!cancelled() && (steps.$id.outcome == 'success' || steps.$id.outcome == 'failure')"
            if ($other.Condition -cne $expected) {
                $problems += "The $Job job: Every other dotnet test step must run after the E2E step passed or failed, and only then. Its if: must be `${{ $expected }}. Found: $($other.Condition)"
            }
        }
    }

    return @($problems)
}

# The workflow files directly in one folder, by name. GitHub runs a workflow whose file ends in .yml
# or .yaml, so both count. -Force lists hidden files too: without it, Get-ChildItem skips them.
function Get-WorkflowFile {
    param([string] $Directory)
    return @(Get-ChildItem -LiteralPath $Directory -File -Force |
            Where-Object { $_.Extension -in '.yml', '.yaml' } |
            Sort-Object Name)
}

$ciPath = Join-Path $repoRoot '.github/workflows/ci.yml'
$ciText = [System.IO.File]::ReadAllText($ciPath)

# --- Every job, in every workflow, that runs dotnet test ---

# Two empty reads would compare equal, and every runner check would then pass with nothing checked.
$ciRunner = Get-JobRunner -WorkflowText $ciText -Job 'build-test'
Assert-True (-not [string]::IsNullOrWhiteSpace($ciRunner)) 'The build-test job in ci.yml must have a runs-on: value. The runner check compares every job that runs dotnet test with it.'

$testJobs = @()
foreach ($workflow in @(Get-WorkflowFile -Directory (Join-Path $repoRoot '.github/workflows'))) {
    $workflowText = [System.IO.File]::ReadAllText($workflow.FullName)
    foreach ($job in @(Get-TestJobName -WorkflowText $workflowText)) {
        $testJobs += "$($workflow.Name):$job"
        foreach ($problem in @(Get-RunnerProblem -WorkflowText $workflowText -Job $job -Expected $ciRunner)) {
            Assert-True $false "$($workflow.Name): $problem"
        }
        foreach ($problem in @(Get-TestStepProblem -WorkflowText $workflowText -Job $job)) {
            Assert-True $false "$($workflow.Name): $problem"
        }
    }
    foreach ($problem in @(Get-UnreadTestCallProblem -WorkflowText $workflowText)) {
        Assert-True $false "$($workflow.Name): $problem"
    }
}

# Discovery that finds nothing would leave every check above with nothing to check.
foreach ($known in @('ci.yml:build-test', 'deploy-api.yml:build-test-publish', 'release-cli.yml:test')) {
    Assert-True ($testJobs -ccontains $known) "The suite must find the job $known, which runs dotnet test. Found: $($testJobs -join ', ')"
}

# The cases below mutate the real file by exact text, so they only make sense once it is right.
if ($failures.Count -gt 0) {
    foreach ($failure in $failures) { Write-Host ''; Write-Host $failure -ForegroundColor Red }
    Write-Host ''
    throw "CiBuildTestSteps tests failed with $($failures.Count) problem(s)."
}

# --- A test job on another runner goes red ---

# The runner check does nothing different per job, so one synthetic job proves it can go red. Its
# step passes no argument: discovery reads only whether a step calls dotnet test. Its runner is the
# real one with -other added, so it differs from build-test whatever runner that job uses.
$smoke = @(
    'jobs:'
    '  smoke:'
    "    runs-on: $ciRunner-other"
    '    steps:'
    '      - run: dotnet test --no-build'
) -join "`n"
$smokeJobs = @(Get-TestJobName -WorkflowText $smoke)
Assert-True (($smokeJobs.Count -eq 1) -and ($smokeJobs[0] -ceq 'smoke')) "A synthetic workflow must yield exactly the test job smoke. Got: $($smokeJobs -join ', ')"
$smokeProblems = @(Get-RunnerProblem -WorkflowText $smoke -Job 'smoke' -Expected $ciRunner)
$smokeHit = @($smokeProblems | Where-Object { $_.Contains('must run on the same runner as the build-test job in ci.yml') })
Assert-True ($smokeHit.Count -gt 0) "A test job on another runner than build-test must report a runner problem. Got: $($smokeProblems -join ' | ')"

# --- A workflow that ends in .yaml is read ---

# GitHub runs a workflow whose file ends in .yml or .yaml. A file with another extension is no
# workflow, so the listing leaves it out. A hidden workflow is still a workflow. .d.yaml is hidden
# on Linux and macOS by its leading dot, and on Windows by its attribute.
$folder = Join-Path ([System.IO.Path]::GetTempPath()) ('ahkflow-ci-steps-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder | Out-Null
try {
    foreach ($name in 'a.yml', 'b.yaml', 'c.json', '.d.yaml') {
        New-Item -ItemType File -Path (Join-Path $folder $name) | Out-Null
    }
    if ($IsWindows) {
        [System.IO.File]::SetAttributes((Join-Path $folder '.d.yaml'), [System.IO.FileAttributes]::Hidden)
    }
    $names = [string[]]@(Get-WorkflowFile -Directory $folder | ForEach-Object Name)
    [Array]::Sort($names, [StringComparer]::Ordinal)
    Assert-True (($names -join ',') -ceq '.d.yaml,a.yml,b.yaml') "Get-WorkflowFile must list .d.yaml, a.yml and b.yaml, and no other file. Got: $($names -join ', ')"
}
finally {
    Remove-Item -LiteralPath $folder -Recurse -Force
}

# --- Each assertion can go red ---

# A replacement that changes nothing proves nothing, and its case would pass for the wrong reason.
function Get-Mutation {
    param([string] $Text, [string] $Old, [string] $New)
    if (-not $Text.Contains($Old)) {
        throw "The mutation target '$Old' is not in the text. Fix this suite, not the workflow."
    }
    return $Text.Replace($Old, $New)
}

function Test-MutationCase {
    param([string] $Name, [string] $WorkflowText, [string] $Expected, [string] $Job = 'build-test')
    $found = @(Get-TestStepProblem -WorkflowText $WorkflowText -Job $Job)
    $hit = @($found | Where-Object { $_.Contains($Expected) })
    Assert-True ($hit.Count -gt 0) "Mutation '$Name' must report a problem containing '$Expected'. Got: $($found -join ' | ')"
}

$fixedName = Get-Mutation $ciText '--logger trx' '--logger "trx;LogFileName=test-results.trx"'
Test-MutationCase 'one fixed result file name again' $fixedName 'must not set LogFileName'

# The regression the split exists for: back to one dotnet test call for everything.
$oneCall = Get-Mutation $ciText "dotnet test $E2EProject" 'echo no separate E2E step'
Test-MutationCase 'one dotnet test call again' $oneCall 'in two steps'

# The E2E step runs the whole solution, and only its name still holds the project path.
$nameOnly = Get-Mutation (Get-Mutation $ciText "dotnet test $E2EProject" 'dotnet test') '- name: E2E tests with coverage' "- name: $E2EProject"
Test-MutationCase 'E2E path only in the step name' $nameOnly 'as an argument. Found 0.'

$notFirst = Get-Mutation $ciText "dotnet test $E2EProject" "dotnet test --no-restore $E2EProject"
Test-MutationCase 'E2E path not the first argument' $notFirst 'as the first argument'

$noFilter = Get-Mutation $ciText "--filter `"$E2EExclusion`"" '--blame'
Test-MutationCase 'second step runs E2E again' $noFilter 'must pass exactly one filter'

$widerFilter = Get-Mutation $ciText "--filter `"$E2EExclusion`"" "--filter `"$E2EExclusion|FullyQualifiedName~AHKFlowApp.E2E.Tests.`""
Test-MutationCase 'filter brings E2E back' $widerFilter 'must pass exactly one filter'

# One step, two commands. The checks read the first dotnet test call, so the second one would run
# every E2E test beside the Docker projects, unchecked.
$secondRun = @(
    '        run: >'
    '          dotnet test --configuration Release --no-build --verbosity normal'
    "          --filter `"$E2EExclusion`""
    '          --logger trx'
    '          --collect:"XPlat Code Coverage"'
    '          --results-directory TestResults'
    '          --settings coverlet.runsettings'
) -join "`n"
$twoLines = @(
    '        run: |'
    "          dotnet test --no-build --filter `"$E2EExclusion`""
    '          dotnet test --no-build'
) -join "`n"
$literalBlock = Get-Mutation $ciText $secondRun $twoLines
Test-MutationCase 'a second command on its own line' $literalBlock 'must run exactly one command'

$stepEnd = "          --settings coverlet.runsettings`n      - name: Merge coverage reports"

$chained = Get-Mutation $ciText $stepEnd "          --settings coverlet.runsettings && dotnet test --no-build`n      - name: Merge coverage reports"
Test-MutationCase 'a second command after &&' $chained 'must run exactly one command'

# YAML does not fold a more-indented line or a blank line, so each keeps its line break.
$deeperLine = Get-Mutation $ciText $stepEnd "          --settings coverlet.runsettings`n            dotnet test --no-build`n      - name: Merge coverage reports"
Test-MutationCase 'a second command on a more-indented line' $deeperLine 'must run exactly one command'

$afterBlank = Get-Mutation $ciText $stepEnd "          --settings coverlet.runsettings`n`n          dotnet test --no-build`n      - name: Merge coverage reports"
Test-MutationCase 'a second command after a blank line' $afterBlank 'must run exactly one command'

$noId = Get-Mutation $ciText 'id: e2e_tests' 'continue-on-error: false'
Test-MutationCase 'E2E step has no id' $noId 'must carry an id:'

# Without a status function GitHub applies success(), so a red E2E step skips the other tests.
$implicitSuccess = Get-Mutation $ciText '!cancelled() && ' ''
Test-MutationCase 'no status function' $implicitSuccess 'Its if: must be'

$successOnly = Get-Mutation $ciText " || steps.e2e_tests.outcome == 'failure'" ''
Test-MutationCase 'a red E2E step skips the other tests' $successOnly 'Its if: must be'

$afterSkip = Get-Mutation $ciText "steps.e2e_tests.outcome == 'failure')" "steps.e2e_tests.outcome == 'failure' || steps.e2e_tests.outcome == 'skipped')"
Test-MutationCase 'runs after a skipped E2E step' $afterSkip 'Its if: must be'

$onCancel = Get-Mutation $ciText '!cancelled()' 'always()'
Test-MutationCase 'runs on a cancelled run' $onCancel 'Its if: must be'

# The same check in another workflow. Publish API has no if:, so it runs only after both test steps
# passed. Without a status function the other tests would not run after a red E2E step either.
$deployText = [System.IO.File]::ReadAllText((Join-Path $repoRoot '.github/workflows/deploy-api.yml'))
$deployImplicit = Get-Mutation $deployText '!cancelled() && ' ''
Test-MutationCase 'deploy-api.yml has no status function' $deployImplicit 'Its if: must be' 'build-test-publish'

$earlyStep = Get-Mutation $ciText '      - name: E2E tests with coverage' "      - name: Early tests`n        run: dotnet test --no-build --filter `"$E2EExclusion`"`n      - name: E2E tests with coverage"
Test-MutationCase 'another test step before E2E' $earlyStep 'must run before every other dotnet test step'

# The opposite direction. A comment that names dotnet test and the E2E project must never count as
# a step. The real file already holds such comments, so the real-file check above depends on this.
$commented = Get-Mutation $ciText '      - name: E2E tests with coverage' "      # dotnet test $E2EProject`n      - name: E2E tests with coverage"
$commentProblems = @(Get-TestStepProblem -WorkflowText $commented -Job 'build-test')
Assert-True ($commentProblems.Count -eq 0) "A comment that names dotnet test must not be a problem. Got: $($commentProblems -join ' | ')"

# --- A dotnet test call the suite cannot read goes red ---

function Test-UnreadCase {
    param([string] $Name, [string] $WorkflowText, [string] $Expected)
    $found = @(Get-UnreadTestCallProblem -WorkflowText $WorkflowText)
    $hit = @($found | Where-Object { $_.Contains($Expected) })
    Assert-True ($hit.Count -gt 0) "The text '$Name' must report a problem containing '$Expected'. Got: $($found -join ' | ')"
}

# Layout a, below a job the suite can read. Before the fix, lint took the build step.
$keyComment = @(
    'jobs:'
    '  lint:'
    '    runs-on: ubuntu-24.04'
    '    steps:'
    '      - run: dotnet format --verify-no-changes'
    '  build: # deploy'
    '    runs-on: ubuntu-latest'
    '    steps:'
    '      - run: dotnet test --no-build'
) -join "`n"
$keyCommentJobs = @(Get-TestJobName -WorkflowText $keyComment)
Assert-True ($keyCommentJobs.Count -eq 0) "The text 'layout a below a readable job' must yield no test job. Got: $($keyCommentJobs -join ', ')"
Test-UnreadCase 'layout a below a readable job' $keyComment '1 time(s) outside comment lines, but the suite found only 0 test step(s)'

# Layout b: the steps at the indent of steps:.
$flatSteps = @(
    'jobs:'
    '  build:'
    '    runs-on: ubuntu-latest'
    '    steps:'
    '    - run: dotnet test --no-build'
) -join "`n"
$flatStepsJobs = @(Get-TestJobName -WorkflowText $flatSteps)
Assert-True ($flatStepsJobs.Count -eq 0) "The text 'layout b' must yield no test job. Got: $($flatStepsJobs -join ', ')"
Test-UnreadCase 'layout b' $flatSteps '1 time(s) outside comment lines, but the suite found only 0 test step(s)'

# A readable test job with no runner, then an unreadable test job with one. Before the fix, test
# took both the build step and the build runner.
$mixed = @(
    'jobs:'
    '  test:'
    '    steps:'
    '      - run: dotnet test --no-build'
    '  build: # deploy'
    '    runs-on: ubuntu-latest'
    '    steps:'
    '      - run: dotnet test --no-build'
) -join "`n"
$mixedJobs = @(Get-TestJobName -WorkflowText $mixed)
Assert-True (($mixedJobs.Count -eq 1) -and ($mixedJobs[0] -ceq 'test')) "The text 'readable job, then layout a' must yield exactly the test job test. Got: $($mixedJobs -join ', ')"
$mixedRunner = Get-JobRunner -WorkflowText $mixed -Job 'test'
Assert-True ($null -eq $mixedRunner) "The job test has no runs-on:, so its runner must be empty. Got: $mixedRunner"
Test-UnreadCase 'readable job, then layout a' $mixed '2 time(s) outside comment lines, but the suite found only 1 test step(s)'

# The E2E step no longer runs the E2E tests. Before the fix, it still counted as the E2E step.
$echoed = Get-Mutation $ciText "dotnet test $E2EProject" "echo dotnet test $E2EProject"
Test-UnreadCase 'echo before the E2E call' $echoed '2 time(s) outside comment lines, but the suite found only 1 test step(s)'

# A comment inside the run: command. YAML keeps it, and the shell drops it.
$shellComment = Get-Mutation $ciText "dotnet test $E2EProject" "dotnet test $E2EProject # dotnet test"
Test-UnreadCase 'shell comment after the E2E call' $shellComment '3 time(s) outside comment lines, but the suite found only 2 test step(s)'

# --- Report ---

if ($failures.Count -gt 0) {
    foreach ($failure in $failures) { Write-Host ''; Write-Host $failure -ForegroundColor Red }
    Write-Host ''
    throw "CiBuildTestSteps tests failed with $($failures.Count) problem(s)."
}

Write-Host 'CiBuildTestSteps tests passed.'
