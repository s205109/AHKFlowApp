#Requires -Version 5.1

# Ownership, the name rule, discovery and removal live in worktree-docker.common.ps1, beside the
# Compose project rule, because prune-worktree-docker.ps1 and remove-worktree-local-dev.ps1 need
# them and never load this file. Test-LinkedWorktree comes from worktree-git.common.ps1, so the
# main checkout is recognised by the same probe every other script uses.
#
# Both are loaded through a Join-Path variable, which is the shape scripts/test-fast.ps1 and
# scripts/run-coverage.ps1 already use for this file. tests/CoverageSliceSkip.Tests.ps1 walks the
# whole dot-source graph to derive the CI path filter, and it reads that shape and the
# "$PSScriptRoot\name.ps1" one. A bare '. (Join-Path ...)' is the shape it refuses by name.
$worktreeDockerCommonScript = Join-Path $PSScriptRoot 'worktree-docker.common.ps1'
$worktreeGitCommonScript = Join-Path $PSScriptRoot 'worktree-git.common.ps1'
. $worktreeDockerCommonScript
. $worktreeGitCommonScript

# The image the test container must be built from. AHKFLOW_TEST_SQL_IMAGE replaces it. That
# variable exists so a check can point the script at a tag that does not exist and read the
# failure. Never set it for a normal run: the tests would then run a different SQL Server version
# from every other run.
$script:AhkFlowTestSqlImage = if ([string]::IsNullOrWhiteSpace($env:AHKFLOW_TEST_SQL_IMAGE)) {
    'mcr.microsoft.com/mssql/server:2022-CU14-ubuntu-22.04'
} else {
    $env:AHKFLOW_TEST_SQL_IMAGE
}
$script:AhkFlowTestSqlPassword = 'AHKFlow!Test_2026'

# Backlog 221. Two memory limits, and both are needed. SQL Server 2022 CU14 on cgroup v2 does not
# size itself to the Docker limit, so without its own limit it grows until Docker stops it. 2048 MB
# is the minimum Microsoft supports for SQL Server. The Docker limit leaves about 20 percent above
# it for the rest of the process. tests/AHKFlowApp.TestUtilities/Fixtures/SqlContainerFixture.cs
# holds the same two numbers, and a case in tests/TestSqlContainerLifecycle.Tests.ps1 keeps the two
# files equal.
$script:AhkFlowTestSqlDockerMemoryLimitMiB = 2560
$script:AhkFlowTestSqlServerMemoryLimitMb = 2048

# Reads one property without assuming it is there. docker inspect leaves fields out, and a caller
# with Set-StrictMode turned on would throw on a missing property rather than reading it as $null.
function Get-AhkFlowJsonMember {
    param([object]$Object, [string]$Name)

    if ($null -eq $Object) { return $null }
    $member = $Object.PSObject.Properties[$Name]
    if (-not $member) { return $null }
    return $member.Value
}

