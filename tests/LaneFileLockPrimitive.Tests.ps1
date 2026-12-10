#Requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('', 'holder', 'contender')][string] $ChildAction = '',
    [string[]] $LockPath = @(),
    [string] $LockPath2 = '',
    [string] $HostLabel = '',
    [switch] $SkipRunspace,
    [switch] $SkipWindowsPowerShellChild,
    [string] $TracePath = '',
    [switch] $HolderGate,
    [ValidateSet('', 'reader-fault', 'removal-fault')][string] $StallProbe = '',
    [string] $FixtureRoot = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (-not [string]::IsNullOrWhiteSpace($LockPath2)) { $LockPath += $LockPath2 }

# Backlog 224. The holder stamps each step into the trace file that its parent named. A parent that
# waits in vain then reads which step the holder reached. Only .NET calls: a cmdlet can load a
# module first, and that would hide the step the stamp exists to time. FileShare.ReadWrite lets the
# parent read while the holder appends.
function Write-HolderStep([string] $Step) {
    if ([string]::IsNullOrEmpty($TracePath)) { return }
    # The trace is a diagnostic. A failed write goes to stderr and never ends the holder.
    try {
        $bytes = [System.Text.Encoding]::UTF8.GetBytes($Step + '|' + [DateTime]::UtcNow.ToString('o') + [Environment]::NewLine)
        $stream = [System.IO.FileStream]::new($TracePath, [System.IO.FileMode]::Append,
            [System.IO.FileAccess]::Write, [System.IO.FileShare]::ReadWrite)
        try { $stream.Write($bytes, 0, $bytes.Length) } finally { $stream.Dispose() }
    } catch {
        [Console]::Error.WriteLine('TRACE-WRITE-FAILED|' + $Step + '|' + ($_.Exception.Message -replace '\r?\n', ' '))
    }
}
if ($ChildAction -eq 'holder') {
    Write-HolderStep 'started'
    if ($HolderGate) {
        # Only the stall cases set the gate. The holder waits for one input line before it opens
        # its files, so the parent decides when it may go on. The case reads this stderr line back.
        [Console]::Error.WriteLine('HOLDER-GATE|waiting')
        [Console]::Error.Flush()
        [void] [Console]::In.ReadLine()
    }
}

