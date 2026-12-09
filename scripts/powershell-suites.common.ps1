#Requires -Version 7.0
# The suite inventory. Backlog 126.
#
# tests/powershell-suites.json is the one record of which PowerShell suites exist, which CI jobs
# run each of them, whether a suite may share the machine with another, and how long it took when
# somebody last measured it. The runner reads that file before it starts anything.
#
# Dot-source it from a runner:  . "$PSScriptRoot\powershell-suites.common.ps1"
#
# Five functions:
#   Read-SuiteManifest   read and validate the manifest against the files on disk
#   Select-SuiteEntry    turn the inventory plus an optional pattern into the run's selection
#   Get-SuiteSchedule    order the selection longest-first, using local history over the baseline
#   Get-SuiteShard       keep one Suite shard of the selection (backlog 223)
#   Resolve-SuiteShardArgument   read the -Shard and -ShardCount arguments
#
# This file targets 7.0 because run-powershell-suites.ps1 does. It does not call Set-StrictMode:
# that call leaks from a dot-sourced file into the caller's scope, and the runner sets it itself.

$script:KnownJob = @('invariants', 'suites', 'codex-parity')
$script:KnownExecution = @('parallel', 'exclusive')

# Backlog 127. Every entry records the platforms a real run has passed it on, and the runner drops
# a suite whose platform does not include the one it is running on. The field is a rule, not a note:
# CodexSkillsHashParity is Linux-only because the bash script it compares against refuses under
# Windows Git Bash, and a field the runner ignored would let a future edit run it there anyway.
$script:KnownPlatform = @('windows', 'linux')

