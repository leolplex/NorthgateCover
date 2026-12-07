<#
.SYNOPSIS
  Shift-left checks per stage (constitution Principle VI, shift-left skill Policy).

.DESCRIPTION
  pre-commit : staged files only, budget 10 seconds.
  pre-push   : the pre-commit checks over all files, then the backend and frontend tests.
  ci         : pre-push, then vulnerable packages, npm audit (warn) and flake detection.
  Compatible with Windows PowerShell 5.1 and PowerShell 7 (no &&, ternary or ?? operators).
  Exits non-zero when any blocking check fails.

.EXAMPLE
  ./scripts/preflight.ps1 -Stage pre-commit
#>
[CmdletBinding()]
param(
    [ValidateSet('pre-commit', 'pre-push', 'ci')]
    [string]$Stage = 'pre-commit'
)

$ErrorActionPreference = 'Stop'
$RepoRoot = Split-Path -Parent $PSScriptRoot
$FrontendRoot = Join-Path $RepoRoot 'src/frontend'
$Solution = Join-Path $RepoRoot 'Northgate.slnx'
# Git hooks start in the git top level, which sits above this project. Run from the project root
# so the SDK finds global.json (pinned SDK and the Microsoft.Testing.Platform runner that
# `dotnet test --solution` needs).
Set-Location $RepoRoot
$PreCommitBudgetSeconds = 10
# npm.cmd avoids the npm.ps1 shim, whose stderr Windows PowerShell reports as errors.
$Npm = 'npm'
if ($env:OS -eq 'Windows_NT') {
    $Npm = 'npm.cmd'
}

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
    Add-Result $Name $status $watch.Elapsed.TotalSeconds $message
}

function Add-Result {
    param([string]$Name, [string]$Status, [double]$Seconds, [string]$Message)
    $script:Results.Add([pscustomobject]@{
            Check   = $Name
            Status  = $Status
            Seconds = [math]::Round($Seconds, 1)
        })
    Write-Host ("[{0}] {1} ({2:N1}s)" -f $Status, $Name, $Seconds)
    if ($Status -ne 'PASS' -and $Message -and $Message.Trim()) {
        Write-Host ($Message.TrimEnd())
    }
}

