<#
.SYNOPSIS
  Fails when error wording drifts from the error-codes.md catalogues (constitution Principle V).

.DESCRIPTION
  Each feature's contracts/error-codes.md is the single source of its error messages. This check
  parses every especificacion/*/contracts/error-codes.md (or only -Catalog, when given) and
  compares them with:
  - the backend: every *ErrorCode.cs (code consts, then the nested Messages class) and
    ProblemResults.cs (code consts plus <Name>Message consts), found by file name under
    src/backend. Every catalog code must exist there with the same message.
  - the frontend: error-messages.ts (CLIENT_ERROR_MESSAGES). It holds only the codes the forms
    check themselves and the client-only codes; each must be in a catalog with the same message.
  A code documented in two catalogs fails. Client-only codes (HTTP column an em dash) are raised
  by the frontend when no server response can be read, so they are exempt from the backend
  check and must not exist there.
  While a feature's spec says **Status**: Draft, a code of its catalog that the backend does not
  have yet is reported but not enforced; a code present on both sides must still match.
  Placeholders such as {startDateMin} are compared literally on both sides.
  Compatible with Windows PowerShell 5.1 and PowerShell 7.
#>
[CmdletBinding()]
param(
    [string]$Catalog
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot

function Read-RepoFile([string]$relative) {
    return [System.IO.File]::ReadAllText((Join-Path $repoRoot $relative))
}

# Backend files are found by name, so moving them between projects does not break the check.
function Find-BackendFiles([string]$filter) {
    return @(Get-ChildItem -Path (Join-Path $repoRoot 'src/backend') -Filter $filter -Recurse -File |
            Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' })
}

$catalogs = if ($Catalog) { @(Join-Path $repoRoot $Catalog) } else {
    @(Get-ChildItem -Path (Join-Path $repoRoot 'especificacion') -Filter 'error-codes.md' -Recurse -File |
            Where-Object { $_.Directory.Name -eq 'contracts' } | ForEach-Object { $_.FullName })
}
if ($catalogs.Count -eq 0) { throw 'No error-codes.md catalog found under especificacion' }

# Catalog: | `CODE` | field | http | when | message | spec |
# A row whose HTTP cell is an em dash is client-only: the frontend raises it when no server
# response can be read, so the backend has no const for it.
$documented = @{}
$clientOnly = @{}
$draft = @{}
$problems = @()
foreach ($path in $catalogs) {
    $spec = Join-Path (Split-Path -Parent (Split-Path -Parent $path)) 'spec.md'
    $isDraft = (Test-Path $spec) -and ([System.IO.File]::ReadAllText($spec) -match '\*\*Status\*\*:\s*Draft')
    $count = 0
    foreach ($line in [System.IO.File]::ReadAllText($path) -split "`n") {
        if ($line -match '^\|\s*`([A-Z_]+)`\s*\|') {
            $code = $Matches[1]
            $cells = $line.Trim().Trim('|') -split '\|'
            if ($documented.ContainsKey($code)) { $problems += "catalog: $code is documented in more than one error-codes.md" }
            $documented[$code] = $cells[4].Trim()
            if ($cells[2].Trim() -eq [string][char]0x2014) { $clientOnly[$code] = $true }
            if ($isDraft) { $draft[$code] = $true }
            $count++
        }
    }
    if ($count -eq 0) { throw "No error codes found in $path" }
}

# Backend: name -> value of every const string, per file section.
function Get-Consts([string]$text) {
    $consts = @{}
    foreach ($m in [regex]::Matches($text, 'const\s+string\s+(\w+)\s*=\s*"((?:[^"\\]|\\.)*)"')) {
        $consts[$m.Groups[1].Value] = $m.Groups[2].Value
    }
    return $consts
}

$backend = @{}
foreach ($file in (Find-BackendFiles '*ErrorCode.cs')) {
    $text = [System.IO.File]::ReadAllText($file.FullName)
    $split = $text.IndexOf('class Messages')
    if ($split -lt 0) { throw "$($file.Name) has no nested Messages class" }
    $codeConsts = Get-Consts $text.Substring(0, $split)
    $messageConsts = Get-Consts $text.Substring($split)
    foreach ($name in $codeConsts.Keys) {
        if ($messageConsts.ContainsKey($name)) { $backend[$codeConsts[$name]] = $messageConsts[$name] }
    }
}
$problemFiles = Find-BackendFiles 'ProblemResults.cs'
if ($problemFiles.Count -ne 1) { throw "Expected exactly one ProblemResults.cs under src/backend, found $($problemFiles.Count)" }
$problemConsts = Get-Consts ([System.IO.File]::ReadAllText($problemFiles[0].FullName))
foreach ($name in $problemConsts.Keys) {
    if ($problemConsts[$name] -cmatch '^[A-Z][A-Z_]+$' -and $problemConsts.ContainsKey("${name}Message")) {
        $backend[$problemConsts[$name]] = $problemConsts["${name}Message"]
    }
}

# Frontend: CODE: 'message',
$frontend = @{}
$frontendText = Read-RepoFile 'src/frontend/src/app/core/api/error-messages.ts'
foreach ($m in [regex]::Matches($frontendText, "(?m)^\s*([A-Z][A-Z_]+):\s*'((?:[^'\\]|\\.)*)',?")) {
    $frontend[$m.Groups[1].Value] = $m.Groups[2].Value
}

$pending = @()
foreach ($code in ($documented.Keys | Sort-Object)) {
    if ($clientOnly.ContainsKey($code)) {
        if ($backend.ContainsKey($code)) { $problems += "backend: $code is client-only in error-codes.md but has a backend const" }
        continue
    }
    if (-not $backend.ContainsKey($code)) {
        if ($draft.ContainsKey($code)) { $pending += $code }
        else { $problems += "backend: $code is in error-codes.md but has no code/message const" }
    }
    elseif ($backend[$code] -cne $documented[$code]) {
        $problems += "backend: $code message '$($backend[$code])' differs from catalog '$($documented[$code])'"
    }
}
foreach ($code in ($backend.Keys | Sort-Object)) {
    if (-not $documented.ContainsKey($code)) { $problems += "backend: $code is not documented in error-codes.md" }
}
foreach ($code in ($frontend.Keys | Sort-Object)) {
    if (-not $documented.ContainsKey($code)) {
        $problems += "frontend: $code is not documented in error-codes.md"
    }
    elseif ($frontend[$code] -cne $documented[$code]) {
        $problems += "frontend: $code message '$($frontend[$code])' differs from catalog '$($documented[$code])'"
    }
}

if ($problems.Count -gt 0) {
    Write-Output "Error catalog drift ($($problems.Count)):"
    $problems | ForEach-Object { Write-Output "  $_" }
    exit 1
}
if ($pending.Count -gt 0) {
    Write-Output ("Error catalog: not enforced while the spec is Draft, not in the backend yet: {0}" -f ($pending -join ', '))
}
Write-Output ("Error catalog: {0} codes; backend {1} and frontend {2} messages match error-codes.md." -f $documented.Count, $backend.Count, $frontend.Count)
exit 0
