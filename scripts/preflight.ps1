<#
.SYNOPSIS
  Shift-left checks per stage (constitution Principle VI, shift-left skill Policy).

.DESCRIPTION
  pre-commit : staged files only, budget 10 seconds.
  Compatible with Windows PowerShell 5.1 and PowerShell 7 (no &&, ternary or ?? operators).
  Exits non-zero when any blocking check fails.

.EXAMPLE
  ./scripts/preflight.ps1 -Stage pre-commit
#>
[CmdletBinding()]
param(
    [ValidateSet('pre-commit')]
    [string]$Stage = 'pre-commit'
)

$ErrorActionPreference = 'Stop'
$RepoRoot = Split-Path -Parent $PSScriptRoot
$FrontendRoot = Join-Path $RepoRoot 'src/frontend'
$Solution = Join-Path $RepoRoot 'Northgate.slnx'
$PreCommitBudgetSeconds = 10
# npx.cmd avoids the npx.ps1 shim, whose stderr Windows PowerShell reports as errors.
$Npx = 'npx'
if ($env:OS -eq 'Windows_NT') { $Npx = 'npx.cmd' }

$script:Results = New-Object System.Collections.Generic.List[object]

function Invoke-Check {
    param(
        [Parameter(Mandatory)] [string]$Name,
        [Parameter(Mandatory)] [scriptblock]$Body,
        [switch]$WarnOnly
    )
    # Windows PowerShell 5.1 turns native stderr into terminating errors under 'Stop'.
    $ErrorActionPreference = 'Continue'
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    $passed = $true
    $message = ''
    try {
        $global:LASTEXITCODE = 0
        $output = & $Body 2>&1 | ForEach-Object { "$_" } | Out-String
        if ($LASTEXITCODE -ne 0) {
            $passed = $false
            $message = $output
        }
    }
    catch {
        $passed = $false
        $message = $_.Exception.Message
    }
    $watch.Stop()
    $status = 'PASS'
    if (-not $passed) {
        if ($WarnOnly) { $status = 'WARN' } else { $status = 'FAIL' }
    }
    $script:Results.Add([pscustomobject]@{
            Check   = $Name
            Status  = $status
            Seconds = [math]::Round($watch.Elapsed.TotalSeconds, 1)
        })
    Write-Host ("[{0}] {1} ({2:N1}s)" -f $status, $Name, $watch.Elapsed.TotalSeconds)
    if (-not $passed -and $message.Trim()) {
        Write-Host ($message.TrimEnd())
    }
}

function Skip-Check {
    param([string]$Name, [string]$Reason)
    $script:Results.Add([pscustomobject]@{ Check = $Name; Status = 'SKIP'; Seconds = 0 })
    Write-Host ("[SKIP] {0} ({1})" -f $Name, $Reason)
}

function Get-StagedFiles {
    $files = git -C $RepoRoot diff --cached --name-only --diff-filter=ACMR
    if (-not $files) { return @() }
    return @($files)
}

function Get-FrontendRelative {
    param([string[]]$Paths)
    return @($Paths | ForEach-Object { $_ -replace '^src/frontend/', '' })
}

function Assert-NodeModules {
    if (-not (Test-Path (Join-Path $FrontendRoot 'node_modules'))) {
        throw "src/frontend/node_modules is missing. Run: cd src/frontend; npm ci"
    }
}

# Patterns that make tests depend on the wall clock, on sleeps or on randomness
# (design-for-verification: deterministic tests).
$DeterminismPattern = 'DateTime\.Now|DateTime\.UtcNow|DateTimeOffset\.(Utc)?Now|new Date\(\)|Thread\.Sleep|setTimeout\(|Math\.random\('

function Test-Determinism {
    param([string[]]$TestFiles)
    $hits = @()
    foreach ($file in $TestFiles) {
        $full = Join-Path $RepoRoot $file
        if (Test-Path $full) {
            $hits += Select-String -Path $full -Pattern $DeterminismPattern
        }
    }
    if ($hits.Count -gt 0) {
        $hits | ForEach-Object { Write-Output ("{0}:{1}: {2}" -f $_.Path, $_.LineNumber, $_.Line.Trim()) }
        $global:LASTEXITCODE = 1
    }
}

