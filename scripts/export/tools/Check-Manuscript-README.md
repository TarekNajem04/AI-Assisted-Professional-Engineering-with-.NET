# Check-Manuscript.ps1

Pre-export quality gate for manuscript sources.

---

## Overview

`Check-Manuscript.ps1` runs `Test-ManuscriptSource` from
`shared/Validate-ManuscriptSource.ps1`. It is a read-only checker unless
`-FixMechanical` is passed.

`Export-Manuscript.ps1` runs the same gate before placeholder cleanup, context
initialization, style application, output cleanup, preprocessors, PDF, and DOCX
generation. A failure exits with code `1` and creates no export side effects.

---

## Usage

```powershell
pwsh scripts/export/tools/Check-Manuscript.ps1 -SourceFile "book/chapters/Chapter-05/sections/section-03.ar.md"
```

Repair only mechanical defects (ADR-0003 headers and a missing leading `<` on
the Arabic RTL wrapper):

```powershell
pwsh scripts/export/tools/Check-Manuscript.ps1 -SourceFile "book/chapters/Chapter-05/sections/section-03.ar.md" -FixMechanical
```

Editorial wording is never rewritten automatically. Fix it by hand, then
regenerate all exports.

---

## Rules

The executable rule set is
`scripts/export/config/manuscript-quality-rules.json`. It checks:

- source folder (generated `exports/` output is never a valid source);
- ADR-0003 headers (path comment, YAML front matter, `SECTION_METADATA`);
- Arabic `<div dir="rtl">` opening and closing wrapper;
- hard-wrapped prose in section sources;
- foreign CJK/Hangul, Cyrillic, and Hebrew characters;
- rejected Arabic wording and translation artifacts;
- stray English phrases and English tokens glued to Arabic;
- rejected Mermaid node ids.

Add or correct rules in that JSON file when a new defect is found. Do not
silently patch an already-published release: use a maintenance release for
post-publication corrections.

---

## Exit codes

- `0` — no error-severity findings; advisory warnings may still be printed.
- `1` — at least one error-severity finding; no export may proceed.
