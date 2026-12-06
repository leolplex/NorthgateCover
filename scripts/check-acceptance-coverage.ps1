<#
.SYNOPSIS
  Fails when a spec ID has no test (constitution Principle VII, design-for-verification).

.DESCRIPTION
  Extracts every FR-###, US#-AS#, EC-### and RC-## ID from each feature spec and looks for it
  in test names and traits (tests/backend/**/*.cs, src/frontend/src/**/*.spec.ts) and in the
  scenario datasets (tests/scenarios/*.json). An ID counts when written as-is (FR-005, in a
  trait or Angular title) or compact in a .NET test name (FR005, US1AS1).
  Compatible with Windows PowerShell 5.1 and PowerShell 7.

.EXAMPLE
  ./scripts/check-acceptance-coverage.ps1
  ./scripts/check-acceptance-coverage.ps1 -Spec especificacion/001-quote/spec.md
#>
[CmdletBinding()]
param(
    [string[]]$Spec
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot

if (-not $Spec) {
    $Spec = @(Get-ChildItem -Path (Join-Path $repoRoot 'especificacion') -Filter 'spec.md' -Recurse |
            ForEach-Object { $_.FullName })
}

$idPattern = '\b(FR-\d{3}|US\d+-AS\d+|EC-\d{3}|RC-\d{2})\b'

$evidenceFiles = @()
$evidenceFiles += Get-ChildItem -Path (Join-Path $repoRoot 'tests') -Include '*.cs', '*.json' -Recurse -File |
    Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' }
$frontendSrc = Join-Path $repoRoot 'src/frontend/src'
if (Test-Path $frontendSrc) {
    $evidenceFiles += Get-ChildItem -Path $frontendSrc -Filter '*.spec.ts' -Recurse -File
}

$evidence = ($evidenceFiles | ForEach-Object { [System.IO.File]::ReadAllText($_.FullName) }) -join "`n"

$missing = @()
$total = 0
foreach ($specFile in $Spec) {
    $text = [System.IO.File]::ReadAllText((Resolve-Path $specFile))
    $ids = @([regex]::Matches($text, $idPattern) | ForEach-Object { $_.Value } | Sort-Object -Unique)
    foreach ($id in $ids) {
        $total++
        $compact = $id -replace '-', ''
        $found = $evidence.Contains($id) -or ($evidence -match ('\b' + [regex]::Escape($compact) + '_'))
        if (-not $found) {
            $missing += "{0}: {1}" -f (Resolve-Path -Relative $specFile), $id
        }
    }
}

if ($missing.Count -gt 0) {
    Write-Output ("Acceptance coverage: {0} of {1} spec IDs have no test:" -f $missing.Count, $total)
    $missing | ForEach-Object { Write-Output "  $_" }
    exit 1
}

Write-Output ("Acceptance coverage: all {0} spec IDs have tests." -f $total)
exit 0
