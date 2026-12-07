<#
.SYNOPSIS
  Turns on the repository's git hooks (.githooks/pre-commit and pre-push), which run
  scripts/preflight.ps1. Run once after cloning.
#>
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
git -C $repoRoot config core.hooksPath .githooks
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Git hooks enabled: core.hooksPath = .githooks"