# Which Compose project this checkout owns. The same resolution prune-worktree-docker.ps1 uses, in
# the same order: the worktree manifest first, the branch second. Two different resolutions would
# let a renamed branch orphan a container the sweep cannot match.
function Get-AhkFlowTestSqlComposeProject {
    [CmdletBinding()]
    param([string]$RepoRoot)

    if ([string]::IsNullOrWhiteSpace($RepoRoot)) {
        $RepoRoot = Split-Path -Parent $PSScriptRoot
    }

    # Test-LinkedWorktree throws when git cannot answer. Reading that as "this is the main checkout"
    # is not safe. It hands every checkout git cannot read the same name, so two of them would share
    # one container. Their database names are identical, and each takes its own test-run lock, so
    # nothing would stop them writing to one server at the same time. The failure would look like a
    # broken test, not like a broken checkout. Say what is wrong instead.
    try {
        $isLinked = Test-LinkedWorktree $RepoRoot
    }
    catch {
        throw "Could not tell whether '$RepoRoot' is a linked worktree or the main checkout, so the test SQL container cannot be named: $($_.Exception.Message). Naming it anyway would let two checkouts share one container, and their database names are identical. Repair the git state, then run again."
    }

    # The main checkout has no manifest and no branch-derived name, so its identity is the clone
    # itself: the base, then eight characters standing for where that clone lives.
    #
    # It used to be the bare base, shared by every clone on the machine. That is the failure this
    # branch was reviewed for. Two clones both answered 'ahkflowapp', both used
    # 'ahkflowapp-testsql', and both passed the ownership check on it, while each held its own
    # test-run lock. Concurrent migration tests dropped each other's databases, and -FreshSql
    # removed the other run's server.
    #
    # The bare base also used to be what kept the main checkout's container away from the sweep:
    # prune-worktree-docker.ps1 refused any name without a hash suffix. This name has one, so that
    # refusal no longer covers it, and the sweep adds the main checkout to its live set instead.
    if (-not $isLinked) {
        $token = Get-WorktreeRepositoryToken -RepositoryId (Get-WorktreeRepositoryId -RepoRoot $RepoRoot)
        return "$script:WorktreeComposeBaseName`_$token"
    }

    $manifest = Join-Path $RepoRoot 'scripts\.env.worktree'
    if (Test-Path -LiteralPath $manifest) {
        foreach ($entry in Get-Content -LiteralPath $manifest) {
            if ($entry -match '^\s*AHKFLOW_COMPOSE_PROJECT\s*=\s*(.+?)\s*$') {
                return $matches[1].Trim()
            }
        }
    }

    # Scoped here, the same as the four docker functions in this file. Without it, a git that cannot
    # name the branch raises a terminating error under $ErrorActionPreference = 'Stop'. The throw
    # below explains what to repair, and it would never run.
    $PSNativeCommandUseErrorActionPreference = $false
    # Windows PowerShell 5.1 has no such variable. Under 'Stop' it turns each stderr line of a
    # redirected native command into a terminating error instead, so the preference below is
    # scoped here as well. The exit code then decides, on both hosts.
    $ErrorActionPreference = 'Continue'

    $branch = (& git -C $RepoRoot rev-parse --abbrev-ref HEAD 2>$null)
    if ($branch) { $branch = ([string]$branch).Trim() }
    if ($branch -and $branch -ne 'HEAD') {
        return Get-WorktreeComposeProjectForBranch -Branch $branch
    }

    throw "Could not name the Compose project for '$RepoRoot'. The manifest scripts\.env.worktree holds no AHKFLOW_COMPOSE_PROJECT entry, and git could not name the branch."
}