function Read-SuiteManifest {
    <#
      Returns one object per manifest entry, or throws. Every check runs before the caller starts
      a child process, because a manifest we cannot trust means we cannot trust the coverage.
    #>
    param(
        [Parameter(Mandatory)][string] $Path,
        [Parameter(Mandatory)][AllowEmptyCollection()][string[]] $DiscoveredName
    )

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "Suite manifest not found: $Path. Every suite folder needs a powershell-suites.json beside its suites."
    }

    $raw = Get-Content -LiteralPath $Path -Raw
    try {
        $parsed = $raw | ConvertFrom-Json
    } catch {
        throw "Suite manifest is not valid JSON: $Path. $($_.Exception.Message)"
    }

    if ($parsed -isnot [System.Management.Automation.PSCustomObject] -or
        $null -eq $parsed.PSObject.Properties['suites']) {
        throw "Suite manifest has no 'suites' array: $Path"
    }

    $entries = [System.Collections.Generic.List[object]]::new()
    $seen = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)

    foreach ($item in @($parsed.suites)) {
        foreach ($field in @('name', 'jobs', 'execution', 'platform')) {
            if ($null -eq $item.PSObject.Properties[$field]) {
                throw "Suite manifest entry has no '$field': $Path"
            }
        }

        $name = [string] $item.name
        if ([string]::IsNullOrWhiteSpace($name)) {
            throw "Suite manifest holds an entry with an empty name: $Path"
        }
        if (-not $seen.Add($name)) {
            throw "Suite manifest names '$name' more than once: $Path"
        }

        $jobs = @($item.jobs | ForEach-Object { [string] $_ })
        if ($jobs.Count -eq 0) {
            throw "Suite '$name' has an empty jobs array: $Path"
        }
        foreach ($job in $jobs) {
            if ($script:KnownJob -notcontains $job) {
                throw "Suite '$name' names an unknown job '$job'. Known jobs: $($script:KnownJob -join ', '). File: $Path"
            }
        }

        # Read the raw property before coercing it. The jobs check above coerces instead, so
        # "jobs": "suites" passes there as a one-element array. Backlog 127 requires platform to be
        # a JSON array, so the type of the parsed value is itself part of the contract:
        # ConvertFrom-Json returns [object[]] for an array and [string] for a scalar.
        $rawPlatform = $item.platform
        if ($rawPlatform -is [string]) {
            throw "Suite '$name' has a platform that is not an array. Write it as [`"$($rawPlatform)`"], with the brackets. File: $Path"
        }

        $platform = @($rawPlatform | ForEach-Object { [string] $_ })
        if ($platform.Count -eq 0) {
            throw "Suite '$name' has an empty platform array: $Path"
        }
        foreach ($value in $platform) {
            # -cnotcontains, not -notcontains. The plain operator ignores letter case, so 'LINUX'
            # would pass and be stored, and the manifest would hold a spelling the contract does not
            # name. The two values are exact.
            if ($script:KnownPlatform -cnotcontains $value) {
                throw "Suite '$name' names an unknown platform '$value'. Known platforms: $($script:KnownPlatform -join ', '). File: $Path"
            }
        }

        $execution = [string] $item.execution
        if ($script:KnownExecution -notcontains $execution) {
            throw "Suite '$name' names an unknown execution '$execution'. Known values: $($script:KnownExecution -join ', '). File: $Path"
        }

        $reason = if ($null -ne $item.PSObject.Properties['reason']) { [string] $item.reason } else { $null }
        if ($execution -eq 'exclusive' -and [string]::IsNullOrWhiteSpace($reason)) {
            throw "Suite '$name' is exclusive, so it needs a non-empty reason saying what it cannot share: $Path"
        }

        $baseline = $null
        if ($null -ne $item.PSObject.Properties['baselineSeconds'] -and $null -ne $item.baselineSeconds) {
            $number = 0.0
            $parsedOk = [double]::TryParse(
                [string] $item.baselineSeconds,
                [System.Globalization.NumberStyles]::Float,
                [System.Globalization.CultureInfo]::InvariantCulture,
                [ref] $number)

            # TryParse accepts 'NaN' and 'Infinity', and either one breaks the schedule quietly.
            # A duration must be a real, positive number of seconds or absent.
            if (-not $parsedOk -or [double]::IsNaN($number) -or [double]::IsInfinity($number) -or $number -le 0.0) {
                throw "Suite '$name' has an unusable baselineSeconds '$($item.baselineSeconds)'. Use a number above zero, or null. File: $Path"
            }
            $baseline = $number
        }

        # Backlog 188. Whether the runner may reuse this Suite's last passing result. An absent
        # field is $null and never eligible, so a Suite opts in only by saying so.
        $reuse = $null
        if ($null -ne $item.PSObject.Properties['reuse']) {
            $rawReuse = $item.reuse
            if ($rawReuse -isnot [System.Management.Automation.PSCustomObject]) {
                throw "Suite '$name' has a reuse field that is not an object. File: $Path"
            }

            # The JSON type is the contract: "true" or 1 would read as true after a cast.
            $eligible = if ($null -ne $rawReuse.PSObject.Properties['eligible']) { $rawReuse.eligible } else { $null }
            if ($eligible -isnot [bool]) {
                throw "Suite '$name' has a reuse.eligible value that is not true or false: '$eligible'. File: $Path"
            }

            $reuseReason = if ($null -ne $rawReuse.PSObject.Properties['reason']) { [string] $rawReuse.reason } else { $null }
            if (-not $eligible -and [string]::IsNullOrWhiteSpace($reuseReason)) {
                throw "Suite '$name' is not eligible for reuse, so it needs a non-empty reuse.reason saying why. File: $Path"
            }

            $extraInputs = @()
            if ($null -ne $rawReuse.PSObject.Properties['extraInputs'] -and $null -ne $rawReuse.extraInputs) {
                $extraInputs = @($rawReuse.extraInputs | ForEach-Object { [string] $_ })
            }
            foreach ($extra in $extraInputs) {
                # A missing file is not an error here: the evidence library reads it as unresolved.
                if ([string]::IsNullOrWhiteSpace($extra) -or $extra.Contains('\') -or $extra.StartsWith('/') -or
                    $extra -match '^[A-Za-z]:' -or @($extra -split '/') -contains '..') {
                    throw "Suite '$name' has a reuse extra input '$extra'. Use a relative path with forward slashes and no '..' segment. File: $Path"
                }
            }

            $reuse = [pscustomobject]@{
                Eligible    = [bool] $eligible
                ExtraInputs = [string[]] $extraInputs
                Reason      = $reuseReason
            }
        }

        $entries.Add([pscustomobject]@{
                Name            = $name
                Jobs            = $jobs
                Platform        = $platform
                Execution       = $execution
                Reason          = $reason
                BaselineSeconds = $baseline
                Reuse           = $reuse
            })
    }

    # One-to-one against the folder, in both directions. A suite missing from the manifest would
    # silently stop running; an entry with no file is a rename nobody finished.
    $discovered = [System.Collections.Generic.HashSet[string]]::new(
        [string[]] $DiscoveredName, [System.StringComparer]::OrdinalIgnoreCase)

    $missing = @($DiscoveredName | Where-Object { -not $seen.Contains($_) } | Sort-Object)
    if ($missing.Count -gt 0) {
        throw "These suite files are missing from $Path`: $($missing -join ', ')"
    }

    $stale = @($entries | Where-Object { -not $discovered.Contains($_.Name) } | ForEach-Object { $_.Name } | Sort-Object)
    if ($stale.Count -gt 0) {
        throw "These manifest entries name no suite file: $($stale -join ', '). File: $Path"
    }

    return $entries.ToArray()
}

