<#
.SYNOPSIS
    Publishes the Probe and zips it the way the release workflow does, so you can try it before tagging.
.PARAMETER Rid
    The runtime identifier, win-x64 or win-arm64.
.PARAMETER Version
    The text used in the zip name. Defaults to "local".
#>
[CmdletBinding()]
param(
    [ValidateSet('win-x64', 'win-arm64')]
    [string]$Rid = 'win-x64',
    [string]$Version = 'local'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
Push-Location $root
try {
    $output = "artifacts/publish/probe-$Rid"
    dotnet publish src/Monogatari.Probe/Monogatari.Probe.csproj -c Release -r $Rid --self-contained -p:ContinuousIntegrationBuild=true -o $output
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed with exit code $LASTEXITCODE"
    }

    $zip = "artifacts/BatteryMonogatari-probe-$Version-$Rid.zip"
    if (Test-Path -LiteralPath $zip) {
        Remove-Item -LiteralPath $zip
    }
    Compress-Archive -Path "$output/*" -DestinationPath $zip
    (Get-FileHash $zip -Algorithm SHA256).Hash | Out-File "$zip.sha256"
    Write-Host "Wrote $zip and $zip.sha256"
}
finally {
    Pop-Location
}
