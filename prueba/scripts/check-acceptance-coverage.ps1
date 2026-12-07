<#
.SYNOPSIS
  Fails when a spec ID has no test (constitution Principle VII, design-for-verification).

.DESCRIPTION
  Extracts every FR-###, US#-AS#, EC-### and RC-## ID from each feature spec and looks for it
  in test names and traits (tests/backend/**/*.cs, src/frontend/src/**/*.spec.ts) and in the
  scenario datasets (tests/scenarios/*.json) that some test reads. Success criteria (SC-) are
  outcomes checked by the tests and reviews above, not IDs a single test can carry, so they are
  not matched.

  Feature 001 (especificacion/001-*): an ID counts when written as-is (FR-005, in a trait or
  Angular title) or compact in a .NET test name (FR005, US1AS1).
  Features 002 and later (especificacion/NNN-*): IDs collide with 001's, so an ID counts only
  when the evidence carries it qualified with the feature number: 002:FR-008.
  An ID written in a spec with another feature's prefix (001:EC-008) is a cross-reference, not
  one of that spec's IDs, and is skipped.
  A spec whose header says **Status**: Draft is reported as in progress and not enforced, so
  pushes stay green while it is built; any other status is enforced.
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

# An optional NNN: prefix is captured so cross-references to other features can be skipped.
$idPattern = '(?<![\w:])(?:(\d{3}):)?(FR-\d{3}|US\d+-AS\d+|EC-\d{3}|RC-\d{2})\b'

$testFiles = @()
$testFiles += Get-ChildItem -Path (Join-Path $repoRoot 'tests') -Filter '*.cs' -Recurse -File |
    Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' }
$frontendSrc = Join-Path $repoRoot 'src/frontend/src'
if (Test-Path $frontendSrc) {
    $testFiles += Get-ChildItem -Path $frontendSrc -Filter '*.spec.ts' -Recurse -File
}
$testCode = ($testFiles | ForEach-Object { [System.IO.File]::ReadAllText($_.FullName) }) -join "`n"

# A scenario dataset is evidence only while some test reads it, found by its file name in test
# code; otherwise IDs left in a dataset whose test was deleted would still count as covered.
$datasets = @(Get-ChildItem -Path (Join-Path $repoRoot 'tests') -Filter '*.json' -Recurse -File |
        Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' -and $testCode.Contains($_.Name) })
$evidence = (@($testCode) + @($datasets | ForEach-Object { [System.IO.File]::ReadAllText($_.FullName) })) -join "`n"

$missing = @()
$total = 0
$failed = $false
foreach ($specFile in $Spec) {
    $specPath = (Resolve-Path $specFile).Path
    $relative = Resolve-Path -Relative $specPath
    $feature = [regex]::Match((Split-Path -Leaf (Split-Path -Parent $specPath)), '^(\d{3})-').Groups[1].Value
    $text = [System.IO.File]::ReadAllText($specPath)
    $qualified = $feature -and ([int]$feature -ge 2)

    $ids = @([regex]::Matches($text, $idPattern) |
            Where-Object { -not $_.Groups[1].Success -or $_.Groups[1].Value -eq $feature } |
            ForEach-Object { $_.Groups[2].Value } | Sort-Object -Unique)

    $specMissing = @()
    foreach ($id in $ids) {
        if ($qualified) {
            $found = $evidence.Contains("${feature}:$id")
        }
        else {
            $compact = $id -replace '-', ''
            $found = $evidence.Contains($id) -or ($evidence -match ('\b' + [regex]::Escape($compact) + '_'))
        }
        if (-not $found) { $specMissing += $id }
    }

    $draft = $text -match '\*\*Status\*\*:\s*Draft'
    $state = if ($draft) { 'in progress, not enforced' } else { 'enforced' }
    Write-Output ("{0} ({1}): {2} of {3} IDs covered" -f $relative, $state, ($ids.Count - $specMissing.Count), $ids.Count)
    if (-not $draft) {
        $total += $ids.Count
        $missing += $specMissing | ForEach-Object { "{0}: {1}" -f $relative, $_ }
    }
}

if ($missing.Count -gt 0) {
    Write-Output ("Acceptance coverage: {0} of {1} enforced spec IDs have no test:" -f $missing.Count, $total)
    $missing | ForEach-Object { Write-Output "  $_" }
    exit 1
}

Write-Output ("Acceptance coverage: all {0} enforced spec IDs have tests." -f $total)
exit 0
