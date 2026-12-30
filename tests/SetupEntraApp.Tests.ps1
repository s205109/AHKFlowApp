#Requires -Version 5.1
# Backlog 262. setup-entra-app.ps1 replaces the whole list of addresses that Microsoft may send a user to. An address
# that it forgets locks everybody out there. So this suite runs the real script, with a stand-in for az.

[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$script = Join-Path (Split-Path -Parent $PSScriptRoot) 'scripts/setup-entra-app.ps1'

function Assert-Equal([string[]] $Expected, [string[]] $Actual, [string] $Message) {
    $difference = Compare-Object @($Expected) @($Actual)
    if ($difference) { throw "$Message. Expected: $($Expected -join ', '). Actual: $($Actual -join ', ')" }
}

# The stand-in keeps the list of one app registration. A function wins over a program with the same name.
function global:az {
    $line = $args -join ' '
    $global:LASTEXITCODE = 0
    switch -Wildcard ($line) {
        'ad app list*' { return '{"appId":"app-id","id":"object-id"}' }
        'account show*' { return 'tenant-id' }
        'ad sp show*' { return '{"id":"sp-id"}' }
        'staticwebapp show*' { $global:LASTEXITCODE = 1; return }
        'ad app show*spa.redirectUris*' {
            if ($global:azReadFails) { $global:LASTEXITCODE = 1; return }
            if ($null -ne $global:azAnswer -and $global:azUpdates -eq 0) { return $global:azAnswer }
            return (ConvertTo-Json @($global:azUris) -Compress)
        }
        'ad app show*publicClient.redirectUris*' { return '["http://localhost"]' }
        'ad app show*isFallbackPublicClient*' { return 'true' }
        'ad app show*preAuthorizedApplications*' { return '[{"appId":"app-id","delegatedPermissionIds":["scope-id"]}]' }
        'ad app show*oauth2PermissionScopes*.id*' { return 'scope-id' }
        'ad app show*oauth2PermissionScopes*' { return '["access_as_user"]' }
        'rest*' {
            $body = Get-Content -LiteralPath ($args[-1].TrimStart('@')) -Raw | ConvertFrom-Json
            if ($body.PSObject.Properties['spa']) { $global:azUris = @($body.spa.redirectUris); $global:azUpdates++ }
        }
    }
}

function Invoke-Setup([string[]] $Registered, [hashtable] $Parameters) {
    $global:azUris = $Registered
    $global:azUpdates = 0
    & $script @Parameters -SkipDevNextSteps 6>$null | Out-Null
}

$local = 'http://localhost:5601/authentication'
$secure = 'https://localhost:7601/authentication'
$site = 'https://app.example.com/authentication'
$other = 'https://other.example.com/authentication/login-callback'

try {
    Invoke-Setup @() @{ Environment = 'dev' }
    Assert-Equal @("$local/login-callback", "$local/logout-callback", "$secure/login-callback", "$secure/logout-callback") `
        $global:azUris 'dev registers a login and a logout address for both ports'

    foreach ($environment in 'test', 'prod') {
        Invoke-Setup @("$local/login-callback", "$site/login-callback", $other) `
            @{ Environment = $environment; SwaHostname = 'app.example.com' }
        Assert-Equal @("$local/login-callback", "$local/logout-callback", "$site/login-callback", "$site/logout-callback", $other) `
            $global:azUris "$environment adds the logout addresses and keeps an address that it does not know"

        Invoke-Setup @("$local/login-callback", "$site/login-callback") @{ Environment = $environment }
        Assert-Equal @("$local/login-callback", "$local/logout-callback", "$site/login-callback") `
            $global:azUris "$environment keeps the login address of the site when az cannot find the host"
    }

    $global:azReadFails = $true
    $message = $null
    try { Invoke-Setup @("$site/login-callback") @{ Environment = 'prod'; SwaHostname = 'app.example.com' } }
    catch { $message = $_.Exception.Message }
    if ($message -notlike 'az ad app show failed*') { throw "A failed read must stop the script. Message: $message" }
    Assert-Equal @('0') @("$global:azUpdates") 'a failed read changes nothing'

    # az says that it succeeded, but the answer is not a list. Azure CLI prints [] for an empty list, and nothing for a
    # value that is not there.
    $global:azReadFails = $false
    foreach ($answer in '', 'null', 'not json', '{"a":1}', '["https://app.exam') {
        $global:azAnswer = $answer
        $message = $null
        try { Invoke-Setup @($other) @{ Environment = 'prod'; SwaHostname = 'app.example.com' } }
        catch { $message = $_.Exception.Message }
        if (-not $message) { throw "The answer '$answer' must stop the script." }
        Assert-Equal @('0') @("$global:azUpdates") "the answer '$answer' changes nothing"
    }
}
finally {
    Remove-Item function:global:az
    Remove-Variable azUris, azUpdates, azReadFails, azAnswer -Scope Global -ErrorAction SilentlyContinue
}

Write-Host 'SetupEntraApp.Tests.ps1 passed.'