# The platform this process is running on, as the manifest spells it. Backlog 127.
# $IsWindows and $IsLinux are automatic variables in PowerShell 7 on every platform, so no
# version check is needed. macOS throws rather than selecting nothing: a run with nothing to
# run must not look green, and a silent empty selection is exactly that.
function Get-CurrentSuitePlatform {
    if ($IsWindows) { return 'windows' }
    if ($IsLinux) { return 'linux' }
    throw "This platform is not one the suite manifest knows. Known platforms: $($script:KnownPlatform -join ', ')."
}

function Select-SuiteEntry {
    <#
      The suites this run covers: the ones this job runs, less the ones this platform does not.
      With no pattern that is every suite in the job, which is what the runner has always done
      when given no arguments.

      -Platform exists so a test can ask for the other platform without running there. Leave it
      out and the run uses the platform it is on.
    #>
    param(
        [Parameter(Mandatory)][AllowEmptyCollection()][object[]] $Entry,
        [string[]] $Pattern,
        [string] $Job = 'suites',
        [string] $Platform
    )

    if ($script:KnownJob -notcontains $Job) {
        throw "-Job '$Job' is not a known job. Known jobs: $($script:KnownJob -join ', ')."
    }

    if ([string]::IsNullOrWhiteSpace($Platform)) {
        $Platform = Get-CurrentSuitePlatform
    } elseif ($script:KnownPlatform -cnotcontains $Platform) {
        throw "-Platform '$Platform' is not a known platform. Known platforms: $($script:KnownPlatform -join ', ')."
    }

    $inJob = @($Entry | Where-Object { $_.Jobs -contains $Job })
    $runnable = @($inJob | Where-Object { $_.Platform -contains $Platform })

    # Test for $null, never for truthiness. PowerShell reads a one-element array as its element,
    # so '-not @('''')' is true, and a blank wildcard would then select the whole job.
    if ($null -eq $Pattern -or $Pattern.Count -eq 0) {
        if ($inJob.Count -eq 0) {
            throw "No suite belongs to the $Job job. A run with nothing to run must not look green."
        }
        # Say which of the two emptied the selection. "No suite belongs to this job" and "every
        # suite in it is for the other platform" need different fixes.
        if ($runnable.Count -eq 0) {
            throw "Every suite in the $Job job is for another platform, so none runs on $Platform`: $(($inJob.Name | Sort-Object) -join ', '). A run with nothing to run must not look green."
        }
        return ($runnable | Sort-Object Name)
    }

    $selected = [System.Collections.Generic.List[object]]::new()
    $chosen = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)

    foreach ($wildcard in $Pattern) {
        # A caller who hands -Suite an unset variable lands here with a blank value. They asked for
        # a subset, so a value that names nothing is a mistake, not a request for every suite.
        if ([string]::IsNullOrWhiteSpace($wildcard)) {
            throw "-Suite was given a blank value. Leave -Suite out to run every suite in the $Job job."
        }

        $matched = @($runnable | Where-Object { $_.Name -like $wildcard })
        if ($matched.Count -eq 0) {
            # Say which kind of miss it was. Three misses need three different fixes: a name that
            # exists but this platform does not run, a name that exists outside the job, and a
            # name nothing matches at all. A suite silently skipped is the failure this
            # repository has already paid for once.
            $wrongPlatform = @($inJob | Where-Object { $_.Name -like $wildcard })
            if ($wrongPlatform.Count -gt 0) {
                throw "-Suite '$wildcard' matches only suites this platform does not run. Not on $Platform`: $($wrongPlatform.Name -join ', ')"
            }
            $elsewhere = @($Entry | Where-Object { $_.Name -like $wildcard })
            if ($elsewhere.Count -gt 0) {
                throw "-Suite '$wildcard' matches only suites outside the $Job job: $($elsewhere.Name -join ', ')"
            }
            throw "-Suite '$wildcard' matched no suite."
        }

        foreach ($item in $matched) {
            if ($chosen.Add($item.Name)) { $selected.Add($item) }
        }
    }

    if ($selected.Count -eq 0) {
        throw 'The selection ran no suites. A run with nothing to run must not look green.'
    }

    return ($selected | Sort-Object Name)
}