function Invoke-PreCommit {
    $staged = Get-StagedFiles
    $cs = @($staged | Where-Object { $_ -match '\.cs$' })
    $dotnetProject = @($staged | Where-Object { $_ -match '\.(cs|csproj|props|targets|slnx)$' -or $_ -eq 'global.json' })
    $frontend = @($staged | Where-Object { $_ -match '^src/frontend/' })
    $prettierable = @($frontend | Where-Object { $_ -match '\.(ts|js|mjs|html|scss|css|json|md)$' -and $_ -notmatch 'package-lock\.json$' })
    $lintable = @($frontend | Where-Object { $_ -match '^src/frontend/src/.*\.(ts|html)$' })
    $ts = @($frontend | Where-Object { $_ -match '\.ts$' })
    $tests = @($staged | Where-Object { $_ -match '^tests/.*\.cs$' -or $_ -match '\.spec\.ts$' })

    if ($cs.Count -gt 0) {
        # Whitespace check without a build keeps pre-commit fast; style rules are enforced by the
        # build below (EnforceCodeStyleInBuild).
        Invoke-Check 'dotnet format (staged)' {
            dotnet format whitespace $RepoRoot --folder --verify-no-changes --include $cs
        }
    }
    else { Skip-Check 'dotnet format (staged)' 'no staged .cs files' }

    if ($dotnetProject.Count -gt 0) {
        Invoke-Check 'dotnet build -warnaserror' {
            dotnet build $Solution -warnaserror -v q -nologo
        }
    }
    else { Skip-Check 'dotnet build -warnaserror' 'no staged .NET files' }

    if ($prettierable.Count -gt 0) {
        Invoke-Check 'prettier --check (staged)' {
            Assert-NodeModules
            Push-Location $FrontendRoot
            try { & $Npx prettier --check (Get-FrontendRelative $prettierable) }
            finally { Pop-Location }
        }
    }
    else { Skip-Check 'prettier --check (staged)' 'no staged frontend files' }

    if ($lintable.Count -gt 0) {
        Invoke-Check 'eslint (staged)' {
            Assert-NodeModules
            Push-Location $FrontendRoot
            try { & $Npx eslint (Get-FrontendRelative $lintable) }
            finally { Pop-Location }
        }
    }
    else { Skip-Check 'eslint (staged)' 'no staged .ts or .html files' }

    if ($ts.Count -gt 0) {
        Invoke-Check 'tsc --noEmit' {
            Assert-NodeModules
            Push-Location $FrontendRoot
            try {
                & $Npx tsc --noEmit -p tsconfig.app.json
                if ($LASTEXITCODE -eq 0) { & $Npx tsc --noEmit -p tsconfig.spec.json }
            }
            finally { Pop-Location }
        }
    }
    else { Skip-Check 'tsc --noEmit' 'no staged .ts files' }

    if ($tests.Count -gt 0) {
        Invoke-Check 'test determinism (staged)' { Test-Determinism $tests }
    }
    else { Skip-Check 'test determinism (staged)' 'no staged test files' }

    Invoke-Check 'gitleaks (staged)' {
        $gitleaks = Resolve-Gitleaks
        & $gitleaks git $RepoRoot --pre-commit --staged --redact --no-banner -l warn
    }
}

function Resolve-Gitleaks {
    $command = Get-Command gitleaks -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }
    # A shell opened before 'winget install' does not see the new PATH entry yet.
    if ($env:LOCALAPPDATA) {
        $wingetLink = Join-Path $env:LOCALAPPDATA 'Microsoft/WinGet/Links/gitleaks.exe'
        if (Test-Path $wingetLink) { return $wingetLink }
        $wingetPackages = Join-Path $env:LOCALAPPDATA 'Microsoft/WinGet/Packages'
        if (Test-Path $wingetPackages) {
            $installed = Get-ChildItem -Path $wingetPackages -Filter 'gitleaks.exe' -Recurse -ErrorAction SilentlyContinue |
                Select-Object -First 1
            if ($installed) { return $installed.FullName }
        }
    }
    throw 'gitleaks is not installed. Install it with: winget install gitleaks (or see https://github.com/gitleaks/gitleaks#installing)'
}

$total = [System.Diagnostics.Stopwatch]::StartNew()
Write-Host "preflight: stage $Stage"
switch ($Stage) {
    'pre-commit' { Invoke-PreCommit }
}
$total.Stop()

$failed = @($script:Results | Where-Object { $_.Status -eq 'FAIL' })
Write-Host ''
Write-Host ("preflight {0}: {1} checks, {2} failed, total {3:N1}s" -f $Stage, $script:Results.Count, $failed.Count, $total.Elapsed.TotalSeconds)
if ($Stage -eq 'pre-commit' -and $total.Elapsed.TotalSeconds -gt $PreCommitBudgetSeconds) {
    Write-Host ("WARNING: pre-commit took {0:N1}s, over the {1}s budget. Moving a check to a later stage changes the shift-left Policy: propose it in the PR for the human to approve." -f $total.Elapsed.TotalSeconds, $PreCommitBudgetSeconds)
}
if ($failed.Count -gt 0) { exit 1 }
exit 0
