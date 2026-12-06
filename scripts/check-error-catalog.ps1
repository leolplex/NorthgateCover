<#
.SYNOPSIS
  Fails when error wording drifts from contracts/error-codes.md (constitution Principle V).

.DESCRIPTION
  error-codes.md is the single source of every error message. This check parses its table and
  compares it with:
  - the backend: QuoteErrorCode.cs (code consts plus the nested Messages class) and
    ProblemResults.cs (code consts plus <Name>Message consts), each found by file name under
    src/backend. Every catalog code must exist there with the same message.
  - the frontend: error-messages.ts (CLIENT_ERROR_MESSAGES). It holds only the codes the form
    checks itself and the client-only codes; each must be in the catalog with the same message.
  Client-only codes (HTTP column an em dash) are raised by the frontend when no server response
  can be read, so they are exempt from the backend check and must not exist there.
  Placeholders such as {startDateMin} are compared literally on both sides.
  Compatible with Windows PowerShell 5.1 and PowerShell 7.
#>
[CmdletBinding()]
param(
    [string]$Catalog = 'especificacion/001-quote/contracts/error-codes.md'
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot

function Read-RepoFile([string]$relative) {
    return [System.IO.File]::ReadAllText((Join-Path $repoRoot $relative))
}

# Backend files are found by name, so moving them between projects does not break the check.
function Find-BackendFile([string]$name) {
    $found = @(Get-ChildItem -Path (Join-Path $repoRoot 'src/backend') -Filter $name -Recurse -File |
            Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' })
    if ($found.Count -ne 1) { throw "Expected exactly one $name under src/backend, found $($found.Count)" }
    return [System.IO.File]::ReadAllText($found[0].FullName)
}

# Catalog: | `CODE` | field | http | when | message | spec |
# A row whose HTTP cell is an em dash is client-only: the frontend raises it when no server
# response can be read, so the backend has no const for it.
$documented = @{}
$clientOnly = @{}
foreach ($line in (Read-RepoFile $Catalog) -split "`n") {
    if ($line -match '^\|\s*`([A-Z_]+)`\s*\|') {
        $code = $Matches[1]
        $cells = $line.Trim().Trim('|') -split '\|'
        $documented[$code] = $cells[4].Trim()
        if ($cells[2].Trim() -eq [string][char]0x2014) { $clientOnly[$code] = $true }
    }
}
if ($documented.Count -eq 0) { throw "No error codes found in $Catalog" }

# Backend: name -> value of every const string, per file section.
function Get-Consts([string]$text) {
    $consts = @{}
    foreach ($m in [regex]::Matches($text, 'const\s+string\s+(\w+)\s*=\s*"((?:[^"\\]|\\.)*)"')) {
        $consts[$m.Groups[1].Value] = $m.Groups[2].Value
    }
    return $consts
}

$backend = @{}
$quoteCodes = Find-BackendFile 'QuoteErrorCode.cs'
$split = $quoteCodes.IndexOf('class Messages')
$codeConsts = Get-Consts $quoteCodes.Substring(0, $split)
$messageConsts = Get-Consts $quoteCodes.Substring($split)
foreach ($name in $codeConsts.Keys) {
    if ($messageConsts.ContainsKey($name)) { $backend[$codeConsts[$name]] = $messageConsts[$name] }
}
$problemConsts = Get-Consts (Find-BackendFile 'ProblemResults.cs')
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

$problems = @()
foreach ($code in ($documented.Keys | Sort-Object)) {
    if ($clientOnly.ContainsKey($code)) {
        if ($backend.ContainsKey($code)) { $problems += "backend: $code is client-only in error-codes.md but has a backend const" }
        continue
    }
    if (-not $backend.ContainsKey($code)) {
        $problems += "backend: $code is in error-codes.md but has no code/message const"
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
Write-Output ("Error catalog: {0} codes; backend {1} and frontend {2} messages match error-codes.md." -f $documented.Count, $backend.Count, $frontend.Count)
exit 0
