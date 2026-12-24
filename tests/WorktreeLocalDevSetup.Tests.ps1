#Requires -Version 5.1

[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$setupScript = Join-Path $repoRoot 'scripts\setup-worktree-local-dev.ps1'

# ConvertTo-JsonStringLiteral builds expected lines; New-WorktreeConnectionString computes the
# expected per-worktree connection string exactly as the setup script does.
. (Join-Path $repoRoot 'scripts\worktree-database.common.ps1')

$SeedConnection = 'Server=localhost,1433;Database=AHKFlowAppDb;User Id=sa;Password=Dev!LocalOnly_2026;TrustServerCertificate=True;MultipleActiveResultSets=true'

function Assert-True {
    param([bool] $Condition, [string] $Message)
    if (-not $Condition) { throw $Message }
}

function Assert-Equal {
    param($Expected, $Actual, [string] $Message)
    if (-not [string]::Equals([string] $Expected, [string] $Actual, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "$Message (expected '$Expected', got '$Actual')"
    }
}

function Assert-ExactText {
    param([string] $Expected, [string] $Actual, [string] $Message)
    if (-not [string]::Equals($Expected, $Actual, [System.StringComparison]::Ordinal)) {
        throw "$Message`n--- expected ---`n$Expected`n--- actual ---`n$Actual`n---"
    }
}

function Write-SeedFile {
    param([string] $Path, [string[]] $Lines, [switch] $WithBom)
    New-Item -ItemType Directory -Path (Split-Path -Parent $Path) -Force | Out-Null
    [System.IO.File]::WriteAllText($Path, ($Lines -join "`n"), (New-Object System.Text.UTF8Encoding($WithBom.IsPresent)))
}

function Test-FileHasBom {
    param([string] $Path)
    $bytes = [System.IO.File]::ReadAllBytes($Path)
    return ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF)
}

function Get-FileTextWithoutBom {
    param([string] $Path)
    $bytes = [System.IO.File]::ReadAllBytes($Path)
    $offset = if (Test-FileHasBom $Path) { 3 } else { 0 }
    return (New-Object System.Text.UTF8Encoding($false)).GetString($bytes, $offset, $bytes.Length - $offset)
}

# Idempotence is a claim about bytes, not about decoded text. Comparing BOM-stripped text
# would pass even if a second run flipped the BOM.
function Get-FileByteHash {
    param([string] $Path)
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        return [BitConverter]::ToString($sha.ComputeHash([System.IO.File]::ReadAllBytes($Path)))
    } finally {
        $sha.Dispose()
    }
}

function Invoke-TestGit {
    param([string] $RepoDir, [string[]] $GitArgs)
    # Windows PowerShell 5.1 turns native stderr into an ErrorRecord, which $ErrorActionPreference
    # = 'Stop' then treats as terminating. git writes progress to stderr, so the exit code is the
    # only reliable success signal on both hosts.
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $out = & git -C $RepoDir @GitArgs 2>&1
    } finally {
        $ErrorActionPreference = $previous
    }
    if ($LASTEXITCODE -ne 0) {
        throw "git $($GitArgs -join ' ') failed: $out"
    }
    return $out
}

# Each seed mirrors the shape of the real committed file closely enough to exercise its
# writer: the launch.json comments, the one-line arrays, and the profiles that carry the
# Docker SQL marker.

function Get-SeedVsCodeLaunch {
    return @(
        '{',
        '  "version": "0.2.0",',
        '  "configurations": [',
        '    {',
        '      "name": "API: Docker SQL (Recommended)",',
        '      "type": "coreclr",',
        '      // internalConsole is required for serverReadyAction: VS Code only scans the Debug',
        '      // Console for the pattern below (never an external/integrated terminal).',
        '      "console": "internalConsole",',
        '      "serverReadyAction": {',
        '        "action": "openExternally",',
        '        "pattern": "\\bNow listening on:",',
        '        "uriFormat": "http://localhost:5600/swagger"',
        '      }',
        '    },',
        '    {',
        '      "name": "Open Swagger (Chrome)",',
        '      "type": "chrome",',
        '      "request": "launch",',
        '      "url": "http://localhost:5600/swagger"',
        '    },',
        '    {',
        '      "name": "UI: http",',
        '      "type": "blazorwasm",',
        '      "url": "http://localhost:5601",',
        '      // Keep the UI debugger on an isolated Chrome profile. Reusing the default profile',
        '      // can hand startup off to an existing Chrome process and reintroduce cold-start crashes.',
        '      "browserConfig": {',
        '        "userDataDir": "${workspaceFolder}/.vscode/chrome-debug-profile"',
        '      }',
        '    }',
        '  ],',
        '  "compounds": [',
        '    {',
        '      "name": "Full Stack: Docker SQL (Recommended)",',
        '      "configurations": ["API: Docker SQL (Recommended)", "UI: http"],',
        '      "stopAll": true',
        '    }',
        '  ]',
        '}'
    )
}

function Get-ExpectedVsCodeLaunch {
    param([string] $ApiUrl, [string] $UiUrl)

    $lines = Get-SeedVsCodeLaunch
    $expected = @()
    foreach ($line in $lines) {
        if ($line -eq '        "uriFormat": "http://localhost:5600/swagger"') {
            $expected += "        `"uriFormat`": `"$ApiUrl/swagger`""
        } elseif ($line -eq '      "url": "http://localhost:5600/swagger"') {
            $expected += "      `"url`": `"$ApiUrl/swagger`""
        } elseif ($line -eq '      "url": "http://localhost:5601",') {
            $expected += "      `"url`": `"$UiUrl`","
        } else {
            $expected += $line
        }
    }
    return $expected
}