# One 'docker inspect' answers every check. --format is deliberately not used: the PowerShell
# suites that stub docker reply with this JSON shape, and one blob keeps a stub honest about all of
# it rather than about one field at a time. Returns $null when the container does not exist.
function Get-AhkFlowTestSqlContainerState {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory = $true)][string]$ContainerName,
        # Backlog 221. Without it, every failed inspect reads as a missing container, which suits the
        # start: a real Docker failure then fails the build that follows. The stop has no build to
        # fail, so it asks for a throw on any failure other than docker's 'No such object'.
        [switch]$ThrowOnDockerError
    )

    # A container that does not exist is the normal case on a first run, and docker says so with a
    # non-zero exit code. PowerShell 7.4 turns that into a terminating error while
    # $ErrorActionPreference is Stop and $PSNativeCommandUseErrorActionPreference is true, and
    # scripts/test-fast.ps1 only sets that preference inside its PowerShell mode branch. Setting it
    # here creates a copy scoped to this function, so the exit code stays data rather than an error
    # and the caller's own value is untouched when this returns.
    $PSNativeCommandUseErrorActionPreference = $false
    # Windows PowerShell 5.1 has no such variable. Under 'Stop' it turns each stderr line of a
    # redirected native command into a terminating error instead, so the preference below is
    # scoped here as well. The exit code then decides, on both hosts.
    $ErrorActionPreference = 'Continue'

    $output = & docker inspect $ContainerName 2>&1
    if ($LASTEXITCODE -ne 0) {
        # Missing means docker's own line for this exact name. The phrase inside another error, such
        # as a Docker context of that name, proves nothing.
        $missingLine = "Error: No such object: $ContainerName"
        $isMissing = @($output | Where-Object { ([string]$_).Trim() -ceq $missingLine }).Count -gt 0
        if ($ThrowOnDockerError -and -not $isMissing) { throw "docker inspect failed: $($output -join [Environment]::NewLine)" }
        return $null
    }

    # Two steps, for Windows PowerShell 5.1. Its ConvertFrom-Json returns a JSON array as one
    # object, so @() around the pipeline wrapped the whole array as a single element, and every
    # field below read empty. Assigning first and wrapping the variable works on both hosts.
    try { $parsed = $output | ConvertFrom-Json; $inspect = @($parsed) } catch { return $null }
    if ($inspect.Count -lt 1 -or $null -eq $inspect[0]) { return $null }

    $entry = $inspect[0]
    $state = Get-AhkFlowJsonMember -Object $entry -Name 'State'
    $config = Get-AhkFlowJsonMember -Object $entry -Name 'Config'
    $labels = Get-AhkFlowJsonMember -Object $config -Name 'Labels'
    $network = Get-AhkFlowJsonMember -Object $entry -Name 'NetworkSettings'
    $ports = Get-AhkFlowJsonMember -Object $network -Name 'Ports'
    $bindings = @(Get-AhkFlowJsonMember -Object $ports -Name '1433/tcp')

    $hostPort = $null
    if ($bindings.Count -gt 0 -and $null -ne $bindings[0]) {
        $hostPort = [string](Get-AhkFlowJsonMember -Object $bindings[0] -Name 'HostPort')
    }

    # The two memory limits. Docker reports its own limit in bytes, and 0 when there is none. The
    # SQL Server limit is an environment entry. Assigned first and wrapped second, for the same
    # Windows PowerShell 5.1 reason as the inspect result above.
    $hostConfig = Get-AhkFlowJsonMember -Object $entry -Name 'HostConfig'
    $memory = Get-AhkFlowJsonMember -Object $hostConfig -Name 'Memory'
    $memoryBytes = [long]0
    if ($null -ne $memory) { $memoryBytes = [long]$memory }

    $envValue = Get-AhkFlowJsonMember -Object $config -Name 'Env'
    # Case-sensitive on purpose: Linux environment names are, so SQL Server ignores any other case.
    $limitEntry = @($envValue) | Where-Object { $_ -clike 'MSSQL_MEMORY_LIMIT_MB=*' } | Select-Object -First 1
    $sqlServerLimit = [string]$limitEntry -creplace '^MSSQL_MEMORY_LIMIT_MB=', ''

    [pscustomobject]@{
        Id       = [string](Get-AhkFlowJsonMember -Object $entry -Name 'Id')
        Running  = [bool](Get-AhkFlowJsonMember -Object $state -Name 'Running')
        Image    = [string](Get-AhkFlowJsonMember -Object $config -Name 'Image')
        Role     = [string](Get-AhkFlowJsonMember -Object $labels -Name $script:WorktreeTestSqlRoleLabel)
        # Which checkout the container says it belongs to. All three labels are checked before the
        # script restarts or removes anything, so a name collision cannot cost somebody else their
        # container.
        Project  = [string](Get-AhkFlowJsonMember -Object $labels -Name $script:WorktreeTestSqlProjectLabel)
        # And which clone. Two clones can hold a branch by the same name, so the project label
        # agrees between them and cannot tell them apart on its own.
        Repository = [string](Get-AhkFlowJsonMember -Object $labels -Name $script:WorktreeTestSqlRepositoryLabel)
        HostPort = $hostPort
        MemoryBytes = $memoryBytes
        SqlServerMemoryLimitMb = $sqlServerLimit
    }
}