# Runs one suite as its own child process and returns what happened. A child that cannot start is
# that suite's failure, not the run's, so every other suite still runs. This lives in the module
# rather than in the runner for one reason: `Every selected suite runs, including after another
# fails or cannot start` is an acceptance criterion, and the only way to make the host fail to
# start is to hand this function a host path that does not exist. A test can do that to a function
# in a dot-sourced module. It cannot do it to a function inside a script that runs on dot-source.
function Invoke-SuiteChild {
    param([string] $Path, [string] $Name, [string] $HostExe)

    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    try {
        $output = & $HostExe -NoProfile -File $Path 2>&1 | Out-String
        $exitCode = $LASTEXITCODE
    } catch {
        # The host itself could not start. PowerShell throws CommandNotFoundException before any
        # child process exists, so there is no exit code to read.
        $output = "Could not start the suite: $($_.Exception.Message)"
        $exitCode = 1
    }
    $watch.Stop()

    return [pscustomobject]@{
        Name     = $Name
        ExitCode = $exitCode
        Seconds  = $watch.Elapsed.TotalSeconds
        Output   = $output
    }
}

function Get-SuiteSchedule {
    <#
      The selection, ordered longest first, each entry carrying an EffectiveSeconds member.

      A suite with no duration at all sorts first. Starting it last would risk it being the only
      thing still running at the end, which is the one shape a parallel run must avoid.
    #>
    param(
        [Parameter(Mandatory)][AllowEmptyCollection()][object[]] $Entry,
        [hashtable] $History
    )

    if ($null -eq $History) { $History = @{} }

    $withDuration = foreach ($item in $Entry) {
        $seconds = $null

        # Local history wins. It measured this machine; the committed baseline measured another.
        if ($History.ContainsKey($item.Name)) {
            $candidate = [double] $History[$item.Name]
            if (-not [double]::IsNaN($candidate) -and -not [double]::IsInfinity($candidate) -and $candidate -gt 0.0) {
                $seconds = $candidate
            }
        }

        if ($null -eq $seconds) { $seconds = $item.BaselineSeconds }
        $effective = if ($null -eq $seconds) { [double]::PositiveInfinity } else { [double] $seconds }

        $copy = $item.PSObject.Copy()
        Add-Member -InputObject $copy -NotePropertyName 'EffectiveSeconds' -NotePropertyValue $effective -Force
        $copy
    }

    # Name is the tie-breaker, so two runs on one machine schedule the same way.
    return @($withDuration | Sort-Object -Property @{ Expression = 'EffectiveSeconds'; Descending = $true }, @{ Expression = 'Name'; Descending = $false })
}

