<#
.SYNOPSIS
    Restores, formats, builds and tests the solution the way CI does.
.PARAMETER Locked
    Restore with --locked-mode, as CI does. Needs committed packages.lock.json files.
#>
[CmdletBinding()]
param(
    [switch]$Locked
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Invoke-Step {
    param(
        [Parameter(Mandatory)][string]$Name,
        [Parameter(Mandatory)][scriptblock]$Command
    )
    Write-Host "==> $Name"
    & $Command
    if ($LASTEXITCODE -ne 0) {
        throw "$Name failed with exit code $LASTEXITCODE"
    }
}

$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
Push-Location $root
try {
    Invoke-Step 'SDK version' { dotnet --version }
    if ($Locked) {
        Invoke-Step 'Restore (locked)' { dotnet restore Monogatari.slnx --locked-mode -p:ContinuousIntegrationBuild=true }
    }
    else {
        Invoke-Step 'Restore' { dotnet restore Monogatari.slnx }
    }
    Invoke-Step 'Format check' { dotnet format Monogatari.slnx --verify-no-changes --no-restore }
    Invoke-Step 'Build' { dotnet build Monogatari.slnx -c Release --no-restore -p:ContinuousIntegrationBuild=true }
    Invoke-Step 'Test' { dotnet test --solution Monogatari.slnx -c Release --no-build }
    Write-Host 'All steps passed.'
}
finally {
    Pop-Location
}
