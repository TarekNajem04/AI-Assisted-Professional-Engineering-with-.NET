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
        Deterministic quality gate for a manuscript source, run BEFORE export.

    .DESCRIPTION
        Reads scripts/export/config/manuscript-quality-rules.json and checks:
        source location, ADR-0003 headers, Arabic RTL wrapper, foreign scripts,
        natural paragraph flow, rejected Arabic wording, stray English phrases,
        glued English tokens, and rejected Mermaid node ids.

        Call Test-ManuscriptSource from Export-Manuscript.ps1, or use
        scripts/export/tools/Check-Manuscript.ps1 from the command line.
#>
Set-StrictMode -Version Latest

if (-not (Get-Command Write-Log -ErrorAction SilentlyContinue)) {
    function Write-Log {
        param([string]$Message = '', [string]$ColorKey = 'Info')
        if ($Message) { Write-Host $Message }
    }
}

function Get-ManuscriptQualityRules {
    [CmdletBinding()]
    param([Parameter(Mandatory)][string]$Path)

    if (-not (Test-Path -LiteralPath $Path)) { throw "Manuscript quality rules not found: $Path" }
    $raw = [System.IO.File]::ReadAllText($Path, [System.Text.Encoding]::UTF8)
    try {
        return [pscustomobject](ConvertFrom-Json $raw)
    }
    catch {
        throw "Invalid manuscript quality rules JSON: $Path ($($_.Exception.Message))"
    }
}

function Get-QualityLineNumber {
    param([string]$Text, [int]$Index)

    if ($Index -le 0) { return 1 }
    return 1 + [regex]::Matches($Text.Substring(0, $Index), "`n").Count
}

function Get-MaskedManuscriptText {
    <#
        Blanks out fenced code, LTR code islands and LTR div blocks while
        preserving newlines and character offsets, so line numbers still map
        to the original source.
    #>
    param([Parameter(Mandatory)][string]$Text)

    $chars = $Text.ToCharArray()
    $maskPatterns = @(
        '(?ms)^```.*?^```',
        '(?s)<code dir="ltr">.*?</code>',
        '(?s)<div dir="ltr">.*?</div>'
    )
    foreach ($pattern in $maskPatterns) {
        foreach ($match in [regex]::Matches($Text, $pattern)) {
            for ($i = $match.Index; $i -lt ($match.Index + $match.Length); $i++) {
                if ($chars[$i] -ne "`n" -and $chars[$i] -ne "`r") { $chars[$i] = ' ' }
            }
        }
    }
    return -join $chars
}

