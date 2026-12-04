#Requires -Version 5.1
#Requires -RunAsAdministrator
<#
.SYNOPSIS
    Creates the gateway secrets folder and restricts it to the identities that run the gateway (D-35).

.DESCRIPTION
    Run once per server (SANDBOX-QA, PROD), after the IIS app pool and the Workers Windows Service exist and before
    Set-GatewaySecret.ps1. The folder gets a protected ACL (no inherited entries):
      - Administrators and SYSTEM: full control
      - the IIS app pool identity and the Workers service identity: read
    Files created in the folder inherit this ACL. The script fails if an identity does not resolve, so a typo in an
    app pool or service name never leaves the file readable by the wrong account.

.EXAMPLE
    .\Set-SecretsAcl.ps1 -AppPoolName 'PlanaToastGateway' -ServiceName 'PlanaToastGatewayWorkers'

.EXAMPLE
    .\Set-SecretsAcl.ps1 -AdditionalReaders 'DOMAIN\svc-gateway$'
#>
[CmdletBinding()]
param(
    [string] $Directory = 'D:\PlanaGateway\config',
    [string] $AppPoolName = 'PlanaToastGateway',
    [string] $ServiceName = 'PlanaToastGatewayWorkers',
    [string[]] $AdditionalReaders = @()
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Resolve-Sid {
    param([string] $Account)
    try {
        return (New-Object Security.Principal.NTAccount($Account)).Translate([Security.Principal.SecurityIdentifier])
    }
    catch {
        throw "Identity '$Account' could not be resolved. Create the app pool / service first or fix the name."
    }
}

$readers = @("IIS AppPool\$AppPoolName", "NT SERVICE\$ServiceName") + $AdditionalReaders
$readerSids = $readers | ForEach-Object { Resolve-Sid -Account $_ }

if (-not (Test-Path -LiteralPath $Directory)) {
    New-Item -ItemType Directory -Path $Directory | Out-Null
}

$inherit = [Security.AccessControl.InheritanceFlags]'ContainerInherit, ObjectInherit'
$propagation = [Security.AccessControl.PropagationFlags]::None
$allow = [Security.AccessControl.AccessControlType]::Allow

$acl = New-Object Security.AccessControl.DirectorySecurity
$acl.SetAccessRuleProtection($true, $false)   # drop inherited entries (e.g. BUILTIN\Users)

$administrators = New-Object Security.Principal.SecurityIdentifier('S-1-5-32-544')
$system = New-Object Security.Principal.SecurityIdentifier('S-1-5-18')
foreach ($sid in @($administrators, $system)) {
    $acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule($sid, 'FullControl', $inherit, $propagation, $allow)))
}
foreach ($sid in $readerSids) {
    $acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule($sid, 'Read', $inherit, $propagation, $allow)))
}

Set-Acl -LiteralPath $Directory -AclObject $acl

Write-Host "ACL applied to '$Directory':"
(Get-Acl -LiteralPath $Directory).Access |
    Select-Object IdentityReference, FileSystemRights, IsInherited |
    Format-Table -AutoSize | Out-String | Write-Host