# Refuses a container that carries this checkout's name but not its ownership. Both labels are
# checked, not just the role: the name is derived from the Compose project, so a container whose
# project label says something else was built by a different rule and is not this script's to
# restart, replace, or remove. Throws, because there is no safe way to carry on.
function Assert-AhkFlowTestSqlOwnership {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory = $true)][string]$ContainerName,
        [Parameter(Mandatory = $true)][object]$State,
        [Parameter(Mandatory = $true)][string]$ComposeProject,
        [Parameter(Mandatory = $true)][string]$RepositoryId
    )

    if ($State.Role -ne $script:WorktreeTestSqlRoleValue) {
        throw "A container named '$ContainerName' already exists and does not carry the label $script:WorktreeTestSqlRoleLabel=$script:WorktreeTestSqlRoleValue, so this script did not create it. Rename or remove it, then run again."
    }

    if ($State.Project -ne $ComposeProject) {
        throw "The container named '$ContainerName' says it belongs to the checkout '$($State.Project)', and this checkout is '$ComposeProject'. Removing it would take another checkout's test server. Rename or remove it by hand, then run again."
    }

    # Last, and it is not covered by the check above. Two clones of this repository can each hold a
    # branch by the same name, so both derive the same Compose project and the same container name,
    # and the project label then agrees while the container belongs to somebody else. Refusing is
    # right: reusing it would hand this run the other clone's live server, and both runs write to
    # databases with identical names.
    #
    if ($State.Repository -and $State.Repository -ne $RepositoryId) {
        throw "The container named '$ContainerName' belongs to another clone -- the clone at '$($State.Repository)' -- and this clone is '$RepositoryId'. Using it would give both clones one SQL server, and their database names are identical. Remove it by hand, or run the two clones one at a time."
    }

    # No label at all is refused too, and it is not read as "ours, from before the label existed".
    # An earlier version did read it that way and replaced the container. That was wrong. This name
    # comes from the Compose project, which is derived from a branch name, and two clones can each
    # hold a branch by that name. So an unlabelled container at this name is either this clone's own
    # from before the label, or another clone's, still serving its tests. Nothing here can tell them
    # apart, and the replacement path ended in 'docker rm --force' against a running server.
    #
    # One upgraded caller and one older container in another clone was enough to reach it, so this
    # refuses instead and names the command that clears it. A developer pays this once, on the first
    # run after the upgrade, and every container built from here on carries the label.
    if ([string]::IsNullOrWhiteSpace($State.Repository)) {
        throw "The container named '$ContainerName' does not say which clone owns it, so this script cannot tell which clone built it -- this one, before it started recording that, or another clone of this repository that is using it right now. It will not be removed on a guess. Check that no other checkout is running tests against it, then clear it with: docker rm --force $ContainerName"
    }
}

# Everything a container must prove before a run trusts it: the right image, both memory limits,
# running, a published port, and an answer to a trivial query. Returns $null when it passes, or a
# sentence saying what failed.
#
# A stopped container is repaired rather than replaced. Every run stops its container when it ends
# (backlog 221), and Docker Desktop restarting or the machine rebooting stops it too. Removing a
# good stopped container would throw away the warm schema this reuse exists to keep.
#
# Nothing here covers a container that dies during a run. That boundary is deliberate: recovering
# would mean rebuilding the databases the run had already migrated and restarting the tests that
# had already started. The run fails instead, the way it fails today when Docker dies, and the next
# run builds a fresh container through the path below.
function Test-AhkFlowTestSqlContainer {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory = $true)][string]$ContainerName,
        [Parameter(Mandatory = $true)][object]$State
    )

    # Nothing about ownership is decided here, and that is deliberate. This function answers whether
    # a container is healthy enough to use, and it runs for a throwaway '-Ephemeral' container too.
    # That container is built with no labels on purpose, so a missing label is normal here.
    # Assert-AhkFlowTestSqlOwnership owns the ownership question, and only the reusable path calls it.
    #
    # The image comes first. Restarting a container built from the wrong image fixes nothing.
    if ($State.Image -ne $script:AhkFlowTestSqlImage) {
        return "it was built from image '$($State.Image)' and this run expects '$script:AhkFlowTestSqlImage'"
    }

    # The two memory limits come next, for the same reason: restarting a container built without
    # them fixes nothing. Every container built before backlog 221 lacks both, so this check
    # replaces it once, on the first run after the change.
    $expectedMemoryBytes = [long]$script:AhkFlowTestSqlDockerMemoryLimitMiB * 1MB
    if ($State.MemoryBytes -ne $expectedMemoryBytes) {
        return "it has a Docker memory limit of $($State.MemoryBytes) bytes and this run expects $expectedMemoryBytes"
    }

    $expectedSqlServerLimit = [string]$script:AhkFlowTestSqlServerMemoryLimitMb
    if ($State.SqlServerMemoryLimitMb -ne $expectedSqlServerLimit) {
        return "it has MSSQL_MEMORY_LIMIT_MB '$($State.SqlServerMemoryLimitMb)' and this run expects '$expectedSqlServerLimit'"
    }

    # Scoped the same way Get-AhkFlowTestSqlContainerState scopes it: a failed 'docker start' is an
    # answer this function reports, not an error that ends the run.
    $PSNativeCommandUseErrorActionPreference = $false
    # Windows PowerShell 5.1 has no such variable. Under 'Stop' it turns each stderr line of a
    # redirected native command into a terminating error instead, so the preference below is
    # scoped here as well. The exit code then decides, on both hosts.
    $ErrorActionPreference = 'Continue'

    if (-not $State.Running) {
        $output = & docker start $ContainerName 2>&1
        if ($LASTEXITCODE -ne 0) {
            return "it was stopped and docker start failed: $($output -join [Environment]::NewLine)"
        }

        $State = Get-AhkFlowTestSqlContainerState -ContainerName $ContainerName
        if (-not $State -or -not $State.Running) {
            return 'it was stopped and did not come back up'
        }
    }

    if ([string]::IsNullOrWhiteSpace($State.HostPort)) {
        return 'it publishes no host port for 1433/tcp'
    }

    # 60 seconds. Every path through this function uses this same timeout, whether the container is
    # reused, restarted, or freshly built. A warm server answers at once. A server that just
    # restarted or was just built still has to come up. Either way, 60 seconds is enough. A
    # container that needs longer than this is one the run is better off replacing.
    try {
        Wait-AhkFlowTestSqlReady -ContainerName $ContainerName -Password $script:AhkFlowTestSqlPassword -TimeoutSeconds 60
    }
    catch {
        return "it did not answer a SELECT 1 query: $($_.Exception.Message)"
    }

    return $null
}