# Starts a check as its own process, so it runs while the next checks do; Complete-Check waits
# for it and records it as Invoke-Check would. For checks that share no files with the others.
function Start-Check {
    param(
        [Parameter(Mandatory)] [string]$Name,
        [Parameter(Mandatory)] [string]$FilePath,
        [Parameter(Mandatory)] [string[]]$Arguments
    )
    $out = [System.IO.Path]::GetTempFileName()
    $err = [System.IO.Path]::GetTempFileName()
    # Start-Process joins the arguments with spaces, so each one is quoted.
    $quoted = @($Arguments | ForEach-Object { '"' + $_ + '"' })
    $process = Start-Process -FilePath $FilePath -ArgumentList $quoted -NoNewWindow -PassThru `
        -RedirectStandardOutput $out -RedirectStandardError $err
    # Reading the handle now keeps ExitCode available after the process ends (Windows PowerShell).
    $null = $process.Handle
    return [pscustomobject]@{ Name = $Name; Process = $process; Out = $out; Err = $err }
}

function Complete-Check {
    param([Parameter(Mandatory)] $Check)
    $Check.Process.WaitForExit()
    $seconds = ($Check.Process.ExitTime - $Check.Process.StartTime).TotalSeconds
    $output = ((Get-Content $Check.Out -Raw) + (Get-Content $Check.Err -Raw))
    Remove-Item $Check.Out, $Check.Err -ErrorAction SilentlyContinue
    $status = 'PASS'
    if ($Check.Process.ExitCode -ne 0) { $status = 'FAIL' }
    Add-Result $Check.Name $status $seconds $output
}

function Skip-Check {
    param([string]$Name, [string]$Reason)
    $script:Results.Add([pscustomobject]@{ Check = $Name; Status = 'SKIP'; Seconds = 0 })
    Write-Host ("[SKIP] {0} ({1})" -f $Name, $Reason)
}

function Get-StagedFiles {
    $files = git -C $RepoRoot diff --cached --name-only --relative --diff-filter=ACMR
    if (-not $files) { return @() }
    return @($files)
}

function Get-FrontendRelative {
    param([string[]]$Paths)
    return @($Paths | ForEach-Object { $_ -replace '^src/frontend/', '' })
}

# Runs a frontend tool from node_modules/.bin. Going through npx starts npm first, which costs
# about half a second per call: two of the pre-commit budget's ten.
function Invoke-FrontendTool {
    param(
        [Parameter(Mandatory)] [string]$Tool,
        [string[]]$Arguments = @()
    )
    $launcher = Join-Path $FrontendRoot "node_modules/.bin/$Tool"
    if ($env:OS -eq 'Windows_NT') { $launcher += '.cmd' }
    & $launcher @Arguments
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

    # The .NET checks run in the background while the frontend and file checks run: they
    # share no files, and one after the other they took the stage past its 10 s budget.
    $format = $null
    if ($cs.Count -gt 0) {
        # Whitespace check without a build keeps pre-commit fast; style rules are enforced by the
        # build below (EnforceCodeStyleInBuild).
        $format = Start-Check 'dotnet format (staged)' 'dotnet' (
            @('format', 'whitespace', $RepoRoot, '--folder', '--verify-no-changes', '--include') + $cs)
    }
    else { Skip-Check 'dotnet format (staged)' 'no staged .cs files' }

    $build = $null
    if ($dotnetProject.Count -gt 0) {
        $build = Start-Check 'dotnet build -warnaserror' 'dotnet' @('build', $Solution, '-warnaserror', '-v', 'q', '-nologo')
    }
    else { Skip-Check 'dotnet build -warnaserror' 'no staged .NET files' }

    if ($prettierable.Count -gt 0) {
        Invoke-Check 'prettier --check (staged)' {
            Assert-NodeModules
            Push-Location $FrontendRoot
            try { Invoke-FrontendTool prettier (@('--check') + (Get-FrontendRelative $prettierable)) }
            finally { Pop-Location }
        }
    }
    else { Skip-Check 'prettier --check (staged)' 'no staged frontend files' }

    if ($lintable.Count -gt 0) {
        Invoke-Check 'eslint (staged)' {
            Assert-NodeModules
            Push-Location $FrontendRoot
            try { Invoke-FrontendTool eslint (Get-FrontendRelative $lintable) }
            finally { Pop-Location }
        }
    }
    else { Skip-Check 'eslint (staged)' 'no staged .ts or .html files' }

    if ($ts.Count -gt 0) {
        Invoke-Check 'tsc --noEmit' {
            Assert-NodeModules
            Push-Location $FrontendRoot
            try {
                Invoke-FrontendTool tsc @('--noEmit', '-p', 'tsconfig.app.json')
                if ($LASTEXITCODE -eq 0) { Invoke-FrontendTool tsc @('--noEmit', '-p', 'tsconfig.spec.json') }
            }
            finally { Pop-Location }
        }
    }
    else { Skip-Check 'tsc --noEmit' 'no staged .ts files' }

    if ($tests.Count -gt 0) {
        Invoke-Check 'test determinism (staged)' { Test-Determinism $tests }
    }
    else { Skip-Check 'test determinism (staged)' 'no staged test files' }

    # Trailing whitespace, conflict markers and blank lines at end of file, in every staged file,
    # including those no formatter covers (.sql, .json, .ps1, .md outside the frontend).
    # $staged is project-relative and leaves out files above prueba/ (.github, .githooks,
    # README.md); this check covers the whole git repository.
    if (git -C $RepoRoot diff --cached --name-only) {
        Invoke-Check 'whitespace (staged)' { git -C $RepoRoot diff --cached --check }
    }
    else { Skip-Check 'whitespace (staged)' 'no staged files' }

    Invoke-Check 'gitleaks (staged)' {
        $gitleaks = Resolve-Gitleaks
        & $gitleaks git $RepoRoot --pre-commit --staged --redact --no-banner -l warn
    }

    if ($format) { Complete-Check $format }
    if ($build) { Complete-Check $build }
}

function Get-AllTestFiles {
    $files = git -C $RepoRoot ls-files -- 'tests/*.cs' 'src/frontend/*.spec.ts'
    if (-not $files) { return @() }
    return @($files)
}

function Get-PushedRange {
    # Commits not yet on main; the whole history when origin/main is unknown.
    git -C $RepoRoot rev-parse --verify --quiet origin/main 2>&1 | Out-Null
    if ($LASTEXITCODE -eq 0) { return 'origin/main..HEAD' }
    return 'HEAD'
}

# The pre-commit checks again, over every file instead of the staged ones.
function Invoke-AllFileChecks {
    Invoke-Check 'dotnet format (all)' {
        dotnet format whitespace $RepoRoot --folder --verify-no-changes
    }
    Invoke-Check 'dotnet build -warnaserror' {
        dotnet build $Solution -warnaserror -v q -nologo
    }
    Invoke-Check 'prettier --check (all)' {
        Assert-NodeModules
        Push-Location $FrontendRoot
        try { Invoke-FrontendTool prettier @('--check', '.') }
        finally { Pop-Location }
    }
    Invoke-Check 'ng lint (all)' {
        Assert-NodeModules
        Push-Location $FrontendRoot
        try { Invoke-FrontendTool ng @('lint') }
        finally { Pop-Location }
    }
    Invoke-Check 'tsc --noEmit' {
        Assert-NodeModules
        Push-Location $FrontendRoot
        try {
            Invoke-FrontendTool tsc @('--noEmit', '-p', 'tsconfig.app.json')
            if ($LASTEXITCODE -eq 0) { Invoke-FrontendTool tsc @('--noEmit', '-p', 'tsconfig.spec.json') }
        }
        finally { Pop-Location }
    }
    Invoke-Check 'test determinism (all)' { Test-Determinism (Get-AllTestFiles) }
    # The same whitespace check over what this branch changes; files already on main are not
    # re-judged.
    git -C $RepoRoot rev-parse --verify --quiet origin/main 2>&1 | Out-Null
    if ($LASTEXITCODE -eq 0) {
        Invoke-Check 'whitespace (unpushed changes)' { git -C $RepoRoot diff --check 'origin/main...HEAD' }
    }
    else { Skip-Check 'whitespace (unpushed changes)' 'origin/main is not known' }
    Invoke-Check 'gitleaks (unpushed commits)' {
        $gitleaks = Resolve-Gitleaks
        & $gitleaks git $RepoRoot --log-opts (Get-PushedRange) --redact --no-banner -l warn
    }
}

function Invoke-BackendTests {
    dotnet test --solution $Solution -v q
}

function Invoke-FrontendTests {
    Assert-NodeModules
    Push-Location $FrontendRoot
    try { Invoke-FrontendTool ng @('test', '--watch=false') }
    finally { Pop-Location }
}

function Invoke-PrePush {
    Invoke-AllFileChecks
    Invoke-Check 'dotnet test' { Invoke-BackendTests }
    Invoke-Check 'ng test' { Invoke-FrontendTests }
    Invoke-Check 'acceptance coverage' { & (Join-Path $PSScriptRoot 'check-acceptance-coverage.ps1') }
    Invoke-Check 'error catalog' { & (Join-Path $PSScriptRoot 'check-error-catalog.ps1') }
}

function Invoke-Ci {
    Invoke-PrePush

    Invoke-Check 'vulnerable .NET packages' {
        $report = dotnet list $Solution package --vulnerable --include-transitive 2>&1 | Out-String
        Write-Output $report
        if ($report -match 'has the following vulnerable packages') { $global:LASTEXITCODE = 1 }
        else { $global:LASTEXITCODE = 0 }
    }
    Invoke-Check 'npm audit --audit-level=high' -WarnOnly {
        Push-Location $FrontendRoot
        try { & $Npm audit --audit-level=high }
        finally { Pop-Location }
    }

    # Flake detection: when test files changed against main, rerun the suites three times
    # and block if the outcomes differ between runs.
    $changedTests = @()
    $range = Get-PushedRange
    if ($range -ne 'HEAD') {
        $changedTests = @(git -C $RepoRoot diff --name-only --relative origin/main...HEAD -- 'tests/*.cs' 'src/frontend/*.spec.ts')
    }
    if ($changedTests.Count -gt 0) {
        Invoke-Check 'flake detection (3 reruns)' {
            $outcomes = @()
            for ($run = 1; $run -le 3; $run++) {
                Invoke-BackendTests | Out-Null
                $backend = $LASTEXITCODE
                Invoke-FrontendTests | Out-Null
                $frontend = $LASTEXITCODE
                $outcomes += "$backend/$frontend"
                Write-Output "run ${run}: backend exit $backend, frontend exit $frontend"
            }
            if (@($outcomes | Select-Object -Unique).Count -gt 1) { $global:LASTEXITCODE = 1 }
            else { $global:LASTEXITCODE = 0 }
        }
    }
    else { Skip-Check 'flake detection (3 reruns)' 'no test files changed against origin/main' }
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
    'pre-push' { Invoke-PrePush }
    'ci' { Invoke-Ci }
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