function Open-NativeExclusiveFile([string] $Path) {
    [System.IO.File]::Open($Path, [System.IO.FileMode]::OpenOrCreate,
        [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
}

function Get-ActualException([System.Exception] $Exception) {
    # PowerShell wraps static method failures. Stop at the exception returned by the native file
    # API: UnauthorizedAccessException can itself carry a lower-level IOException on Linux.
    while ($Exception.GetType().Namespace -eq 'System.Management.Automation' -and
        $null -ne $Exception.InnerException) {
        $Exception = $Exception.InnerException
    }
    $Exception
}

function Format-HResult([int] $Value) {
    $bits = [System.BitConverter]::ToUInt32([System.BitConverter]::GetBytes([int32] $Value), 0)
    '0x{0:X8}' -f $bits
}

function Get-OpenResult([string] $Case, [string] $Path) {
    $stream = $null
    try {
        $stream = Open-NativeExclusiveFile $Path
        [pscustomobject]@{ Case = $Case; Opened = $true; Type = ''; HResult = 0; Hex = '0x00000000' }
    } catch {
        $actual = Get-ActualException $_.Exception
        [pscustomobject]@{
            Case = $Case; Opened = $false; Type = $actual.GetType().FullName
            HResult = [int] $actual.HResult; Hex = Format-HResult $actual.HResult
        }
    } finally {
        if ($null -ne $stream) { $stream.Dispose() }
    }
}

function Write-Evidence($Result) {
    Write-Output ('EVIDENCE|{0}|{1}|{2}|{3}' -f $Result.Case, $Result.Type, $Result.HResult, $Result.Hex)
}

# The child modes call the native API above directly. Holder streams stay rooted in this list.
if ($ChildAction -eq 'holder') {
    $held = New-Object System.Collections.Generic.List[System.IO.FileStream]
    try {
        foreach ($path in $LockPath) { $held.Add((Open-NativeExclusiveFile $path)) }
        Write-HolderStep 'files-opened'
        [Console]::Out.WriteLine("READY|$($LockPath.Count)")
        [Console]::Out.Flush()
        Write-HolderStep 'ready-written'
        while ($true) {
            $command = [Console]::In.ReadLine()
            if ($null -eq $command -or $command -eq 'RELEASE') { break }
        }
    } finally {
        foreach ($stream in $held) { $stream.Dispose() }
    }
    exit 0
}
if ($ChildAction -eq 'contender') {
    for ($i = 0; $i -lt $LockPath.Count; $i++) {
        Write-Evidence (Get-OpenResult "child-contention-$i" $LockPath[$i])
    }
    exit 0
}

$script:Failures = New-Object System.Collections.Generic.List[string]
$script:Children = New-Object System.Collections.Generic.List[object]
$script:SuitePath = $MyInvocation.MyCommand.Path
$script:HostExe = [System.Diagnostics.Process]::GetCurrentProcess().MainModule.FileName

function Assert-True([bool] $Condition, [string] $Message) {
    if (-not $Condition) { throw $Message }
}
function Assert-Equal($Expected, $Actual, [string] $Message) {
    if ([string] $Expected -cne [string] $Actual) {
        throw "$Message (expected '$Expected', got '$Actual')"
    }
}
function Invoke-Case([string] $Name, [scriptblock] $Body) {
    try {
        & $Body
        Write-Host "  PASS  $Name" -ForegroundColor Green
    } catch {
        $script:Failures.Add("$Name :: $($_.Exception.Message)")
        Write-Host "  FAIL  $Name" -ForegroundColor Red
        Write-Host "        $($_.Exception.Message)" -ForegroundColor DarkRed
    }
}
function Quote-Argument([string] $Value) {
    '"' + $Value.Replace('"', '\"') + '"'
}

# Process output is drained as it arrives. This prevents a child from blocking on a full pipe.
function Start-Child([string] $Executable = $script:HostExe, [string[]] $Argument, [switch] $RedirectInput) {
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName = $Executable
    $info.Arguments = (($Argument | ForEach-Object { Quote-Argument $_ }) -join ' ')
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.RedirectStandardInput = [bool] $RedirectInput
    $process = New-Object System.Diagnostics.Process
    $process.StartInfo = $info
    if (-not $process.Start()) { throw "Failed to start $Executable" }
    # Begin both drains before waiting. A holder's first line is its acquisition gate.
    $readyTask = if ($RedirectInput) { $process.StandardOutput.ReadLineAsync() } else { $null }
    $stdoutTask = if ($RedirectInput) {
        [System.Threading.Tasks.Task[string]]::FromResult('')
    } else {
        $process.StandardOutput.ReadToEndAsync()
    }
    $stderrTask = $process.StandardError.ReadToEndAsync()
    $child = [pscustomobject]@{
        Process = $process; ReadyTask = $readyTask; StdoutTask = $stdoutTask; StderrTask = $stderrTask
    }
    $script:Children.Add($child)
    $child
}
function Get-Stdout($Child) {
    $prefix = if ($null -ne $Child.ReadyTask -and $Child.ReadyTask.IsCompleted) { $Child.ReadyTask.Result + [Environment]::NewLine } else { '' }
    $suffix = if ($Child.StdoutTask.IsCompleted) { $Child.StdoutTask.Result } else { '' }
    $prefix + $suffix
}
function Get-Stderr($Child) {
    if ($Child.StderrTask.IsCompleted) { return $Child.StderrTask.Result }
    ''
}
function Wait-Exit($Child, [int] $Milliseconds = 10000) {
    if (-not $Child.Process.WaitForExit($Milliseconds)) {
        throw "Child $($Child.Process.Id) timed out. stdout: $(Get-Stdout $Child) stderr: $(Get-Stderr $Child)"
    }
    [void] $Child.StdoutTask.GetAwaiter().GetResult()
    [void] $Child.StderrTask.GetAwaiter().GetResult()
    $Child.Process.ExitCode
}
# Sends the kill. Returns $false when the process turned out to be gone already, and $true when the
# call went through. A process can exit by itself just before the call. Pwsh 7 then returns quietly,
# so $true proves that a kill was sent, and never that the kill ended the process.
function Send-Kill([System.Diagnostics.Process] $Process) {
    if ($PSVersionTable.PSEdition -eq 'Core') {
        try { $Process.Kill($true) } catch {
            if ((Get-ActualException $_.Exception) -is [System.InvalidOperationException]) { return $false }
            throw
        }
    } elseif ([System.IO.Path]::DirectorySeparatorChar -eq '\') {
        # Under Stop, Windows PowerShell 5.1 turns taskkill's stderr into an error, so relax it here.
        # Exit code 128 means "process not found": it was gone before the call.
        $previous = $ErrorActionPreference
        $ErrorActionPreference = 'Continue'
        try { & taskkill.exe /PID $Process.Id /T /F *> $null } finally { $ErrorActionPreference = $previous }
        if ($LASTEXITCODE -eq 128) { return $false }
    } else {
        $Process.Kill()
    }
    $true
}
# Returns $true when it sent a kill, and $false when the process had already exited.
function Stop-ChildProcess([System.Diagnostics.Process] $Process) {
    if ($Process.HasExited) { return $false }
    Send-Kill $Process
}
# Backlog 224. How a holder ended, for the stall report. It claims only what it saw: 'kill-sent' is a
# kill that went through plus a confirmed exit, and does not say the kill caused the exit. A stop
# step that failed, or found the holder gone, never hides an exit that was confirmed. $Stop is a seam
# for the case that proves it.
function Resolve-HolderEnding([System.Diagnostics.Process] $Process, [scriptblock] $Stop = { param($Target) Stop-ChildProcess $Target }) {
    if ($Process.HasExited) { return 'exited' }
    $sentKill = $false
    $failure = ''
    try { $sentKill = & $Stop $Process } catch { $failure = $_.Exception.Message -replace '\r?\n', ' ' }
    # Kill runs asynchronously, so wait for the exit before anything reads stderr.
    if (-not $Process.WaitForExit(5000)) {
        if ($failure -ne '') { return "kill-failed: $failure" }
        return 'kill-timed-out'
    }
    if ($sentKill -eq $true) { 'kill-sent' } else { 'exited' }
}
# Backlog 224. The state of a holder at the moment it should have been ready. Each read has its
# own try: a diagnostic that throws must never hide the stall it describes.
function Get-HolderState($Child) {
    $process = $Child.Process
    try { $process.Refresh() } catch { }
    $exited = try { $process.HasExited } catch { 'unknown' }
    if ($exited -eq $true) {
        $code = try { $process.ExitCode } catch { 'unknown' }
        return "exited=True|exitCode=$code"
    }
    $cpu = try { [int] $process.TotalProcessorTime.TotalMilliseconds } catch { 'unknown' }
    $threads = try {
        @(foreach ($thread in $process.Threads) {
            $state = try { [string] $thread.ThreadState } catch { 'unknown' }
            if ($state -eq 'Wait') { $state += ':' + $(try { [string] $thread.WaitReason } catch { 'unknown' }) }
            "$($thread.Id):$state"
        }) -join ','
    } catch { "unreadable $($_.Exception.Message)" }
    "exited=$exited|cpuMs=$cpu|threads=$threads"
}
# Backlog 224. The steps the holder stamped, each in milliseconds after the holder process started.
# A stamp that does not parse stays in the report as raw text.
function Get-HolderTrace($Child) {
    # File.Exists is false for a directory and for any read error, so open the file and look at the error.
    # Only a missing file means "none". Any other error reaches the caller, which reports it as unavailable.
    try {
        $stream = [System.IO.FileStream]::new($Child.TracePath, [System.IO.FileMode]::Open,
            [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
    } catch {
        $actual = Get-ActualException $_.Exception
        if ($actual -is [System.IO.FileNotFoundException] -or $actual -is [System.IO.DirectoryNotFoundException]) {
            return 'trace=none|lastStep=none'
        }
        throw
    }
    try { $text = [System.IO.StreamReader]::new($stream).ReadToEnd() } finally { $stream.Dispose() }
    # Wait-Ready stored the start time while the holder ran. Linux cannot read it after the exit.
    $start = $Child.StartUtc
    $steps = @(foreach ($line in ($text -split '\r?\n')) {
        if ([string]::IsNullOrWhiteSpace($line)) { continue }
        $name, $stamp = $line.Split('|')
        $at = [DateTime]::MinValue
        if ($null -eq $start -or -not [DateTime]::TryParse($stamp, [System.Globalization.CultureInfo]::InvariantCulture,
                [System.Globalization.DateTimeStyles]::RoundtripKind, [ref] $at)) { "$name@$stamp"; continue }
        '{0}@{1}ms' -f $name, [int] ($at - $start).TotalMilliseconds
    })
    if ($steps.Count -eq 0) { return 'trace=none|lastStep=none' }
    "trace=$($steps -join ',')|lastStep=$($steps[-1].Split('@')[0])"
}
# Backlog 224. Runs one read of evidence for a stall report. A read that throws becomes text, so
# the timeout and its report always reach the failure message.
function Get-Evidence([scriptblock] $Read) {
    try { & $Read } catch { 'unavailable: ' + ($_.Exception.Message -replace '\r?\n', ' ') }
}
# Backlog 224. Names a stall from the first output the holder sent after its limit. Only a real
# line carries the prefix 'line:', so end of output, a failed read and a real line stay apart.
function Get-StallOutcome([string] $FirstLine, [scriptblock] $ConfirmExit) {
    if ($FirstLine -ceq 'line:READY|2') { return 'slow' }
    if ($FirstLine -ceq 'none') { return 'stuck' }
    if ($FirstLine -clike 'unavailable: *') { return 'read-failed' }
    if ($FirstLine -ceq 'end-of-output') {
        # The end of the output does not prove an exit, so the exit is checked on its own.
        if ((Get-Evidence $ConfirmExit) -eq $true) { return 'exited' }
        return 'output-closed'
    }
    'unexpected-output'
}
function Wait-Ready($Child, [int] $ReadyMs = 10000, [int] $ExtraMs = 20000, [scriptblock] $OnTimeout = $null) {
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    if (-not $Child.ReadyTask.Wait($ReadyMs)) {
        # The holder missed its limit, and the Suite fails either way. Record the holder's state
        # now, then give it a further $ExtraMs, so the report can say whether READY was late or never came.
        $process = $Child.Process
        $state = Get-Evidence { Get-HolderState $Child }
        # Read the start time now, while the holder runs. Unix may refuse it after the exit.
        $null = Get-Evidence { $Child.StartUtc = $process.StartTime.ToUniversalTime() }
        # Only the stall cases pass $OnTimeout. It opens the holder's gate.
        if ($null -ne $OnTimeout) { $null = Get-Evidence { & $OnTimeout $Child } }
        $firstLine = Get-Evidence {
            if (-not $Child.ReadyTask.Wait($ExtraMs)) { 'none' }
            elseif ($null -eq $Child.ReadyTask.Result) { 'end-of-output' }
            else { 'line:' + $Child.ReadyTask.Result }
        }
        $outcome = Get-StallOutcome $firstLine { $process.WaitForExit(1000) }
        # The trace and stderr are complete only after the holder exits. A holder that sent READY
        # releases its files and exits when its input closes. Any other holder is killed.
        if ($outcome -eq 'slow') { $null = Get-Evidence { $process.StandardInput.Close(); $process.WaitForExit(5000) } }
        $ending = Get-Evidence { Resolve-HolderEnding $process }
        $stderr = Get-Evidence {
            if ($Child.StderrTask.Wait(5000)) { $Child.StderrTask.Result -replace '\r?\n', ' ' } else { 'unavailable: stderr still open' }
        }
        $trace = try { Get-HolderTrace $Child } catch { 'trace=unavailable: ' + ($_.Exception.Message -replace '\r?\n', ' ') + '|lastStep=unknown' }
        throw ("Holder did not acknowledge acquisition within $ReadyMs ms. HOLDER-STALL|$outcome|host=$HostLabel|" +
            "pid=$($process.Id)|waitedMs=$($watch.ElapsedMilliseconds)|$state|firstLine=$firstLine|end=$ending|" +
            "$trace|stderr=$stderr")
    }
    if ($Child.ReadyTask.Result -cne 'READY|2') {
        throw "Holder exited before acquisition acknowledgement. stdout: $(Get-Stdout $Child) stderr: $(Get-Stderr $Child)"
    }
}
# $Gate is for the stall cases only. 'stays-shut' keeps the holder waiting. 'opens-at-timeout'
# lets it go on after its limit, so its READY or its exit always comes after the timeout.
function Start-Holder([string[]] $Path, [string] $Gate = '', [int] $ReadyMs = 10000, [int] $ExtraMs = 20000) {
    if (@('', 'stays-shut', 'opens-at-timeout') -notcontains $Gate) { throw "Unknown holder gate: $Gate" }
    # The trace goes in $tempRoot, which always exists. The exited case's lock folder does not.
    $trace = Join-Path $tempRoot ('holder-' + [guid]::NewGuid().ToString('N') + '.trace')
    $args = @('-NoProfile', '-File', $script:SuitePath, '-ChildAction', 'holder',
        '-LockPath', $Path[0], '-LockPath2', $Path[1], '-TracePath', $trace)
    if ($Gate -ne '') { $args += '-HolderGate' }
    $onTimeout = $null
    if ($Gate -eq 'opens-at-timeout') { $onTimeout = { param($Gated) $Gated.Process.StandardInput.WriteLine('OPEN'); $Gated.Process.StandardInput.Flush() } }
    $child = Start-Child -Argument $args -RedirectInput
    Add-Member -InputObject $child -NotePropertyName TracePath -NotePropertyValue $trace
    Add-Member -InputObject $child -NotePropertyName StartUtc -NotePropertyValue $null
    Wait-Ready $child $ReadyMs $ExtraMs $onTimeout
    $child
}
function Stop-Children {
    $cleanupErrors = New-Object System.Collections.Generic.List[string]
    foreach ($child in $script:Children) {
        $process = $child.Process
        $childId = $process.Id
        try {
            $null = Stop-ChildProcess $process
        } catch {
            $cleanupErrors.Add("Child $childId termination failed: $($_.Exception.Message)")
        }
        try {
            if (-not $process.WaitForExit(5000)) {
                $cleanupErrors.Add("Child $childId survived the cleanup deadline.")
                continue
            }
            if (-not $child.StdoutTask.Wait(5000)) {
                $cleanupErrors.Add("Child $childId stdout reader did not settle.")
            }
            if (-not $child.StderrTask.Wait(5000)) {
                $cleanupErrors.Add("Child $childId stderr reader did not settle.")
            }
            if ($null -ne $child.ReadyTask -and -not $child.ReadyTask.Wait(5000)) {
                $cleanupErrors.Add("Child $childId acknowledgement reader did not settle.")
            }
        } catch {
            $cleanupErrors.Add("Child $childId reap failed: $($_.Exception.Message)")
        } finally {
            if ($process.HasExited) {
                try { $process.Dispose() } catch {
                    $cleanupErrors.Add("Child $childId dispose failed: $($_.Exception.Message)")
                }
            }
        }
    }
    $script:Children.Clear()
    if ($cleanupErrors.Count -gt 0) { throw ($cleanupErrors -join [Environment]::NewLine) }
    Write-Host 'OUTCOME|cleanup|all-children-reaped-readers-settled'
}
function Get-Filesystem([string] $Path) {
    if ([System.IO.Path]::DirectorySeparatorChar -eq '\') {
        return ([System.IO.DriveInfo]::new([System.IO.Path]::GetPathRoot($Path))).DriveFormat
    }
    try {
        $name = & findmnt -T $Path -n -o FSTYPE 2>$null | Select-Object -First 1
        if (-not [string]::IsNullOrWhiteSpace($name)) { return $name.Trim() }
    } catch { }
    'unknown'
}
function Assert-Contention($Expected, $Actual, [string] $Case) {
    Assert-True (-not $Actual.Opened) "$Case unexpectedly opened the held file."
    Assert-Equal $Expected.Type $Actual.Type "$Case exception type differed from process contention."
    Assert-Equal $Expected.HResult $Actual.HResult "$Case HResult differed from process contention."
    Write-Evidence ([pscustomobject]@{
            Case = $Case; Type = $Actual.Type; HResult = $Actual.HResult; Hex = $Actual.Hex
        })
}

# A stall probe gets its folder from its parent, inside the parent's own folder.
$tempRoot = if ($FixtureRoot -ne '') { $FixtureRoot } else {
    Join-Path ([System.IO.Path]::GetTempPath()) ('ahkflow-lane-primitive-' + [guid]::NewGuid().ToString('N'))
}
New-Item -ItemType Directory -Path $tempRoot | Out-Null
# The outer finally removes the folder through this script block. A stall probe replaces it.
$script:RemoveFixture = { Remove-Item -LiteralPath $tempRoot -Recurse -Force -ErrorAction Stop }
$paths = @((Join-Path $tempRoot 'lane-0.lock'), (Join-Path $tempRoot 'entry.lock'))
if ([string]::IsNullOrWhiteSpace($HostLabel)) { $HostLabel = "$($PSVersionTable.PSEdition) host" }
$runtime = try { [System.Runtime.InteropServices.RuntimeInformation]::FrameworkDescription } catch { [Environment]::Version.ToString() }
$os = try { [System.Runtime.InteropServices.RuntimeInformation]::OSDescription } catch { [Environment]::OSVersion.VersionString }
Write-Host "HOST|$HostLabel"
Write-Host "PowerShell|$($PSVersionTable.PSVersion)"
Write-Host "Runtime|$runtime"
Write-Host "OS|$os"
Write-Host "LocalApplicationData|$([Environment]::GetFolderPath([Environment+SpecialFolder]::LocalApplicationData))"
Write-Host "TempRoot|$tempRoot"
Write-Host "Filesystem|$(Get-Filesystem $tempRoot)"
if (-not [string]::IsNullOrWhiteSpace($env:ImageOS)) { Write-Host "RunnerImage|$($env:ImageOS)" }
if (-not [string]::IsNullOrWhiteSpace($env:ImageVersion)) { Write-Host "RunnerImageVersion|$($env:ImageVersion)" }

$primaryFailure = $null
try {
    if ($StallProbe -ne '') {
        # Backlog 224. Only the case "A stall stays the error when the cleanup also fails" sets this.
        # The first holder stalls, and then one step of the cleanup fails on purpose.
        if ($StallProbe -eq 'reader-fault') {
            # Stop-Children waits on this child's stderr reader, and the faulted reader throws.
            $faultedReader = [System.Threading.Tasks.TaskCompletionSource[string]]::new()
            $faultedReader.SetException([System.IO.IOException]::new('injected reader fault'))
            $bystander = Start-Child -Argument @('-NoProfile', '-Command', 'exit 0')
            $bystander.StderrTask = $faultedReader.Task
        } else {
            $script:RemoveFixture = { throw 'injected fixture removal fault' }
        }
        [void] (Start-Holder $paths -Gate 'stays-shut' -ReadyMs 200 -ExtraMs 300)
        throw 'The stall probe did not stall.'
    }
    $holder = Start-Holder $paths
    Invoke-Case 'Another process cannot open a held Lane or entry lock' {
        $args = @('-NoProfile', '-File', $script:SuitePath, '-ChildAction', 'contender',
            '-LockPath', $paths[0], '-LockPath2', $paths[1])
        $contender = Start-Child -Argument $args
        Assert-Equal 0 (Wait-Exit $contender) "Contender failed. stderr: $(Get-Stderr $contender)"
        $lines = @((Get-Stdout $contender) -split '\r?\n' | Where-Object { $_ -like 'EVIDENCE|*' })
        Assert-Equal 2 $lines.Count 'Contender must report both held files.'
        $script:CrossProcess = @()
        foreach ($line in $lines) {
            $parts = $line.Split('|')
            $script:CrossProcess += [pscustomobject]@{
                Opened = $false; Type = $parts[2]; HResult = [int] $parts[3]; Hex = $parts[4]
            }
            Write-Host $line
        }
        foreach ($observation in $script:CrossProcess) {
            Assert-True (-not [string]::IsNullOrWhiteSpace($observation.Type)) 'Each held file must refuse the contender.'
            Assert-True ($observation.Type -like 'System.IO.*Exception') 'Contention must expose the base System.IO exception.'
        }
    }

    Invoke-Case 'Explicit release frees both files' {
        $holder.Process.StandardInput.WriteLine('RELEASE')
        $holder.Process.StandardInput.Flush()
        Assert-Equal 0 (Wait-Exit $holder) "Holder release failed. stderr: $(Get-Stderr $holder)"
        foreach ($path in $paths) { Assert-True (Get-OpenResult 'after-release' $path).Opened "Open failed after release: $path" }
        Write-Host 'OUTCOME|explicit-release|both-files-opened'
    }

    Invoke-Case 'Holder stdin EOF releases both files' {
        $eofHolder = Start-Holder $paths
        $eofHolder.Process.StandardInput.Close()
        Assert-Equal 0 (Wait-Exit $eofHolder) "Holder did not exit on stdin EOF. stderr: $(Get-Stderr $eofHolder)"
        foreach ($path in $paths) { Assert-True (Get-OpenResult 'after-stdin-eof' $path).Opened "Open failed after stdin EOF: $path" }
        Write-Host 'OUTCOME|stdin-eof|both-files-opened'
    }

    # These handles belong to this process. The second-handle and runspace cases therefore prove
    # same-process sharing enforcement independently of the child-process holder above.
    $parentHeld = New-Object System.Collections.Generic.List[System.IO.FileStream]
    try {
        foreach ($path in $paths) { $parentHeld.Add((Open-NativeExclusiveFile $path)) }
        Invoke-Case 'A second handle in the same process is refused' {
            for ($i = 0; $i -lt 2; $i++) {
                Assert-Contention $script:CrossProcess[$i] (Get-OpenResult "same-process-$i" $paths[$i]) "same-process-$i"
            }
        }
        if (-not $SkipRunspace -and $PSVersionTable.PSVersion.Major -ge 7) {
            Invoke-Case 'Another runspace is refused' {
            $code = {
                param([string[]] $Paths)
                foreach ($path in $Paths) {
                    $stream = $null
                    try {
                        $stream = [System.IO.File]::Open($path, 'OpenOrCreate', 'ReadWrite', 'None')
                        [pscustomobject]@{ Opened = $true; Type = ''; HResult = 0 }
                    } catch {
                        $e = $_.Exception
                        while ($e.GetType().Namespace -eq 'System.Management.Automation' -and
                            $null -ne $e.InnerException) { $e = $e.InnerException }
                        [pscustomobject]@{ Opened = $false; Type = $e.GetType().FullName; HResult = [int] $e.HResult }
                    } finally { if ($null -ne $stream) { $stream.Dispose() } }
                }
            }
            $powerShell = [powershell]::Create().AddScript($code).AddArgument($paths)
            try {
                $async = $powerShell.BeginInvoke()
                Assert-True ($async.AsyncWaitHandle.WaitOne(10000)) 'Runspace timed out.'
                $seen = @($powerShell.EndInvoke($async))
                Assert-Equal 2 $seen.Count 'Runspace must report both held files.'
                for ($i = 0; $i -lt 2; $i++) {
                    $actual = [pscustomobject]@{
                        Opened = $seen[$i].Opened; Type = $seen[$i].Type
                        HResult = $seen[$i].HResult; Hex = Format-HResult $seen[$i].HResult
                    }
                    Assert-Contention $script:CrossProcess[$i] $actual "runspace-contention-$i"
                }
            } finally {
                $powerShell.Stop()
                $powerShell.Dispose()
            }
            }
        } else { Write-Host "SKIP|runspace-contention|$HostLabel" }
    } finally {
        foreach ($stream in $parentHeld) { $stream.Dispose() }
    }
    Invoke-Case 'Killing a holder frees both files' {
        $killed = Start-Holder $paths
        $killed.Process.Kill()
        [void] (Wait-Exit $killed)
        foreach ($path in $paths) { Assert-True (Get-OpenResult 'after-kill' $path).Opened "Open failed after kill: $path" }
        Write-Host 'OUTCOME|forced-kill|both-files-opened'
    }
    Invoke-Case 'Missing parent differs from contention' {
        $missing = Get-OpenResult 'missing-parent' (Join-Path (Join-Path $tempRoot 'missing') 'lock')
        Assert-Equal 'System.IO.DirectoryNotFoundException' $missing.Type 'Missing-parent type must remain specific.'
        Assert-True (($missing.Type -cne $script:CrossProcess[0].Type) -or ($missing.HResult -ne $script:CrossProcess[0].HResult)) 'Missing parent matched contention.'
        Write-Evidence $missing
    }
    Invoke-Case 'Generic injected IOException differs from contention' {
        try { throw [System.IO.IOException]::new('injected unknown I/O failure') } catch {
            $e = Get-ActualException $_.Exception
            $generic = [pscustomobject]@{
                Case = 'generic-injected-io'; Type = $e.GetType().FullName
                HResult = [int] $e.HResult; Hex = Format-HResult $e.HResult
            }
        }
        Assert-Equal 'System.IO.IOException' $generic.Type 'Injected type changed.'
        Assert-True ($generic.HResult -ne $script:CrossProcess[0].HResult) 'Generic IOException matched contention.'
        Write-Evidence $generic
    }
    Invoke-Case 'Access denied differs from contention' {
        $directory = Join-Path $tempRoot 'directory-as-file'
        New-Item -ItemType Directory -Path $directory | Out-Null
        $denied = Get-OpenResult 'access-denied' $directory
        Assert-Equal 'System.UnauthorizedAccessException' $denied.Type 'Opening a directory must expose access denied on this host.'
        Assert-True ($denied.HResult -ne $script:CrossProcess[0].HResult) 'Access denied matched contention.'
        Write-Evidence $denied
    }
    # Backlog 224. A real stall is rare, so this case forces one of each kind on every run.
    # It proves the report still works, under each host, before a real stall needs it.
    Invoke-Case 'A stalled holder reports its state and last step' {
        $slowPaths = @((Join-Path $tempRoot 'slow-0.lock'), (Join-Path $tempRoot 'slow-1.lock'))
        $message = try { [void] (Start-Holder $slowPaths -Gate 'opens-at-timeout' -ReadyMs 200 -ExtraMs 15000); '' } catch { $_.Exception.Message }
        Assert-True ($message -like 'Holder did not acknowledge acquisition within 200 ms. HOLDER-STALL|slow|*') "A late READY must fail with a slow report. Got: $message"
        Assert-True ($message -like '*|lastStep=ready-written|*') "A slow report must show the last step. Got: $message"
        Assert-True ($message -match '\|exited=False\|') "A slow report must show the holder alive at the timeout. Got: $message"
        Assert-True ($message -like '*|end=exited|*') "A slow holder must exit when its input closes. Got: $message"
        Assert-True ($message -like '*|stderr=HOLDER-GATE|waiting*') "A slow report must keep the holder's stderr. Got: $message"
        Assert-True ($message -match 'started@\d+ms') "A slow report must show each step in ms after the start. Got: $message"

        # Linux cannot read the start time of a process that has exited. The trace therefore uses a
        # start time read while the holder ran. A child with no readable Process.StartTime shows this.
        $traceFile = Join-Path $tempRoot 'fixed-start.trace'
        [System.IO.File]::WriteAllText($traceFile, "started|2026-12-09T08:00:00.1000000Z`r`n")
        $fixedStart = [DateTime]::Parse('2026-12-09T08:00:00.0000000Z', [System.Globalization.CultureInfo]::InvariantCulture,
            [System.Globalization.DateTimeStyles]::RoundtripKind)
        $fixedChild = [pscustomobject]@{ TracePath = $traceFile; Process = [pscustomobject]@{ Id = 0 }; StartUtc = $fixedStart }
        Assert-Equal 'trace=started@100ms|lastStep=started' (Get-HolderTrace $fixedChild) 'The trace must use the start time stored on the child.'

        # Outside review, round 1. Only a missing trace file means "none". A trace that cannot be read
        # is a failed read: Get-HolderTrace must throw, so the report shows trace=unavailable.
        $missingChild = [pscustomobject]@{ TracePath = (Join-Path $tempRoot 'never-written.trace'); StartUtc = $fixedStart }
        Assert-Equal 'trace=none|lastStep=none' (Get-HolderTrace $missingChild) 'A missing trace file must read as none.'
        $directoryChild = [pscustomobject]@{ TracePath = $tempRoot; StartUtc = $fixedStart }
        $unreadable = try { [void] (Get-HolderTrace $directoryChild); '' } catch { $_.Exception.Message }
        Assert-True ($unreadable -ne '') 'A trace path that cannot be read must fail the read, not read as none.'

        $stuckPaths = @((Join-Path $tempRoot 'stuck-0.lock'), (Join-Path $tempRoot 'stuck-1.lock'))
        $message = try { [void] (Start-Holder $stuckPaths -Gate 'stays-shut' -ReadyMs 200 -ExtraMs 300); '' } catch { $_.Exception.Message }
        Assert-True ($message -like '*HOLDER-STALL|stuck|*') "A silent holder must fail with a stuck report. Got: $message"
        Assert-True ($message -match '\|threads=\d+:') "A stuck report must list the holder's threads. Got: $message"
        Assert-True ($message -like '*|end=kill-sent|*') "A stuck holder must be ended by its report, with a kill sent and the exit confirmed. Got: $message"
        $stuck = $script:Children[$script:Children.Count - 1].Process
        Assert-True $stuck.HasExited 'A stuck holder must be killed by its report.'

        # The parent folder does not exist, so the holder's open fails and the holder exits.
        $goneParent = Join-Path $tempRoot 'missing-parent'
        $exitPaths = @((Join-Path $goneParent 'exit-0.lock'), (Join-Path $goneParent 'exit-1.lock'))
        $message = try { [void] (Start-Holder $exitPaths -Gate 'opens-at-timeout' -ReadyMs 200 -ExtraMs 15000); '' } catch { $_.Exception.Message }
        Assert-True ($message -like '*HOLDER-STALL|exited|*') "A holder that ends must fail with an exited report. Got: $message"
        Assert-True ($message -like '*|firstLine=end-of-output|end=exited|*') "An exited report must show no READY and the exit. Got: $message"
        Assert-True ($message -like '*|lastStep=started|*') "An exited holder must have passed its first stamp. Got: $message"
        Assert-True ($message -match '\|stderr=HOLDER-GATE\|waiting\s+\S') "An exited report must keep the holder's error. Got: $message"

        # No holder path closes its output while it runs, fails the read, or sends another line.
        # These three outcomes are checked on the naming alone.
        Assert-Equal 'read-failed' (Get-StallOutcome 'unavailable: injected' { $true }) 'A failed read must not count as an exit.'
        Assert-Equal 'output-closed' (Get-StallOutcome 'end-of-output' { $false }) 'End of output without a confirmed exit must not count as an exit.'
        Assert-Equal 'unexpected-output' (Get-StallOutcome 'line:end-of-output' { $true }) 'A real line must stay apart from end of output.'
        Write-Host 'OUTCOME|holder-stall|slow-stuck-and-exited-reported'
    }
    Invoke-Case 'The report claims a kill only when it sent one' {
        # Outside review, rounds 1 and 2. A holder can exit by itself between the exit checks of the
        # report, or just before the kill call. The report then must not claim the kill ended it.
        $sleeperArgs = @('-NoProfile', '-Command', 'Start-Sleep -Seconds 60')
        $gone = Start-Child -Argument $sleeperArgs
        $null = Stop-ChildProcess $gone.Process
        Assert-True $gone.Process.WaitForExit(10000) 'The sleeper must end after its kill.'
        Assert-Equal 'False' (Stop-ChildProcess $gone.Process) 'Stop-ChildProcess must say that it sent no kill to a process that had already exited.'
        # The cleanup of the Suite uses the same call. Under Windows PowerShell 5.1, taskkill writes
        # "process not found" to stderr, which must not turn into an error that the cleanup reports.
        $sendFailure = try { $null = Send-Kill $gone.Process; '' } catch { $_.Exception.Message }
        Assert-Equal '' $sendFailure 'A kill call that finds the process gone must not fail.'

        $live = Start-Child -Argument $sleeperArgs
        Assert-Equal 'kill-sent' (Resolve-HolderEnding $live.Process) 'A holder that the report had to end must be reported as kill-sent.'

        # The stop step finds the holder gone at the last moment: it ends the process, but reports no kill.
        $racing = Start-Child -Argument $sleeperArgs
        $noKill = { param($Target) $null = Stop-ChildProcess $Target; $false }
        Assert-Equal 'exited' (Resolve-HolderEnding $racing.Process -Stop $noKill) 'A stop step that sent no kill must be reported as exited.'

        # Round 2. The holder exits after the last exit check and before the kill call, so the call finds
        # nothing to end. Pwsh 7 returns quietly. taskkill under Windows PowerShell 5.1 says "not found",
        # and that must not hide the confirmed exit. The report says kill-sent or exited, never a failure.
        $late = Start-Child -Argument @('-NoProfile', '-Command', 'Start-Sleep -Milliseconds 1500')
        $afterLastCheck = { param($Target) $null = $Target.WaitForExit(20000); Send-Kill $Target }
        $lateEnding = Resolve-HolderEnding $late.Process -Stop $afterLastCheck
        Assert-True (@('kill-sent', 'exited') -contains $lateEnding) "A kill call that finds the holder gone must still report the exit. Got: $lateEnding"
        Assert-True $late.Process.HasExited 'The holder must have exited.'
        Write-Host 'OUTCOME|holder-end|report-claims-only-a-sent-kill'
    }
    Invoke-Case 'A failed trace write does not fail the holder' {
        # The trace is a diagnostic. A holder that cannot write it must still hold its files and send READY.
        $badTrace = Join-Path (Join-Path $tempRoot 'no-such-folder') 'holder.trace'
        $traceArgs = @('-NoProfile', '-File', $script:SuitePath, '-ChildAction', 'holder',
            '-LockPath', (Join-Path $tempRoot 'trace-0.lock'), '-LockPath2', (Join-Path $tempRoot 'trace-1.lock'), '-TracePath', $badTrace)
        $traceHolder = Start-Child -Argument $traceArgs -RedirectInput
        Wait-Ready $traceHolder
        $traceHolder.Process.StandardInput.Close()
        Assert-Equal 0 (Wait-Exit $traceHolder) 'A holder with an unwritable trace must still exit by itself.'
        Assert-True ((Get-Stderr $traceHolder) -like '*TRACE-WRITE-FAILED|started|*') "The failed write must reach stderr. Got: $(Get-Stderr $traceHolder)"
        Write-Host 'OUTCOME|trace-write|failed-trace-did-not-fail-holder'
    }
    Invoke-Case 'A stall stays the error when the cleanup also fails' {
        $faults = [ordered]@{ 'reader-fault' = 'reap failed'; 'removal-fault' = 'injected fixture removal fault' }
        foreach ($fault in $faults.Keys) {
            # The probe's cleanup fails, so it keeps its folder. The folder sits inside this run's
            # own folder, so this run's cleanup removes it. Nothing is read back from the output.
            $probeRoot = Join-Path $tempRoot "stall-probe-$fault"
            $probe = Start-Child -Argument @('-NoProfile', '-File', $script:SuitePath, '-HostLabel', "$HostLabel stall probe",
                '-SkipRunspace', '-SkipWindowsPowerShellChild', '-StallProbe', $fault, '-FixtureRoot', $probeRoot)
            $exitCode = Wait-Exit $probe 60000
            $stdout = Get-Stdout $probe
            $stderr = Get-Stderr $probe
            Assert-True ($exitCode -ne 0) "The $fault probe must fail. stdout: $stdout"
            Assert-True ($stderr -like '*HOLDER-STALL|stuck|*') "A $fault must not replace the stall. stderr: $stderr"
            Assert-True ($stdout.Contains("CLEANUP-FAILED|fixture-retained|$probeRoot")) "The $fault probe must keep the folder its parent chose. stdout: $stdout"
            Assert-True ($stdout -like "*CLEANUP-ERROR|*$($faults[$fault])*") "The $fault must be reported on its own line. stdout: $stdout"
            # Windows PowerShell 5.1 wraps an uncaught error in stderr at about 106 characters, which can
            # split a field. A run that ends on a stall outside any case prints the report on one line too.
            Assert-True ($stdout -match 'SUITE-ERROR\|[^\r\n]*HOLDER-STALL\|stuck\|[^\r\n]*\|lastStep=\w[^\r\n]*\|stderr=') "The $fault run must print the stall report on one line. stdout: $stdout"
        }
        Write-Host 'OUTCOME|holder-stall|stall-kept-over-cleanup-failure'
    }
    if (-not $SkipWindowsPowerShellChild -and $PSVersionTable.PSEdition -eq 'Core' -and
        [System.IO.Path]::DirectorySeparatorChar -eq '\') {
        Invoke-Case 'Windows PowerShell 5.1 repeats native cases' {
            $legacy = (Get-Command powershell.exe -ErrorAction Stop).Source
            $child = Start-Child -Executable $legacy -Argument @(
                '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $script:SuitePath,
                '-HostLabel', 'Windows PowerShell 5.1 child', '-SkipRunspace', '-SkipWindowsPowerShellChild')
            # Backlog 224. A stall in the child takes 10 + 20 s plus the kill to report. 30 s would cut it off.
            $exitCode = Wait-Exit $child 90000
            Write-Host (Get-Stdout $child).TrimEnd()
            $legacyError = Get-Stderr $child
            if ($legacyError.Length -gt 0) { Write-Host $legacyError.TrimEnd() }
            Assert-Equal 0 $exitCode 'Windows PowerShell 5.1 proof failed.'
        }
    }
} catch {
    # Backlog 224. Kept so that a failed cleanup cannot replace the error that ended the run.
    $primaryFailure = $_
    # Windows PowerShell 5.1 wraps an uncaught error in stderr, which can split a report field.
    # An error outside a case, such as a stall of the first holder, is also printed on one line.
    Write-Host "SUITE-ERROR|$($_.Exception.Message -replace '\r?\n', ' ')" -ForegroundColor Red
    throw
} finally {
    $cleanupFailure = $null
    # Both steps of the cleanup sit in this try. A failure of either must not replace the first error.
    try {
        Stop-Children
        & $script:RemoveFixture
    } catch { $cleanupFailure = $_ }
    if ($null -ne $cleanupFailure) {
        Write-Host "CLEANUP-FAILED|fixture-retained|$tempRoot" -ForegroundColor Red
        if ($null -eq $primaryFailure) { throw $cleanupFailure }
        # The error that ended the run goes on after this block. The cleanup error gets its own line.
        Write-Host "CLEANUP-ERROR|$($cleanupFailure.Exception.Message -replace '\r?\n', ' ')" -ForegroundColor Red
    }
}

if ($script:Failures.Count -gt 0) {
    Write-Host "FAILED|$HostLabel|$($script:Failures.Count) case(s)" -ForegroundColor Red
    foreach ($failure in $script:Failures) { Write-Host "  $failure" -ForegroundColor Red }
    exit 1
}
Write-Host "PASSED|$HostLabel|native Lane file-lock primitive"
exit 0