# Builds one container and returns its inspected state. An empty ComposeProject means a throwaway
# container: it carries no labels, nothing discovers it, and its caller removes it.
#
# The state comes back from here rather than from each call site. Every caller needs it straight
# afterwards, and "docker run said yes but the container is not there" is one failure this function
# owns instead of three call sites repeating it.
function New-AhkFlowTestSqlContainer {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory = $true)][string]$ContainerName,
        [string]$ComposeProject,
        [string]$RepositoryId
    )

    # Scoped to this function. Without it, PowerShell 7.4 raises its own error for a failed
    # 'docker run' while $ErrorActionPreference is Stop, and the message below — the one that names
    # the container and the image — never reaches the reader.
    $PSNativeCommandUseErrorActionPreference = $false
    # Windows PowerShell 5.1 has no such variable. Under 'Stop' it turns each stderr line of a
    # redirected native command into a terminating error instead, so the preference below is
    # scoped here as well. The exit code then decides, on both hosts. A first run on a machine
    # without the image makes 'docker run' write its pull progress to stderr and still exit 0.
    $ErrorActionPreference = 'Continue'

    $arguments = @('run', '--detach', '--name', $ContainerName)

    if (-not [string]::IsNullOrWhiteSpace($ComposeProject)) {
        $arguments += @(
            '--label',
            "$script:WorktreeTestSqlRoleLabel=$script:WorktreeTestSqlRoleValue",
            '--label',
            "$script:WorktreeTestSqlProjectLabel=$ComposeProject",
            '--label',
            "$script:WorktreeTestSqlRepositoryLabel=$RepositoryId"
        )
    }

    $arguments += @(
        '--env',
        'ACCEPT_EULA=Y',
        '--env',
        "MSSQL_SA_PASSWORD=$script:AhkFlowTestSqlPassword",
        '--env',
        'MSSQL_PID=Developer',
        '--env',
        "MSSQL_MEMORY_LIMIT_MB=$script:AhkFlowTestSqlServerMemoryLimitMb",
        '--memory',
        "$($script:AhkFlowTestSqlDockerMemoryLimitMiB)m",
        '--publish',
        '127.0.0.1::1433',
        $script:AhkFlowTestSqlImage
    )

    $output = & docker @arguments 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "docker run failed for test SQL container '$ContainerName' from image '$script:AhkFlowTestSqlImage': $($output -join [Environment]::NewLine)"
    }

    $state = Get-AhkFlowTestSqlContainerState -ContainerName $ContainerName
    if (-not $state) {
        throw "The test SQL container '$ContainerName' does not exist after docker run reported success."
    }

    return $state
}