function Get-SuiteShard {
    <#
      The entries of one Suite shard of a selection, sorted by name.

      Backlog 223. CI runs the 'suites' job on several machines, and each one keeps one Suite
      shard. So every machine must get the same split. This function reads only the committed
      baselines, never the local timing history that Get-SuiteSchedule reads.

      The rule: take the Suites longest first, then by name. Give each one to the Suite shard with
      the least baseline so far. A tie goes to the lower shard number. A Suite with no baseline
      counts as the largest baseline in the selection. With no baseline at all, each Suite counts
      as 1, so the Suites spread by count.
    #>
    param(
        [Parameter(Mandatory)][AllowEmptyCollection()][object[]] $Entry,
        [Parameter(Mandatory)][int] $Shard,
        [Parameter(Mandatory)][int] $ShardCount
    )

    $known = @($Entry | Where-Object { $null -ne $_.BaselineSeconds } | ForEach-Object { [double] $_.BaselineSeconds })
    $unknownWeight = if ($known.Count -gt 0) { ($known | Measure-Object -Maximum).Maximum } else { 1.0 }

    $weighted = foreach ($item in $Entry) {
        $weight = if ($null -eq $item.BaselineSeconds) { $unknownWeight } else { [double] $item.BaselineSeconds }
        [pscustomobject]@{ Entry = $item; Name = $item.Name; Weight = $weight }
    }

    $load = [double[]]::new($ShardCount)
    $kept = [System.Collections.Generic.List[object]]::new()
    foreach ($item in @($weighted | Sort-Object -Property @{ Expression = 'Weight'; Descending = $true }, @{ Expression = 'Name'; Descending = $false })) {
        $target = 0
        for ($index = 1; $index -lt $ShardCount; $index++) {
            # Strictly less, so a tie stays with the lower shard number.
            if ($load[$index] -lt $load[$target]) { $target = $index }
        }
        $load[$target] += $item.Weight
        if ($target -eq $Shard - 1) { $kept.Add($item.Entry) }
    }

    return @($kept | Sort-Object Name)
}

function Resolve-SuiteShardArgument {
    <#
      Backlog 223. What -Shard and -ShardCount ask for. The runner binds both as text, for the
      reason it binds -MaxParallel as text: an [int] parameter would round '1.5' to 2.

      Shard and Count are 0 when neither argument was given, and the run then keeps the whole
      selection. Error holds the message for a value the run must refuse.
    #>
    param(
        [AllowEmptyString()][string] $Shard = '',
        [AllowEmptyString()][string] $ShardCount = '',
        [switch] $ShardGiven,
        [switch] $ShardCountGiven
    )

    $result = [pscustomobject]@{ Shard = 0; Count = 0; Error = $null }
    if (-not $ShardGiven -and -not $ShardCountGiven) { return $result }

    if (-not ($ShardGiven -and $ShardCountGiven)) {
        $result.Error = '-Shard and -ShardCount work only together. Give both, or leave both out.'
        return $result
    }

    $count = 0
    if (-not [int]::TryParse($ShardCount.Trim(), [ref] $count) -or $count -lt 1) {
        $result.Error = "-ShardCount must be a whole number of at least one. Got: '$ShardCount'"
        return $result
    }

    $number = 0
    if (-not [int]::TryParse($Shard.Trim(), [ref] $number) -or $number -lt 1 -or $number -gt $count) {
        $result.Error = "-Shard must be a whole number from 1 to $count. Got: '$Shard'"
        return $result
    }

    $result.Shard = $number
    $result.Count = $count
    return $result
}

. (Join-Path $PSScriptRoot 'suite-worker-count.common.ps1')
