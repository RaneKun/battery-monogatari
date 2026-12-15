<#
.SYNOPSIS
    Checks dossier and report files under samples/ before they are committed.
.DESCRIPTION
    Fails when a file is larger than 1 MB, when a .json file does not parse, or when the text contains a
    user-profile or drive-letter path, a MAC-like string or a GUID (Handbook 5.8, TDD 17.2). The dossier
    schema check is added together with the schema in milestone C0.
.PARAMETER Path
    A folder or a file to scan. Defaults to the samples folder of this repository.
#>
[CmdletBinding()]
param(
    [string]$Path = (Join-Path (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)) 'samples')
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$maxBytes = 1MB
$patterns = [ordered]@{
    'drive-letter path' = '(?i)\b[a-z]:(\\{1,2}|/(users|windows|program files))'
    'user-profile path' = '(?i)(\\{1,2}|/)users(\\{1,2}|/)[^\\/"\s]+'
    'Linux home path'   = '(?i)/home/[a-z0-9._-]+'
    'MAC-like string'   = '(?i)\b([0-9a-f]{2}[:-]){5}[0-9a-f]{2}\b'
    'GUID'              = '(?i)\b[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\b'
}

if (-not (Test-Path -LiteralPath $Path)) {
    Write-Error "Path not found: $Path"
}

$files = @(Get-ChildItem -LiteralPath $Path -Recurse -File | Where-Object { $_.Extension -in '.json', '.xml' })

$failures = 0
foreach ($file in $files) {
    $name = $file.FullName
    if ($file.Length -gt $maxBytes) {
        Write-Host "::error file=$name::File is larger than 1 MB ($($file.Length) bytes)."
        $failures++
        continue
    }
    $text = Get-Content -LiteralPath $name -Raw -Encoding utf8
    if ($file.Extension -eq '.json') {
        try {
            $null = $text | ConvertFrom-Json -ErrorAction Stop
        }
        catch {
            Write-Host "::error file=$name::Not valid JSON: $($_.Exception.Message)"
            $failures++
            continue
        }
    }
    foreach ($label in $patterns.Keys) {
        $match = [regex]::Match($text, $patterns[$label])
        if ($match.Success) {
            Write-Host "::error file=$name::Found a $label ('$($match.Value)')."
            $failures++
        }
    }
}

Write-Host "Scanned $($files.Count) file(s); $failures problem(s)."
if ($failures -gt 0) {
    exit 1
}