function New-AhkFlowTestSqlResult {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory = $true)][object]$State,
        [Parameter(Mandatory = $true)][string]$ContainerName,
        [Parameter(Mandatory = $true)][bool]$Reused,
        [Parameter(Mandatory = $true)][System.Diagnostics.Stopwatch]$Stopwatch
    )

    if ([string]::IsNullOrWhiteSpace($State.HostPort)) {
        throw "Test SQL container '$ContainerName' publishes no host port for 1433/tcp."
    }

    [pscustomobject]@{
        ContainerName = $ContainerName
        # The full 64-character id. Two runs report the same id when they reused one container, and
        # a different one when the container was replaced, which is how the acceptance checks tell
        # reuse from a rebuild.
        ContainerId = $State.Id
        Reused = $Reused
        ConnectionString = "Server=127.0.0.1,$($State.HostPort);Database=master;User Id=sa;Password=$script:AhkFlowTestSqlPassword;TrustServerCertificate=True;MultipleActiveResultSets=true"
        ElapsedMilliseconds = [math]::Round($Stopwatch.Elapsed.TotalMilliseconds, 3)
        StartedAtUtc = [DateTimeOffset]::UtcNow
    }
}

# Which Reused test server a checkout owns: its Compose project, its container name and its clone.
# Start-AhkFlowTestSqlContainer and Stop-AhkFlowReusedTestServer both call this, so the stop names
# the container exactly the way the start does.
function Get-AhkFlowReusedTestServerIdentity {
    [CmdletBinding()]
    param([string]$RepoRoot)

    # An empty RepoRoot means the checkout this script lives in. Resolved once, so the project and
    # the clone always come from the same root.
    if ([string]::IsNullOrWhiteSpace($RepoRoot)) { $RepoRoot = Split-Path -Parent $PSScriptRoot }

    $composeProject = Get-AhkFlowTestSqlComposeProject -RepoRoot $RepoRoot

    [pscustomobject]@{
        ComposeProject = $composeProject
        ContainerName  = Get-WorktreeTestSqlContainerName -ComposeProject $composeProject
        RepositoryId   = Get-WorktreeRepositoryId -RepoRoot $RepoRoot
    }
}