function Get-SeedBackendLaunchSettings {
    return @(
        '{',
        '  "$schema": "https://json.schemastore.org/launchsettings.json",',
        '  "profiles": {',
        '    "Docker SQL (Recommended)": {',
        '      "commandName": "Project",',
        '      "environmentVariables": {',
        '        "ASPNETCORE_ENVIRONMENT": "Development",',
        '        "AHKFLOW_START_DOCKER_SQL": "true",',
        '        "COMPOSE_PROJECT_NAME": "ahkflowapp",',
        "        `"ConnectionStrings__DefaultConnection`": `"$SeedConnection`"",
        '      },',
        '      "applicationUrl": "http://localhost:5600"',
        '    },',
        '    "Docker SQL (No Auth)": {',
        '      "commandName": "Project",',
        '      "environmentVariables": {',
        '        "ASPNETCORE_ENVIRONMENT": "Development",',
        '        "AHKFLOW_START_DOCKER_SQL": "true",',
        '        "COMPOSE_PROJECT_NAME": "ahkflowapp",',
        "        `"ConnectionStrings__DefaultConnection`": `"$SeedConnection`",",
        '        "Auth__UseTestProvider": "true"',
        '      },',
        '      "applicationUrl": "http://localhost:5600"',
        '    },',
        '    "LocalDB SQL": {',
        '      "commandName": "Project",',
        '      "environmentVariables": {',
        '        "ASPNETCORE_ENVIRONMENT": "Development",',
        '        "AHKFLOW_START_DOCKER_SQL": "false"',
        '      },',
        '      "applicationUrl": "http://localhost:5600"',
        '    }',
        '  }',
        '}'
    )
}

function Get-ExpectedBackendLaunchSettings {
    param([string] $ApiUrl, [string] $ComposeProject, [string] $SqlPort)

    $builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder($SeedConnection)
    $builder['Data Source'] = "localhost,$SqlPort"
    $connectionLiteral = ConvertTo-JsonStringLiteral $builder.ConnectionString
    $portLiteral = ConvertTo-JsonStringLiteral $SqlPort
    $projectLiteral = ConvertTo-JsonStringLiteral $ComposeProject

    return @(
        '{',
        '  "$schema": "https://json.schemastore.org/launchsettings.json",',
        '  "profiles": {',
        '    "Docker SQL (Recommended)": {',
        '      "commandName": "Project",',
        '      "environmentVariables": {',
        '        "ASPNETCORE_ENVIRONMENT": "Development",',
        '        "AHKFLOW_START_DOCKER_SQL": "true",',
        "        `"COMPOSE_PROJECT_NAME`": $projectLiteral,",
        "        `"ConnectionStrings__DefaultConnection`": $connectionLiteral,",
        "        `"AHKFLOW_SQL_PORT`": $portLiteral",
        '      },',
        "      `"applicationUrl`": `"$ApiUrl`"",
        '    },',
        '    "Docker SQL (No Auth)": {',
        '      "commandName": "Project",',
        '      "environmentVariables": {',
        '        "ASPNETCORE_ENVIRONMENT": "Development",',
        '        "AHKFLOW_START_DOCKER_SQL": "true",',
        "        `"COMPOSE_PROJECT_NAME`": $projectLiteral,",
        "        `"ConnectionStrings__DefaultConnection`": $connectionLiteral,",
        '        "Auth__UseTestProvider": "true",',
        "        `"AHKFLOW_SQL_PORT`": $portLiteral",
        '      },',
        "      `"applicationUrl`": `"$ApiUrl`"",
        '    },',
        '    "LocalDB SQL": {',
        '      "commandName": "Project",',
        '      "environmentVariables": {',
        '        "ASPNETCORE_ENVIRONMENT": "Development",',
        '        "AHKFLOW_START_DOCKER_SQL": "false"',
        '      },',
        "      `"applicationUrl`": `"$ApiUrl`"",
        '    }',
        '  }',
        '}'
    )
}

function Get-SeedBackendAppSettings {
    return @(
        '{',
        '  "ConnectionStrings": {',
        "    `"DefaultConnection`": `"$SeedConnection`"",
        '  },',
        '  "Serilog": {',
        '    "Using": [ "Serilog.Sinks.Console", "Serilog.Sinks.File" ]',
        '  },',
        '  "AllowedHosts": "*",',
        '  "Cors": {',
        '    "AllowedOrigins": []',
        '  }',
        '}'
    )
}

