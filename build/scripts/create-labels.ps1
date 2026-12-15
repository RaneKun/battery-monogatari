<#
.SYNOPSIS
    Creates or updates the repository labels with the GitHub CLI (gh).
.DESCRIPTION
    Run once after the repository exists, signed in with `gh auth login`. Labels of the form device:<oem>
    are created as needed when the first device report for that maker arrives.
#>
[CmdletBinding()]
param(
    [string]$Repo = 'RaneKun/battery-monogatari'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$labels = @(
    @{ Name = 'area:app'; Color = '1d76db'; Description = 'Application shell and UI' }
    @{ Name = 'area:providers'; Color = '1d76db'; Description = 'Battery and power providers' }
    @{ Name = 'area:storage'; Color = '1d76db'; Description = 'History database and retention' }
    @{ Name = 'area:reports'; Color = '1d76db'; Description = 'powercfg reports and the viewer' }
    @{ Name = 'area:themes'; Color = '1d76db'; Description = 'Theme engine and themes' }
    @{ Name = 'area:docs'; Color = '1d76db'; Description = 'Documentation' }
    @{ Name = 'area:ci'; Color = '1d76db'; Description = 'Build, CI and releases' }
    @{ Name = 'type:bug'; Color = 'd73a4a'; Description = 'Something is broken' }
    @{ Name = 'type:device-report'; Color = '0e8a16'; Description = 'A device dossier from a user' }
    @{ Name = 'type:feature'; Color = 'a2eeef'; Description = 'A new capability' }
    @{ Name = 'type:question'; Color = 'd876e3'; Description = 'A question' }
    @{ Name = 'priority:high'; Color = 'b60205'; Description = 'Do soon' }
    @{ Name = 'priority:normal'; Color = 'fbca04'; Description = 'Default' }
    @{ Name = 'priority:low'; Color = 'c5def5'; Description = 'When there is time' }
    @{ Name = 'needs-triage'; Color = 'ededed'; Description = 'Not looked at yet' }
    @{ Name = 'needs-dossier'; Color = 'ededed'; Description = 'A device dossier or Windows build is missing' }
    @{ Name = 'good first issue'; Color = '7057ff'; Description = 'Small, well-scoped work for a new contributor' }
    @{ Name = 'help wanted'; Color = '008672'; Description = 'Maintainer would welcome help' }
)

foreach ($label in $labels) {
    gh label create $label.Name --repo $Repo --color $label.Color --description $label.Description --force
    if ($LASTEXITCODE -ne 0) {
        throw "Creating label $($label.Name) failed with exit code $LASTEXITCODE"
    }
}
Write-Host "Created or updated $($labels.Count) labels in $Repo."