function Start-AhkFlowTestSqlContainer {
    [CmdletBinding()]
    param(
        # Remove the container this checkout owns and build a new one. scripts/test-fast.ps1 passes
        # this for -FreshSql.
        [switch]$Fresh,

        # Build a throwaway container with a name nobody can find again, and never reuse one.
        # scripts/measure-tests.ps1 passes this: it takes no test-run lock, so it must not touch
        # the container the locked scripts share.
        [switch]$Ephemeral,

        # The checkout the container belongs to. Empty means the checkout this script lives in.
        [string]$RepoRoot
    )

    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
        throw 'docker command not found. Install/start Docker Desktop before running SQL-backed tests.'
    }

    $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()

    if ($Ephemeral) {
        $containerName = "ahkflow-testsql-$PID-$([Guid]::NewGuid().ToString('N').Substring(0, 8))"
        try {
            $state = New-AhkFlowTestSqlContainer -ContainerName $containerName
            $problem = Test-AhkFlowTestSqlContainer -ContainerName $containerName -State $state
            if ($problem) {
                throw "The throwaway test SQL container '$containerName' could not be verified: $problem"
            }
        }
        catch {
            Remove-AhkFlowTestSqlContainer -ContainerName $containerName
            throw
        }

        $state = Get-AhkFlowTestSqlContainerState -ContainerName $containerName
        $stopwatch.Stop()
        return (New-AhkFlowTestSqlResult -State $state -ContainerName $containerName -Reused $false -Stopwatch $stopwatch)
    }

    $identity = Get-AhkFlowReusedTestServerIdentity -RepoRoot $RepoRoot
    $composeProject = $identity.ComposeProject
    $containerName = $identity.ContainerName
    $repositoryId = $identity.RepositoryId

    # -Fresh must leave a new container behind or stop the run. Two things would break that if the
    # removal happened first and unchecked. A container carrying this name that this script did not
    # build would be force-removed on the strength of its name alone. And a removal that failed
    # would fall through to the reuse path below, which would verify the old container, find it
    # healthy, and report Reused=True from a run that asked for a fresh server.
    #
    # -ExpectedProject as well as the assert above, for the reason the sweep passes it: the inspect
    # and the removal are two moments, and the name can change hands in between. The assert reads
    # one inspect; the guard re-reads the labels inside the removal itself. One rule with no
    # exceptions, and the rule this file states: nothing is removed by name alone.
    if ($Fresh) {
        $state = Get-AhkFlowTestSqlContainerState -ContainerName $containerName
        if ($state) {
            Assert-AhkFlowTestSqlOwnership -ContainerName $containerName -State $state -ComposeProject $composeProject -RepositoryId $repositoryId
            $removal = Remove-WorktreeTestSqlContainer -Name $containerName -ExpectedProject $composeProject -ExpectedRepository $repositoryId
            if (-not $removal.Removed) {
                throw "A fresh test SQL container was asked for, and the existing container '$containerName' could not be removed: $($removal.Error). Remove it by hand, then run again."
            }
        }
    }

    # Find or build the container, then verify it once. Building is not a repair: a run that starts
    # from nothing still gets the one replacement below. The old loop spent an attempt on the build
    # and then reported "failed verification twice, the second time after it was replaced" about a
    # container it had created once and never replaced.
    $state = Get-AhkFlowTestSqlContainerState -ContainerName $containerName
    if ($state) {
        Assert-AhkFlowTestSqlOwnership -ContainerName $containerName -State $state -ComposeProject $composeProject -RepositoryId $repositoryId
        $reused = $true
    }
    else {
        $state = New-AhkFlowTestSqlContainer -ContainerName $containerName -ComposeProject $composeProject -RepositoryId $repositoryId
        $reused = $false
    }

    # One replacement, and only one. A verify-and-replace loop against a genuinely broken Docker
    # would spin instead of failing, so the second failure throws with the reason and the name.
    $problem = Test-AhkFlowTestSqlContainer -ContainerName $containerName -State $state
    if ($problem) {
        Write-Verbose "Replacing test SQL container '$containerName': $problem"

        # Guarded for the same reason as the -Fresh removal above. The container was inspected
        # before it was verified, and the removal is a later moment than either.
        $removal = Remove-WorktreeTestSqlContainer -Name $containerName -ExpectedProject $composeProject -ExpectedRepository $repositoryId
        if (-not $removal.Removed) {
            throw "The test SQL container '$containerName' failed verification ($problem) and could not be removed: $($removal.Error). Remove it by hand, then run again."
        }

        $reused = $false
        $state = New-AhkFlowTestSqlContainer -ContainerName $containerName -ComposeProject $composeProject -RepositoryId $repositoryId

        $problem = Test-AhkFlowTestSqlContainer -ContainerName $containerName -State $state
        if ($problem) {
            throw "The test SQL container '$containerName' failed verification after it was replaced with a new one: $problem"
        }
    }

    # Inspected again, and not carried over from above. The container publishes an ephemeral host
    # port, and Docker allocates a new one every time the container starts, so a container the
    # verification restarted answers on a different port from the one the earlier inspect reported.
    $state = Get-AhkFlowTestSqlContainerState -ContainerName $containerName
    if (-not $state) {
        throw "The test SQL container '$containerName' does not exist after the script tried to build it."
    }

    $stopwatch.Stop()
    return (New-AhkFlowTestSqlResult -State $state -ContainerName $containerName -Reused $reused -Stopwatch $stopwatch)
}

function Wait-AhkFlowTestSqlReady {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory = $true)]
        [string]$ContainerName,

        [Parameter(Mandatory = $true)]
        [string]$Password,

        [int]$TimeoutSeconds = 60
    )

    # A failing query is what this loop is built to expect: SQL Server takes seconds to accept
    # connections, and every poll before it does exits non-zero. PowerShell 7.4 turns that into a
    # terminating error while $ErrorActionPreference is Stop and
    # $PSNativeCommandUseErrorActionPreference is true, so the first poll would throw and the
    # timeout would never be reached. Setting the preference here creates a copy scoped to this
    # function, so the caller's value is untouched when it returns.
    #
    # Test-AhkFlowTestSqlContainer catches whatever escapes this function and calls the container
    # unverifiable, so without this line a healthy container that needed three seconds to boot
    # would be replaced instead of waited for.
    $PSNativeCommandUseErrorActionPreference = $false
    # Windows PowerShell 5.1 has no such variable. Under 'Stop' it turns each stderr line of a
    # redirected native command into a terminating error instead, so the preference below is
    # scoped here as well. The exit code then decides, on both hosts.
    $ErrorActionPreference = 'Continue'

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $lastOutput = ''
    $sqlcmdPaths = @('/opt/mssql-tools18/bin/sqlcmd', '/opt/mssql-tools/bin/sqlcmd')

    while ((Get-Date) -lt $deadline) {
        foreach ($sqlcmdPath in $sqlcmdPaths) {
            $sqlcmdOutput = & docker exec $ContainerName $sqlcmdPath -S localhost -U sa -P $Password -Q 'SELECT 1' -C -b 2>&1
            if ($LASTEXITCODE -eq 0) {
                return
            }

            if ($sqlcmdOutput) {
                $lastOutput = $sqlcmdOutput -join [Environment]::NewLine
            }
        }

        Start-Sleep -Seconds 1
    }

    $logs = & docker logs --tail 80 $ContainerName 2>&1
    throw "Shared SQL test container '$ContainerName' did not become ready within $TimeoutSeconds seconds. Last sqlcmd output: $lastOutput$([Environment]::NewLine)Docker logs:$([Environment]::NewLine)$($logs -join [Environment]::NewLine)"
}