function Test-ManuscriptSource {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$SourceFile,
        [string]$RepositoryRoot,
        [switch]$FixMechanical,
        [string]$RulesFile
    )

    if (-not $RepositoryRoot) {
        $repo = (git rev-parse --show-toplevel 2>$null)
        if ($LASTEXITCODE -ne 0 -or -not $repo) {
            throw "RepositoryRoot is required outside a git repository."
        }
        $RepositoryRoot = Convert-Path (($repo -join '').Trim())
    }
    $RepositoryRoot = (Resolve-Path -LiteralPath $RepositoryRoot).Path.TrimEnd('\', '/')

    if (-not [System.IO.Path]::IsPathRooted($SourceFile)) {
        $SourceFile = Join-Path $RepositoryRoot $SourceFile
    }
    if (-not (Test-Path -LiteralPath $SourceFile)) { throw "Source file not found: $SourceFile" }
    $SourceFile = (Resolve-Path -LiteralPath $SourceFile).Path

    $rulesPath = $RulesFile
    if (-not $rulesPath) {
        $rulesPath = Join-Path $RepositoryRoot 'scripts\export\config\manuscript-quality-rules.json'
    }
    $rules = Get-ManuscriptQualityRules -Path $rulesPath

    $relative = $SourceFile.Substring($RepositoryRoot.Length).TrimStart('\', '/').Replace('/', '\')
    $isSection = ($relative -match [regex]::Escape($rules.SectionLayoutMarker))
    $isArabicChapter = ($relative -match [regex]::Escape($rules.ArabicChapterMarker)) -and ($relative -match '\.ar\.md$')

    $raw = [System.IO.File]::ReadAllText($SourceFile, [System.Text.Encoding]::UTF8)

    # Only mechanical, unambiguous defects are auto-corrected. Editorial
    # wording is never rewritten automatically; it must fail with guidance.
    if ($FixMechanical) {
        $original = $raw
        $fixed = [regex]::Replace($raw, '(?s)<!--\s*SECTION_METADATA.*?-->\s*', '')
        $fixed = [regex]::Replace($fixed, '\A\s*<!--\s*book[\\/].*?-->\s*', '')
        $fixed = [regex]::Replace(
            $fixed,
            '\A\s*---\s*\r?\n.*?\r?\n---\s*\r?\n',
            '',
            [System.Text.RegularExpressions.RegexOptions]::Singleline
        )
        $fixed = $fixed.TrimStart()
        if ($isArabicChapter -and $fixed.StartsWith('div dir="rtl">', [System.StringComparison]::Ordinal)) {
            $fixed = '<' + $fixed
        }
        if ($fixed -ne $original) {
            [System.IO.File]::WriteAllText($SourceFile, $fixed, [System.Text.UTF8Encoding]::new($false))
            Write-Log "  [AUTO-FIX] Stripped generated headers / repaired RTL wrapper: $relative" Success
            $raw = $fixed
        }
    }

    $issues = [System.Collections.Generic.List[object]]::new()
    function Add-QualityIssue {
        param(
            [string]$Severity,
            [string]$Id,
            [int]$Line,
            [string]$Message,
            [string]$Suggestion = ''
        )
        $issues.Add([pscustomobject]@{
            Severity   = $Severity
            Id         = $Id
            Line       = $Line
            Message    = $Message
            Suggestion = $Suggestion
        })
    }

    # 1. Source location — exports/ is generated output, never a source.
    $allowed = $false
    foreach ($root in $rules.AllowedSourceRoots) {
        if ($relative.StartsWith($root, [System.StringComparison]::OrdinalIgnoreCase)) { $allowed = $true; break }
    }
    $forbiddenRoot = $null
    foreach ($root in $rules.ForbiddenSourceRoots) {
        if ($relative.StartsWith($root, [System.StringComparison]::OrdinalIgnoreCase)) { $forbiddenRoot = $root; break }
    }
    if ($forbiddenRoot) {
        Add-QualityIssue 'error' 'SOURCE-ROOT' 0 "Source is in generated-output folder '$forbiddenRoot': $relative" `
            'Move the manuscript to book/chapters/Chapter-XX/sections/ before exporting.'
    }
    elseif (-not $allowed) {
        Add-QualityIssue 'error' 'SOURCE-ROOT' 0 "Source '$relative' is outside the allowed roots: $($rules.AllowedSourceRoots -join ', ')" `
            'Move the manuscript under book/chapters/ or book/manifesto/.'
    }

    # 2. ADR-0003 headers.
    foreach ($rule in $rules.HeaderRules) {
        $ruleMatches = [regex]::Matches(
            $raw,
            $rule.Pattern,
            [System.Text.RegularExpressions.RegexOptions]::Singleline
        )
        foreach ($match in ($ruleMatches | Select-Object -First 5)) {
            Add-QualityIssue 'error' $rule.Id (Get-QualityLineNumber -Text $raw -Index $match.Index) $rule.Message `
                'Remove the generated header from the source, then regenerate exports.'
        }
    }

    # 3. Arabic RTL wrapper (chapter sections and assembled chapters).
    if ($isArabicChapter) {
        if (-not $raw.StartsWith($rules.Rtl.RequiredOpening, [System.StringComparison]::Ordinal)) {
            $message = "Arabic chapter source must open with $($rules.Rtl.RequiredOpening)."
            if ($raw.StartsWith('div dir="rtl">', [System.StringComparison]::Ordinal)) {
                $message += " The leading '<' is missing (the v0.5.0 defect)."
            }
            Add-QualityIssue 'error' 'RTL-OPEN' 1 $message "Use the exact wrapper: $($rules.Rtl.RequiredOpening)"
        }
        $trimmed = $raw.TrimEnd("`r", "`n", ' ')
        if (-not $trimmed.EndsWith($rules.Rtl.RequiredClosing, [System.StringComparison]::Ordinal)) {
            $lastLine = ($raw -split "`r?`n").Count
            Add-QualityIssue 'error' 'RTL-CLOSE' $lastLine "Arabic chapter source must end with $($rules.Rtl.RequiredClosing)." `
                'Close the RTL wrapper.'
        }
    }

    # 4. Foreign scripts — fail here, not at publication time.
    foreach ($rule in $rules.ForeignScripts) {
        $scriptMatches = [regex]::Matches($raw, $rule.Pattern)
        foreach ($match in ($scriptMatches | Select-Object -First 5)) {
            Add-QualityIssue 'error' $rule.Id (Get-QualityLineNumber -Text $raw -Index $match.Index) `
                "$($rule.Message) Found '$($match.Value)'." 'Remove or transliterate the foreign character.'
        }
        if ($scriptMatches.Count -gt 5) {
            Add-QualityIssue 'error' $rule.Id 0 "... and $($scriptMatches.Count - 5) more foreign characters." ''
        }
    }

    # 5. Natural paragraph flow — ADR-0003 section sources only.
    if ($isSection) {
        $lines = $raw -split "`r?`n"
        $inFence = $false
        $inComment = $false
        $suspects = [System.Collections.Generic.List[int]]::new()
        for ($i = 0; $i -lt $lines.Count - 1; $i++) {
            $line = $lines[$i]
            $next = $lines[$i + 1]
            if ($line -match '^```') { $inFence = -not $inFence; continue }
            if ($inFence) { continue }
            if ($line -match '<!--' -and $line -notmatch '-->') { $inComment = $true }
            if ($inComment) {
                if ($line -match '-->') { $inComment = $false }
                continue
            }
            if ([string]::IsNullOrWhiteSpace($line) -or [string]::IsNullOrWhiteSpace($next)) { continue }
            if ($line -match '^(#|>|- |\* |\d+\. |\||<|<!--|---)') { continue }
            if ($line -match '^\s*[A-Za-z_][A-Za-z0-9_-]*\s*:') { continue }
            if ($next -match '^(#|>|- |\* |\d+\. |\||<|<!--|```|---)') { continue }
            # A line ending in sentence punctuation is a complete paragraph,
            # not a hard-wrap. Only flag continuation lines.
            if ($line.TrimEnd() -match '[.!?؟:;؛]$') { continue }
            $suspects.Add($i + 1)
        }
        if ($suspects.Count -gt 0) {
            $preview = ($suspects | Select-Object -First 5) -join ', '
            Add-QualityIssue 'error' 'NATURAL-FLOW' $suspects[0] `
                "Hard-wrapped prose at line(s): $preview." `
                'Join wrapped lines into one unbroken paragraph before exporting.'
        }
    }

    # 6. Rejected Arabic wording and translation artifacts.
    if ($isArabicChapter) {
        $masked = Get-MaskedManuscriptText -Text $raw
        $options = [System.Text.RegularExpressions.RegexOptions]::IgnoreCase -bor
                   [System.Text.RegularExpressions.RegexOptions]::CultureInvariant

        foreach ($rule in $rules.ArabicRules) {
            $severity = 'error'
            if ($rule.PSObject.Properties.Name -contains 'Severity') { $severity = $rule.Severity }
            $ruleMatches = [regex]::Matches($masked, $rule.Pattern, $options)
            foreach ($match in ($ruleMatches | Select-Object -First 5)) {
                $message = "$($rule.Reason) Found '$($match.Value)'."
                $suggestion = ''
                if ($rule.PSObject.Properties.Name -contains 'Suggestion') {
                    $suggestion = $rule.Suggestion
                }
                Add-QualityIssue $severity $rule.Id (Get-QualityLineNumber -Text $raw -Index $match.Index) `
                    $message $suggestion
            }
        }

        # Standalone English phrases that survived translation. Technical
        # identifiers remain allowed via AllowedInlineLatin / code islands.
        foreach ($rule in $rules.ArabicForbiddenLatinPhrases) {
            $severity = 'error'
            if ($rule.PSObject.Properties.Name -contains 'Severity') { $severity = $rule.Severity }
            foreach ($match in [regex]::Matches($masked, $rule.Pattern, $options)) {
                $suggestion = ''
                if ($rule.PSObject.Properties.Name -contains 'Suggestion') {
                    $suggestion = $rule.Suggestion
                }
                Add-QualityIssue $severity $rule.Id (Get-QualityLineNumber -Text $raw -Index $match.Index) `
                    "$($rule.Reason) Found '$($match.Value)'." $suggestion
            }
        }

        # English word glued directly to an Arabic word (e.g. واحداًconsistently).
        $gluePattern = '([\u0621-\u064A][\u064B-\u065F]*)([A-Za-z]{3,})|([A-Za-z]{3,})([\u064B-\u065F]*[\u0621-\u064A])'
        foreach ($match in [regex]::Matches($masked, $gluePattern, $options)) {
            $latin = $match.Groups[2].Value
            if (-not $latin) { $latin = $match.Groups[3].Value }
            if ($rules.AllowedInlineLatin -contains $latin) { continue }
            Add-QualityIssue 'error' 'GLUED-LATIN' (Get-QualityLineNumber -Text $raw -Index $match.Index) `
                "English token '$latin' is glued to Arabic text." `
                'Separate it with a space or replace it with the Arabic term.'
        }

        # Mermaid ids must not carry rejected vocabulary (check raw: fences are masked above).
        foreach ($id in $rules.ArabicForbiddenMermaidIds) {
            $idPattern = "(?m)^\s*(subgraph|style|class)\s+$([regex]::Escape($id))\b"
            foreach ($match in [regex]::Matches($raw, $idPattern, $options)) {
                Add-QualityIssue 'error' 'MERMAID-ID' (Get-QualityLineNumber -Text $raw -Index $match.Index) `
                    "Mermaid node id '$id' is rejected in Arabic sources." `
                    'Rename the id to neutral vocabulary (e.g. MONOLITH) and update its style rules.'
            }
        }
    }

    $fatal = @($issues | Where-Object { $_.Severity -eq 'error' })
    $advisory = @($issues | Where-Object { $_.Severity -eq 'warning' })

    foreach ($issue in ($fatal + $advisory)) {
        $label = if ($issue.Severity -eq 'error') { 'FAIL' } else { 'WARN' }
        $color = if ($issue.Severity -eq 'error') { 'Error' } else { 'Warning' }
        $where = if ($issue.Line -gt 0) { "L$($issue.Line)" } else { 'FILE' }
        $entry = "  [$label] $where $($issue.Id): $($issue.Message)"
        if ($issue.Suggestion) { $entry += " -> $($issue.Suggestion)" }
        Write-Log $entry $color
    }

    if ($fatal.Count -gt 0) {
        throw "Manuscript quality gate failed for '$relative': $($fatal.Count) error(s). No exports were generated."
    }
    if ($advisory.Count -gt 0) {
        Write-Log "  [WARN] $($advisory.Count) advisory warning(s) for '$relative'." Warning
    }
    Write-Log "  [OK] Manuscript quality gate passed: $relative (roots, ADR-0003, RTL, scripts, flow, wording)." Success
    return $true
}