function Get-ExpectedBackendAppSettings {
    param([string] $UiUrl, [string] $DbName)

    $connectionLiteral = ConvertTo-JsonStringLiteral (New-WorktreeConnectionString -ConnectionString $SeedConnection -DbName $DbName)

    return @(
        '{',
        '  "ConnectionStrings": {',
        "    `"DefaultConnection`": $connectionLiteral",
        '  },',
        '  "Serilog": {',
        '    "Using": [ "Serilog.Sinks.Console", "Serilog.Sinks.File" ]',
        '  },',
        '  "AllowedHosts": "*",',
        '  "Cors": {',
        "    `"AllowedOrigins`": [`"$UiUrl`"]",
        '  }',
        '}'
    )
}

function Get-SeedFrontendLaunchSettings {
    return @(
        '{',
        '  "$schema": "http://json.schemastore.org/launchsettings.json",',
        '  "profiles": {',
        '    "http": {',
        '      "commandName": "Project",',
        '      "applicationUrl": "http://localhost:5601",',
        '      "environmentVariables": {',
        '        "ASPNETCORE_ENVIRONMENT": "Development"',
        '      }',
        '    }',
        '  }',
        '}'
    )
}

function Get-ExpectedFrontendLaunchSettings {
    param([string] $UiUrl)

    $lines = Get-SeedFrontendLaunchSettings
    $expected = @()
    foreach ($line in $lines) {
        if ($line -eq '      "applicationUrl": "http://localhost:5601",') {
            $expected += "      `"applicationUrl`": `"$UiUrl`","
        } else {
            $expected += $line
        }
    }
    return $expected
}

function Get-SeedFrontendAppSettings {
    return @(
        '{',
        '  "ApiHttpClient": {',
        '    "BaseAddress": "http://localhost:5600"',
        '  },',
        '  "AzureAd": {',
        '    "Instance": "https://login.microsoftonline.com/",',
        '    "ValidateAuthority": true',
        '  }',
        '}'
    )
}

function Get-ExpectedFrontendAppSettings {
    param([string] $ApiUrl)

    $lines = Get-SeedFrontendAppSettings
    $expected = @()
    foreach ($line in $lines) {
        if ($line -eq '    "BaseAddress": "http://localhost:5600"') {
            $expected += "    `"BaseAddress`": `"$ApiUrl`""
        } else {
            $expected += $line
        }
    }
    return $expected
}

# Fresh main-checkout repo seeded with all five tracked files the setup script rewrites, plus
# the backend appsettings it reads to derive the per-worktree database. Worktrees are created
# as siblings, matching the harness in the other Worktree*.Tests.ps1 files.
function New-TempMainCheckout {
    param([switch] $BackendAppSettingsWithBom)

    $root = Join-Path ([System.IO.Path]::GetTempPath()) ('wtsetup-' + [guid]::NewGuid().ToString('N').Substring(0, 8))
    $repo = Join-Path $root 'repo'
    New-Item -ItemType Directory -Path $repo -Force | Out-Null

    & git -C $repo init *> $null
    & git -C $repo symbolic-ref HEAD refs/heads/main *> $null
    & git -C $repo config user.email 'test@example.com' *> $null
    & git -C $repo config user.name 'Worktree Setup Test' *> $null

    # The seeds are written with LF. A global core.autocrlf=true would rewrite them to CRLF on
    # checkout, so the byte-for-byte expectations below would depend on the developer's git config.
    & git -C $repo config core.autocrlf false *> $null

    Write-SeedFile (Join-Path $repo 'src\Backend\AHKFlowApp.API\appsettings.json') (Get-SeedBackendAppSettings) -WithBom:$BackendAppSettingsWithBom
    Write-SeedFile (Join-Path $repo 'src\Backend\AHKFlowApp.API\Properties\launchSettings.json') (Get-SeedBackendLaunchSettings)
    Write-SeedFile (Join-Path $repo 'src\Frontend\AHKFlowApp.UI.Blazor\Properties\launchSettings.json') (Get-SeedFrontendLaunchSettings)
    Write-SeedFile (Join-Path $repo 'src\Frontend\AHKFlowApp.UI.Blazor\wwwroot\appsettings.json') (Get-SeedFrontendAppSettings)
    Write-SeedFile (Join-Path $repo '.vscode\launch.json') (Get-SeedVsCodeLaunch)

    # Compose file marks the repo as a Docker SQL adopter so profile patching is expected.
    Write-SeedFile (Join-Path $repo 'docker-compose.yml') @('services: {}')

    Invoke-TestGit $repo @('add', '-A') | Out-Null
    Invoke-TestGit $repo @('commit', '-m', 'seed') | Out-Null

    return (Resolve-Path -LiteralPath $repo).Path
}

function Add-TestWorktree {
    param([string] $RepoDir, [string] $BranchName)
    $wtPath = Join-Path (Split-Path -Parent $RepoDir) ('wt-' + $BranchName)
    Invoke-TestGit $RepoDir @('worktree', 'add', '-b', $BranchName, $wtPath, 'main') | Out-Null
    return (Resolve-Path -LiteralPath $wtPath).Path
}

# new-backlog-item.ps1 declares #Requires -Version 7.0, so a 5.1 host cannot dot-source or call it
# in process. Run it in pwsh either way, and read the exit code: the script now fails when it
# cannot record the item number, and a test that ignored that would prove nothing.
function Invoke-NewBacklogItem {
    param([string] $Title, [string] $BacklogRoot, [switch] $AllowFailure)

    $script = Join-Path (Split-Path -Parent $PSScriptRoot) 'scripts\new-backlog-item.ps1'
    $pwshPath = if ($PSVersionTable.PSVersion.Major -ge 7) {
        [System.Diagnostics.Process]::GetCurrentProcess().Path
    } else {
        $found = Get-Command pwsh.exe -ErrorAction SilentlyContinue
        if (-not $found) { throw 'pwsh.exe is required to run new-backlog-item.ps1 from this host.' }
        $found.Source
    }

    # Start-Process joins the array with spaces and quotes nothing, so a title with a space would
    # arrive as two positional arguments. Quote every value that reaches the child.
    $proc = Start-Process -FilePath $pwshPath -Wait -PassThru -NoNewWindow -ArgumentList @(
        '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$script`"",
        '-Title', "`"$Title`"", '-BacklogRoot', "`"$BacklogRoot`"")

    if (-not $AllowFailure -and $proc.ExitCode -ne 0) {
        throw "new-backlog-item.ps1 '$Title' failed with exit code $($proc.ExitCode)."
    }
    # Only the caller that asked about failure gets the code; the rest must emit nothing, or the
    # bare call sites below would write a stray 0 into the suite's output.
    if ($AllowFailure) { return $proc.ExitCode }
}

function Remove-TempTree {
    param([string] $RepoDir)
    $root = Split-Path -Parent $RepoDir
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        try {
            Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction Stop
            return
        } catch {
            if ($attempt -eq 3) { return }
            Start-Sleep -Milliseconds 200
        }
    }
}

function Get-ManifestPort {
    param([string] $ManifestPath, [string] $Key)
    foreach ($line in Get-Content -LiteralPath $ManifestPath) {
        if ($line -match "^\s*$([regex]::Escape($Key))\s*=\s*(.+?)\s*$") { return $matches[1] }
    }
    throw "Manifest '$ManifestPath' has no key '$Key'."
}

# --- Test: setup writes both no-auth dev configs, frontend points at the allocated API port ---
$repo = New-TempMainCheckout
try {
    $wtPath = Add-TestWorktree -RepoDir $repo -BranchName 'feat-noauth'

    & $setupScript -RepoRoot $wtPath -Quiet
    Assert-True ($LASTEXITCODE -eq 0 -or $null -eq $LASTEXITCODE) 'Setup script should succeed.'

    $backendDev = Join-Path $wtPath 'src\Backend\AHKFlowApp.API\appsettings.Development.json'
    $frontendDev = Join-Path $wtPath 'src\Frontend\AHKFlowApp.UI.Blazor\wwwroot\appsettings.Development.json'

    Assert-True (Test-Path -LiteralPath $backendDev) "Backend dev config should be written at $backendDev."
    Assert-True (Test-Path -LiteralPath $frontendDev) "Frontend dev config should be written at $frontendDev."

    $backend = Get-Content -Raw -LiteralPath $backendDev | ConvertFrom-Json
    Assert-True ([bool] $backend.Auth.UseTestProvider) 'Backend dev config must enable the test auth provider.'

    $frontend = Get-Content -Raw -LiteralPath $frontendDev | ConvertFrom-Json
    Assert-True ([bool] $frontend.Auth.UseTestProvider) 'Frontend dev config must enable the test auth provider.'

    # Regression guard: the old copy-from-main behavior leaked the main checkout's real Azure AD IDs
    # into worktrees. The deterministic writer must not emit an AzureAd section.
    Assert-True (($frontend.PSObject.Properties.Name) -notcontains 'AzureAd') 'Frontend dev config must not carry Azure AD IDs.'

    $apiPort = Get-ManifestPort (Join-Path $wtPath 'scripts\.env.worktree') 'AHKFLOW_API_PORT'
    Assert-Equal "http://localhost:$apiPort" $frontend.ApiHttpClient.BaseAddress 'Frontend BaseAddress must match the allocated API port.'

    # Regression guard: every Docker SQL profile (marker AHKFLOW_START_DOCKER_SQL=true) must get
    # per-worktree SQL isolation — originally only "Docker SQL (Recommended)" was patched, so
    # "Docker SQL (No Auth)" kept pointing at the main checkout's SQL container on 1433.
    $sqlPort = Get-ManifestPort (Join-Path $wtPath 'scripts\.env.worktree') 'AHKFLOW_SQL_PORT'
    $composeProject = Get-ManifestPort (Join-Path $wtPath 'scripts\.env.worktree') 'AHKFLOW_COMPOSE_PROJECT'
    $launchSettingsPath = Join-Path $wtPath 'src\Backend\AHKFlowApp.API\Properties\launchSettings.json'
    $launch = Get-Content -Raw -LiteralPath $launchSettingsPath | ConvertFrom-Json

    foreach ($profileName in @('Docker SQL (Recommended)', 'Docker SQL (No Auth)')) {
        $profileEnv = $launch.profiles.$profileName.environmentVariables
        Assert-Equal $composeProject $profileEnv.COMPOSE_PROJECT_NAME "'$profileName' must use the worktree compose project."
        Assert-Equal $sqlPort $profileEnv.AHKFLOW_SQL_PORT "'$profileName' must use the worktree SQL port."
        Assert-True ($profileEnv.ConnectionStrings__DefaultConnection -match [regex]::Escape("localhost,$sqlPort")) "'$profileName' connection string must target the worktree SQL port."
    }

    $localDbEnv = $launch.profiles.'LocalDB SQL'.environmentVariables
    Assert-True (($localDbEnv.PSObject.Properties.Name) -notcontains 'COMPOSE_PROJECT_NAME') 'Non-Docker profile must not be patched with a compose project.'

    # --- backlog 048: the rewrite must change only the intended values ---

    $manifestPath = Join-Path $wtPath 'scripts\.env.worktree'
    $uiPort = Get-ManifestPort $manifestPath 'AHKFLOW_UI_PORT'
    $dbName = Get-ManifestPort $manifestPath 'AHKFLOW_DB_NAME'
    $apiUrl = "http://localhost:$apiPort"
    $uiUrl = "http://localhost:$uiPort"

    $rewritten = @(
        @{ Path = '.vscode\launch.json'; Expected = (Get-ExpectedVsCodeLaunch -ApiUrl $apiUrl -UiUrl $uiUrl) },
        @{ Path = 'src\Backend\AHKFlowApp.API\Properties\launchSettings.json'; Expected = (Get-ExpectedBackendLaunchSettings -ApiUrl $apiUrl -ComposeProject $composeProject -SqlPort $sqlPort) },
        @{ Path = 'src\Backend\AHKFlowApp.API\appsettings.json'; Expected = (Get-ExpectedBackendAppSettings -UiUrl $uiUrl -DbName $dbName) },
        @{ Path = 'src\Frontend\AHKFlowApp.UI.Blazor\Properties\launchSettings.json'; Expected = (Get-ExpectedFrontendLaunchSettings -UiUrl $uiUrl) },
        @{ Path = 'src\Frontend\AHKFlowApp.UI.Blazor\wwwroot\appsettings.json'; Expected = (Get-ExpectedFrontendAppSettings -ApiUrl $apiUrl) }
    )

    foreach ($file in $rewritten) {
        $fullPath = Join-Path $wtPath $file.Path
        Assert-True (-not (Test-FileHasBom $fullPath)) "$($file.Path) must not gain a UTF-8 BOM."
        Assert-ExactText (($file.Expected) -join "`n") (Get-FileTextWithoutBom $fullPath) "$($file.Path) must change only the intended values."
    }

    # Named separately because a missing comment fails with a clearer message than a whole-file mismatch.
    $launchText = Get-FileTextWithoutBom (Join-Path $wtPath '.vscode\launch.json')
    foreach ($comment in @(
        '// internalConsole is required for serverReadyAction: VS Code only scans the Debug',
        '// Keep the UI debugger on an isolated Chrome profile. Reusing the default profile'
    )) {
        Assert-True ($launchText.Contains($comment)) "launch.json must keep the comment '$comment'."
    }

    # The two generated dev configs are gitignored and written whole, but must not gain a BOM either.
    Assert-True (-not (Test-FileHasBom $backendDev)) 'The generated backend dev config must not carry a BOM.'
    Assert-True (-not (Test-FileHasBom $frontendDev)) 'The generated frontend dev config must not carry a BOM.'

    # Running setup a second time must produce byte-identical files, BOM state included.
    $before = @{}
    foreach ($file in $rewritten) { $before[$file.Path] = Get-FileByteHash (Join-Path $wtPath $file.Path) }
    & $setupScript -RepoRoot $wtPath -Quiet
    foreach ($file in $rewritten) {
        Assert-ExactText $before[$file.Path] (Get-FileByteHash (Join-Path $wtPath $file.Path)) "$($file.Path) must be byte-identical after a second setup run."
    }
} finally {
    Remove-TempTree $repo
}

# --- backlog 048: a file that already had a BOM keeps it ---
# Without this case, a Read-JsoncFile that strips the BOM and never puts it back would pass
# every other assertion above.
$repo = New-TempMainCheckout -BackendAppSettingsWithBom
try {
    $wtPath = Add-TestWorktree -RepoDir $repo -BranchName 'feat-bom'
    & $setupScript -RepoRoot $wtPath -Quiet

    $manifestPath = Join-Path $wtPath 'scripts\.env.worktree'
    $uiUrl = 'http://localhost:' + (Get-ManifestPort $manifestPath 'AHKFLOW_UI_PORT')
    $dbName = Get-ManifestPort $manifestPath 'AHKFLOW_DB_NAME'
    $appSettingsPath = Join-Path $wtPath 'src\Backend\AHKFlowApp.API\appsettings.json'

    Assert-True (Test-FileHasBom $appSettingsPath) 'A file that already had a BOM must keep it.'
    Assert-ExactText ((Get-ExpectedBackendAppSettings -UiUrl $uiUrl -DbName $dbName) -join "`n") `
        (Get-FileTextWithoutBom $appSettingsPath) 'The BOM file must change only the intended values.'

    # A second run must not drop the BOM either, which only a byte comparison can prove.
    $bomHashBefore = Get-FileByteHash $appSettingsPath
    & $setupScript -RepoRoot $wtPath -Quiet
    Assert-True (Test-FileHasBom $appSettingsPath) 'A second run must not drop an existing BOM.'
    Assert-ExactText $bomHashBefore (Get-FileByteHash $appSettingsPath) 'The BOM file must be byte-identical after a second setup run.'
} finally {
    Remove-TempTree $repo
}

# --- backlog 073: the manifest records which backlog item this worktree serves ---
# The plan guard reads this key at removal time. By then the folder may already be renamed, and
# the slug match already misses for at least one live worktree, so the number is captured once
# here, at creation, while both names still exist.
$repo = New-TempMainCheckout
try {
    # The item number is derived by matching the worktree slug against the backlog file name.
    Write-SeedFile (Join-Path $repo 'backlog\073-planguard-probe.md') @('# 073 - planguard probe')
    Invoke-TestGit $repo @('add', '-A') | Out-Null
    Invoke-TestGit $repo @('commit', '-m', 'seed backlog item') | Out-Null

    $wtPath = Add-TestWorktree -RepoDir $repo -BranchName 'planguard-probe'
    & $setupScript -RepoRoot $wtPath -Quiet

    $manifestPath = Join-Path $wtPath 'scripts\.env.worktree'
    $manifestText = Get-Content -Raw -LiteralPath $manifestPath
    Assert-True ($manifestText -match '(?m)^AHKFLOW_BACKLOG_ITEM=') 'The manifest must carry AHKFLOW_BACKLOG_ITEM'
    Assert-Equal '073' (Get-ManifestPort $manifestPath 'AHKFLOW_BACKLOG_ITEM') 'The manifest must record the matching item number.'

    # A second run must not change the recorded number.
    & $setupScript -RepoRoot $wtPath -Quiet
    Assert-Equal '073' (Get-ManifestPort $manifestPath 'AHKFLOW_BACKLOG_ITEM') 'A second setup run must keep the recorded item number.'
} finally {
    Remove-TempTree $repo
}

# --- backlog 073: a worktree with no matching backlog item still gets the key, left empty ---
# An absent key and an empty key mean different things to the plan guard: empty says "nothing to
# judge", absent would be a worktree the setup script never touched.
$repo = New-TempMainCheckout
try {
    $wtPath = Add-TestWorktree -RepoDir $repo -BranchName 'no-item-here'
    & $setupScript -RepoRoot $wtPath -Quiet

    $manifestText = Get-Content -Raw -LiteralPath (Join-Path $wtPath 'scripts\.env.worktree')
    Assert-True ($manifestText -match '(?m)^AHKFLOW_BACKLOG_ITEM=\s*$') 'A worktree with no backlog item records an empty value.'
} finally {
    Remove-TempTree $repo
}

# --- backlog 073 review: filing the item after the worktree exists records its number ---
# The documented intake order creates the worktree first and files the backlog item inside it, so
# setup always runs before the item exists. The number therefore has to be recorded when the item
# is filed. Without that, every normally created worktree keeps the empty value setup wrote and
# the plan guard has nothing to judge.
$repo = New-TempMainCheckout
try {
    Write-SeedFile (Join-Path $repo 'backlog\000-backlog-item-template.md') @('# 000 - template', '', '- **Stage**: 0-intake')
    Invoke-TestGit $repo @('add', '-A') | Out-Null
    Invoke-TestGit $repo @('commit', '-m', 'seed backlog template') | Out-Null

    $wtPath = Add-TestWorktree -RepoDir $repo -BranchName 'late-item'
    & $setupScript -RepoRoot $wtPath -Quiet

    $manifestPath = Join-Path $wtPath 'scripts\.env.worktree'
    $beforeText = Get-Content -Raw -LiteralPath $manifestPath
    Assert-True ($beforeText -match '(?m)^AHKFLOW_BACKLOG_ITEM=\s*$') 'Before the item is filed the recorded value is empty.'

    Invoke-NewBacklogItem -Title 'late item' -BacklogRoot (Join-Path $wtPath 'backlog')

    $created = @(Get-ChildItem -LiteralPath (Join-Path $wtPath 'backlog') -Filter '*-late-item.md' -File)
    Assert-Equal 1 $created.Count 'new-backlog-item.ps1 wrote exactly one item file.'
    $expectedNumber = $created[0].BaseName.Substring(0, 3)
    Assert-Equal $expectedNumber (Get-ManifestPort $manifestPath 'AHKFLOW_BACKLOG_ITEM') `
        'Filing a backlog item inside a worktree records its number in the manifest.'

    # Filing is the statement "this worktree serves this item", so the newest filing wins. Keeping
    # the older value is what let a same-slug item in backlog/done bind the worktree to a plan that
    # was never this worktree's.
    Invoke-NewBacklogItem -Title 'second item' -BacklogRoot (Join-Path $wtPath 'backlog')
    $second = @(Get-ChildItem -LiteralPath (Join-Path $wtPath 'backlog') -Filter '*-second-item.md' -File)
    Assert-Equal 1 $second.Count 'The second filing wrote exactly one item file.'
    Assert-Equal $second[0].BaseName.Substring(0, 3) (Get-ManifestPort $manifestPath 'AHKFLOW_BACKLOG_ITEM') `
        'The most recent filing owns the recorded item number.'
} finally {
    Remove-TempTree $repo
}

# --- backlog 073 review: a manifest that cannot be written fails the filing command ---
# A warning was not enough. An empty recorded value ALLOWS removal, so a manifest another process
# held turned a silent warning into a worktree the plan guard would never judge.
$repo = New-TempMainCheckout
try {
    Write-SeedFile (Join-Path $repo 'backlog\000-backlog-item-template.md') @('# 000 - template', '', '- **Stage**: 0-intake')
    Invoke-TestGit $repo @('add', '-A') | Out-Null
    Invoke-TestGit $repo @('commit', '-m', 'seed backlog template') | Out-Null

    $wtPath = Add-TestWorktree -RepoDir $repo -BranchName 'held-manifest'
    & $setupScript -RepoRoot $wtPath -Quiet

    $manifestPath = Join-Path $wtPath 'scripts\.env.worktree'
    $held = [System.IO.File]::Open($manifestPath, 'Open', 'ReadWrite', 'None')
    try {
        $exitCode = Invoke-NewBacklogItem -Title 'held manifest' -BacklogRoot (Join-Path $wtPath 'backlog') -AllowFailure
        Assert-True ($exitCode -ne 0) 'Filing must fail when the item number cannot be recorded.'
    } finally {
        $held.Dispose()
    }

    # The item file is still written. Losing the number is the failure, not losing the item.
    Assert-Equal 1 (@(Get-ChildItem -LiteralPath (Join-Path $wtPath 'backlog') -Filter '*-held-manifest.md' -File)).Count `
        'The backlog item file is written even when the manifest update fails.'

    # Once the holder lets go, filing again records the number.
    Invoke-NewBacklogItem -Title 'retry manifest' -BacklogRoot (Join-Path $wtPath 'backlog')
    $retry = @(Get-ChildItem -LiteralPath (Join-Path $wtPath 'backlog') -Filter '*-retry-manifest.md' -File)
    Assert-Equal $retry[0].BaseName.Substring(0, 3) (Get-ManifestPort $manifestPath 'AHKFLOW_BACKLOG_ITEM') `
        'Filing records the number once the manifest can be written.'
} finally {
    Remove-TempTree $repo
}

# --- backlog 073 review: a finished item with the same title must not bind the worktree ---
# Creation-time derivation matched the folder slug against backlog/, backlog/done and
# backlog/blocked. Reusing a title therefore recorded a completed item's number, and the guard
# then judged that old item's plan instead of this worktree's.
$repo = New-TempMainCheckout
try {
    Write-SeedFile (Join-Path $repo 'backlog\000-backlog-item-template.md') @('# 000 - template', '', '- **Stage**: 0-intake')
    Write-SeedFile (Join-Path $repo 'backlog\done\050-late-item.md') @('# 050 - late item')
    Invoke-TestGit $repo @('add', '-A') | Out-Null
    Invoke-TestGit $repo @('commit', '-m', 'seed a finished item with the same title') | Out-Null

    $wtPath = Add-TestWorktree -RepoDir $repo -BranchName 'late-item'
    & $setupScript -RepoRoot $wtPath -Quiet

    $manifestPath = Join-Path $wtPath 'scripts\.env.worktree'
    Assert-True ((Get-Content -Raw -LiteralPath $manifestPath) -match '(?m)^AHKFLOW_BACKLOG_ITEM=\s*$') `
        'A finished item with the same slug must not be recorded as this worktree''s item.'

    Invoke-NewBacklogItem -Title 'late item' -BacklogRoot (Join-Path $wtPath 'backlog')
    $created = @(Get-ChildItem -LiteralPath (Join-Path $wtPath 'backlog') -Filter '*-late-item.md' -File)
    Assert-Equal 1 $created.Count 'The new item was filed in backlog/.'
    $newNumber = $created[0].BaseName.Substring(0, 3)
    Assert-True ($newNumber -ne '050') "The new item must not reuse 050, got $newNumber"
    Assert-Equal $newNumber (Get-ManifestPort $manifestPath 'AHKFLOW_BACKLOG_ITEM') `
        'The manifest records the number of the item actually filed here.'
} finally {
    Remove-TempTree $repo
}

# An open item with the same slug is a pickup, not a collision: that number is the right one.
$repo = New-TempMainCheckout
try {
    Write-SeedFile (Join-Path $repo 'backlog\051-open-item.md') @('# 051 - open item')
    Invoke-TestGit $repo @('add', '-A') | Out-Null
    Invoke-TestGit $repo @('commit', '-m', 'seed an open item') | Out-Null

    $wtPath = Add-TestWorktree -RepoDir $repo -BranchName 'open-item'
    & $setupScript -RepoRoot $wtPath -Quiet
    Assert-Equal '051' (Get-ManifestPort (Join-Path $wtPath 'scripts\.env.worktree') 'AHKFLOW_BACKLOG_ITEM') `
        'Picking up an open item still records its number at creation.'
} finally {
    Remove-TempTree $repo
}

# --- backlog 073 review: setup re-derives a recorded value that is still empty ---
# Setup runs again on the reuse path. An empty value is not an answer worth keeping when the
# backlog item has appeared in the meantime.
$repo = New-TempMainCheckout
try {
    $wtPath = Add-TestWorktree -RepoDir $repo -BranchName 'planguard-late'
    & $setupScript -RepoRoot $wtPath -Quiet

    $manifestPath = Join-Path $wtPath 'scripts\.env.worktree'
    Assert-True ((Get-Content -Raw -LiteralPath $manifestPath) -match '(?m)^AHKFLOW_BACKLOG_ITEM=\s*$') `
        'No matching item yet, so the recorded value is empty.'

    Write-SeedFile (Join-Path $repo 'backlog\074-planguard-late.md') @('# 074 - planguard late')
    & $setupScript -RepoRoot $wtPath -Quiet
    Assert-Equal '074' (Get-ManifestPort $manifestPath 'AHKFLOW_BACKLOG_ITEM') `
        'A later setup run fills in a number that was empty before.'
} finally {
    Remove-TempTree $repo
}

# --- a suffixed item number is recorded, not dropped ---
# A collision is settled by suffixing a number, so 022b is a real shape. The derivation matched the
# file and then failed a three-digit-only pattern, so it recorded an empty value. An empty recorded
# number makes the plan guard allow removal with no check at all: the guard switches itself off for
# that worktree, and never says so.
$repo = New-TempMainCheckout
try {
    Write-SeedFile (Join-Path $repo 'backlog\022b-suffixed-item.md') @('# 022b - suffixed item')
    Invoke-TestGit $repo @('add', '-A') | Out-Null
    Invoke-TestGit $repo @('commit', '-m', 'seed a suffixed open item') | Out-Null

    $wtPath = Add-TestWorktree -RepoDir $repo -BranchName 'suffixed-item'
    & $setupScript -RepoRoot $wtPath -Quiet
    Assert-Equal '022b' (Get-ManifestPort (Join-Path $wtPath 'scripts\.env.worktree') 'AHKFLOW_BACKLOG_ITEM') `
        'A suffixed item number is recorded in full, not dropped.'
} finally {
    Remove-TempTree $repo
}

# --- backlog 238: the error names a git that gives no answer ---
# On CI this Suite once ended with "You cannot call a method on a null-valued expression." and
# nothing else, because the setup called .Trim() on the output of a git that printed nothing.
#
# Returns the error of one setup run. With -SilentCommand, a 'git' function stands in front of the
# real git. It passes every call through, except one: there it prints nothing and sets exit code -1,
# which is what PowerShell sees when another process ends git.
function Get-SetupError {
    param([string] $RepoRoot, [string] $SilentCommand = '', [int] $SilentCall = 0)

    if ($SilentCommand) {
        $silentGit = @{
            Exe  = (Get-Command git -CommandType Application | Select-Object -First 1).Source
            Seen = 0
        }
        function git {
            if (($args -join ' ').EndsWith($SilentCommand)) {
                $silentGit.Seen++
                if ($silentGit.Seen -eq $SilentCall) { $global:LASTEXITCODE = -1; return }
            }
            & $silentGit.Exe @args
        }
    }

    try { & $setupScript -RepoRoot $RepoRoot -Quiet } catch { return $_.Exception.Message }
    return '(no error)'
}

# Every row stops before the manifest is written, so one worktree serves them all.
$repo = New-TempMainCheckout
try {
    $wtPath = Add-TestWorktree -RepoDir $repo -BranchName 'silent-git'
    foreach ($row in @(
            @('rev-parse --git-dir', 1),
            @('rev-parse --git-common-dir', 1),
            @('worktree list --porcelain', 1),
            # The first call names the database, the second one the Compose project.
            @('rev-parse --abbrev-ref HEAD', 1),
            @('rev-parse --abbrev-ref HEAD', 2))) {
        $command, $call = $row
        $message = Get-SetupError -RepoRoot $wtPath -SilentCommand $command -SilentCall $call
        Assert-True ($message.Contains("$command' printed nothing. Exit code: -1. Error text: (none)")) "Silent '$command', call $call. Got: $message"
    }
} finally {
    Remove-TempTree $repo
}

# The answers a silent git does not cover. On Windows PowerShell 5.1 an empty line of git's error text
# arrives as the name of a type. The stand-in sends that name, so CI, which runs PowerShell 7, checks
# it too.
function Get-GitOutputResult {
    param([string[]] $FakeError, [string] $FakeOutput, [int] $FakeExitCode)

    . (Join-Path $repoRoot 'scripts\worktree-git.common.ps1')
    function git {
        foreach ($line in $FakeError) { Write-Error $line }
        if ($FakeOutput) { $FakeOutput }
        $global:LASTEXITCODE = $FakeExitCode
    }
    try { return (Get-GitOutput -Arguments 'probe') } catch { return "threw: $($_.Exception.Message)" }
}

$result = Get-GitOutputResult -FakeError 'warning: slow' -FakeOutput 'answer' -FakeExitCode 0
Assert-ExactText 'answer' $result 'A warning does not hide an answer.'
$result = Get-GitOutputResult -FakeError 'fatal: broken' -FakeOutput 'half an answer' -FakeExitCode 5
Assert-ExactText "threw: 'git probe' failed. Exit code: 5. Error text: fatal: broken" $result 'Half an answer from a failed git is not used.'
$result = Get-GitOutputResult -FakeError 'one', 'System.Management.Automation.RemoteException', 'three' -FakeExitCode 3
Assert-ExactText "threw: 'git probe' printed nothing. Exit code: 3. Error text: one`n`nthree" $result 'An empty line in the error text stays empty.'

# The real git, because a stand-in cannot prove that git's own error text comes through.
$noRepo = Join-Path ([System.IO.Path]::GetTempPath()) ('wtsetup-' + [guid]::NewGuid().ToString('N').Substring(0, 8) + '/no-repo')
New-Item -ItemType Directory -Path $noRepo -Force | Out-Null
try {
    $message = Get-SetupError -RepoRoot $noRepo
    Assert-True ($message.Contains("rev-parse --git-dir' printed nothing. Exit code: 128. Error text: ")) "A folder with no repository. Got: $message"

    # The words depend on the computer: git can be translated, and GIT_TRACE adds lines. So git itself
    # says what to look for.
    $gitLines = @(& { $ErrorActionPreference = 'Continue'; & git -C $noRepo rev-parse --git-dir 2>&1 } | ForEach-Object { "$_".Trim() })
    $found = @($gitLines | Where-Object { $_ -and $message.Contains($_) })
    Assert-True ($found.Count -gt 0) "The message holds no line of git's error text. Git: $($gitLines -join ' | '). Got: $message"
} finally {
    Remove-TempTree $noRepo
}

Write-Host 'Worktree local-dev setup no-auth tests passed.'