# Stops the Reused test server of one checkout, so it gives its memory back between runs. The
# container stays, with its warm schema, and the next run starts it again.
#
# scripts/test-fast.ps1, scripts/run-coverage.ps1 and scripts/measure-test-modes.ps1 call this in
# their finally blocks, before they release their Lanes and the test-run lock. So it never throws:
# a failure only warns, and the run keeps its own result.
#
# Nothing is stopped by name alone. The function runs the full ownership check and stops the
# container by the ID it inspected. A missing or stopped container has no memory to free, so the
# function then does nothing and prints nothing. Any other inspect failure, such as a Docker daemon
# that does not answer, proves nothing about the server, so it warns.
function Stop-AhkFlowReusedTestServer {
    [CmdletBinding()]
    param([string]$RepoRoot)

    # The two preferences every docker function in this file scopes, for the same reasons. The
    # third one is for the caller: a run started with -WarningAction Stop would otherwise turn the
    # warning below into a throw.
    $PSNativeCommandUseErrorActionPreference = $false
    $ErrorActionPreference = 'Continue'
    $WarningPreference = 'Continue'

    $containerName = ''
    try {
        if (-not (Get-Command docker -ErrorAction SilentlyContinue)) { return }

        $identity = Get-AhkFlowReusedTestServerIdentity -RepoRoot $RepoRoot
        $containerName = $identity.ContainerName

        $state = Get-AhkFlowTestSqlContainerState -ContainerName $containerName -ThrowOnDockerError
        if (-not $state -or -not $state.Running) { return }

        Assert-AhkFlowTestSqlOwnership -ContainerName $containerName -State $state -ComposeProject $identity.ComposeProject -RepositoryId $identity.RepositoryId

        $output = & docker stop $state.Id 2>&1
        if ($LASTEXITCODE -ne 0) {
            throw "docker stop failed: $($output -join [Environment]::NewLine)"
        }
    }
    catch {
        $subject = if ($containerName) { "The test SQL server '$containerName'" } else { 'The test SQL server' }
        Write-Warning "$subject was not stopped, so it may still hold its memory: $($_.Exception.Message)"
    }
}

# Removes one container by name. A throwaway container carries no ownership labels, so a caller
# that owns one passes no -ExpectedProject, and the removal runs on the name alone.
#
# scripts/measure-tests.ps1 calls this. It removes the throwaway container it built with
# -Ephemeral. This file calls it too, inside Start-AhkFlowTestSqlContainer, to remove an ephemeral
# container that failed its own verification. It removes only throwaway containers.
#
# scripts/test-fast.ps1, scripts/run-coverage.ps1 and scripts/measure-test-modes.ps1 never call
# this function. They share one Reused test server between runs, and they call
# Stop-AhkFlowReusedTestServer instead, which stops it and keeps it.
#
# -ExpectedProject stays optional, so a future caller can ask for that check without breaking one
# that does not.
function Remove-AhkFlowTestSqlContainer {
    [CmdletBinding()]
    param(
        [string]$ContainerName,
        [string]$ExpectedProject
    )

    if ([string]::IsNullOrWhiteSpace($ContainerName)) { return }

    $removeArgs = @{ Name = $ContainerName }
    if ($PSBoundParameters.ContainsKey('ExpectedProject')) {
        $removeArgs['ExpectedProject'] = $ExpectedProject
    }

    $result = Remove-WorktreeTestSqlContainer @removeArgs
    if (-not $result.Removed -and $result.Error) {
        Write-Warning "Failed to remove test SQL container '$ContainerName': $($result.Error)"
    }
}
