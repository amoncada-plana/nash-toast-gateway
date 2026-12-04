#Requires -Version 5.1
#Requires -RunAsAdministrator
<#
.SYNOPSIS
    Adds, replaces, removes or lists secrets in the gateway's DPAPI-protected secrets file (D-35).

.DESCRIPTION
    Run ON THE TARGET SERVER (SANDBOX-QA or PROD) by an administrator. Values are typed at a SecureString prompt,
    never passed on the command line, so they do not land in shell history or process listings. The file is
    encrypted with machine-scope DPAPI plus the gateway entropy, so it can be decrypted only on this server, and
    only by the identities granted on its folder by Set-SecretsAcl.ps1. Run Set-SecretsAcl.ps1 first.

    Keys use .NET configuration syntax, e.g. 'NConnect:ClientSecret' (see docs/secrets-runbook.md for the list).
    After a change, recycle the IIS app pool and restart the Workers service: secrets are read at startup.

.EXAMPLE
    .\Set-GatewaySecret.ps1 -Key 'NConnect:ClientSecret'

.EXAMPLE
    .\Set-GatewaySecret.ps1 -Key 'NConnect:ClientSecret' -Remove

.EXAMPLE
    .\Set-GatewaySecret.ps1 -List
#>
[CmdletBinding(DefaultParameterSetName = 'Set')]
param(
    [Parameter(Mandatory = $true, ParameterSetName = 'Set', Position = 0)]
    [Parameter(Mandatory = $true, ParameterSetName = 'Remove', Position = 0)]
    [ValidatePattern('^[A-Za-z0-9_.-]+(:[A-Za-z0-9_.-]+)*$')]
    [string] $Key,

    [Parameter(Mandatory = $true, ParameterSetName = 'Remove')]
    [switch] $Remove,

    [Parameter(Mandatory = $true, ParameterSetName = 'List')]
    [switch] $List,

    [string] $Path = 'D:\PlanaGateway\config\secrets.dpapi'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Security

# Must match DpapiSecretsFile.Entropy in src/Plana.Toast.Gateway.Infrastructure/Configuration/DpapiSecretsFile.cs.
$entropy = [Text.Encoding]::UTF8.GetBytes('Plana.Toast.Gateway.Secrets.v1')
$scope = [Security.Cryptography.DataProtectionScope]::LocalMachine

function Read-SecretsMap {
    param([string] $FilePath)

    $map = [ordered]@{}   # case-insensitive, like .NET configuration keys
    if (-not (Test-Path -LiteralPath $FilePath)) {
        return , $map
    }

    $plain = [Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($FilePath), $entropy, $scope)
    try {
        $object = ConvertFrom-Json -InputObject ([Text.Encoding]::UTF8.GetString($plain))
        foreach ($property in $object.PSObject.Properties) {
            if ($property.Value -is [PSCustomObject] -or $property.Value -is [array]) {
                throw "Key '$($property.Name)' holds a nested value. This script manages flat 'Section:Key' entries only."
            }
            $map[$property.Name] = [string] $property.Value
        }
    }
    finally {
        [Array]::Clear($plain, 0, $plain.Length)
    }
    return , $map
}

function Write-SecretsMap {
    param([string] $FilePath, [System.Collections.Specialized.OrderedDictionary] $Map)

    $directory = Split-Path -Parent $FilePath
    if (-not (Test-Path -LiteralPath $directory)) {
        throw "Folder '$directory' does not exist. Run Set-SecretsAcl.ps1 first."
    }

    $plain = [Text.Encoding]::UTF8.GetBytes((ConvertTo-Json -InputObject $Map -Compress))
    try {
        $cipher = [Security.Cryptography.ProtectedData]::Protect($plain, $entropy, $scope)
    }
    finally {
        [Array]::Clear($plain, 0, $plain.Length)
    }

    # Write next to the target (inherits the folder ACL), then replace it in one step.
    $temporary = "$FilePath.tmp"
    [IO.File]::WriteAllBytes($temporary, $cipher)
    Move-Item -LiteralPath $temporary -Destination $FilePath -Force
}

function Read-SecretValue {
    param([string] $Name)

    $first = Read-Host -AsSecureString -Prompt "Value for '$Name'"
    $second = Read-Host -AsSecureString -Prompt 'Confirm value'

    $values = foreach ($secure in @($first, $second)) {
        $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
        try { [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr) }
        finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr) }
    }

    if ([string]::IsNullOrEmpty($values[0])) { throw 'Empty value. Use -Remove to delete a key.' }
    if ($values[0] -cne $values[1]) { throw 'Values do not match. Nothing was changed.' }
    return $values[0]
}

$map = Read-SecretsMap -FilePath $Path

switch ($PSCmdlet.ParameterSetName) {
    'List' {
        if ($map.Count -eq 0) { Write-Host "No secrets in '$Path'." }
        # Key names only; values are never printed.
        $map.Keys | Sort-Object | ForEach-Object { Write-Host $_ }
    }
    'Remove' {
        if (-not $map.Contains($Key)) { throw "Key '$Key' is not in '$Path'." }
        $map.Remove($Key)
        Write-SecretsMap -FilePath $Path -Map $map
        Write-Host "Removed '$Key'. Recycle the IIS app pool and restart the Workers service to apply."
    }
    'Set' {
        $action = if ($map.Contains($Key)) { 'Replaced' } else { 'Added' }
        $map[$Key] = Read-SecretValue -Name $Key
        Write-SecretsMap -FilePath $Path -Map $map
        Write-Host "$action '$Key'. Recycle the IIS app pool and restart the Workers service to apply."
    }
}
