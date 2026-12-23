<#
    SPDX-License-Identifier: MIT
    Copyright (c) 2026 Tarek Najem

    This file is part of the AI-Assisted Professional Engineering with .NET
    book project (https://github.com/TarekNajem04/AI-Assisted-Professional-Engineering-with-.NET).
    It is subject to the terms and conditions of the MIT License as published
    in the LICENSE file at the root of this repository.

    This header must not be removed or modified without preserving the
    LICENSE file reference and copyright notice.

    .SYNOPSIS
        Run the manuscript quality gate from the command line, before export.

    .EXAMPLE
        pwsh scripts/export/tools/Check-Manuscript.ps1 -SourceFile "book/chapters/Chapter-05/sections/section-03.ar.md"

    .EXAMPLE
        pwsh scripts/export/tools/Check-Manuscript.ps1 -SourceFile "book/chapters/Chapter-05/sections/section-03.ar.md" -FixMechanical
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$SourceFile,
    [string]$RepositoryRoot,
    [switch]$FixMechanical,
    [string]$RulesFile
)

Set-StrictMode -Version Latest

if (-not $RepositoryRoot) {
    $repo = (git rev-parse --show-toplevel 2>$null)
    if ($LASTEXITCODE -ne 0 -or -not $repo) {
        Write-Host "RepositoryRoot is required outside a git repository." -ForegroundColor Red
        exit 1
    }
    $RepositoryRoot = Convert-Path (($repo -join '').Trim())
}

foreach ($component in @(
    'scripts\export\shared\Write-Log.ps1',
    'scripts\export\shared\Validate-ManuscriptSource.ps1'
)) {
    $path = Join-Path $RepositoryRoot $component
    if (-not (Test-Path -LiteralPath $path)) {
        Write-Host "Missing validation component: $path" -ForegroundColor Red
        exit 1
    }
    . $path
}

$gateArgs = @{
    SourceFile     = $SourceFile
    RepositoryRoot = $RepositoryRoot
}
if ($FixMechanical) { $gateArgs['FixMechanical'] = $true }
if ($RulesFile) { $gateArgs['RulesFile'] = $RulesFile }

try {
    [void](Test-ManuscriptSource @gateArgs)
}
catch {
    Write-Host "MANUSCRIPT QUALITY GATE FAILED: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
