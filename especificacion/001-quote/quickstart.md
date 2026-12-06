# Quickstart: Quote (R01)

A runnable guide to prove R01 works end to end. The contract is in
[contracts/openapi.yaml](contracts/openapi.yaml), the error codes in
[contracts/error-codes.md](contracts/error-codes.md), and the model in
[data-model.md](data-model.md).

## Prerequisites

- .NET SDK 10.0.x (`dotnet --list-sdks`)
- Node.js 22 and npm (`node --version`)
- No database install: SQLite is embedded, and the file is created on first run.
- PowerShell: Windows PowerShell 5.1 (built into Windows) is enough. PowerShell 7 (`pwsh`) is
  used when present, and is what CI uses.
- gitleaks, **required to commit**: the pre-commit hook blocks without it (shift-left secrets
  check). Install it with `winget install gitleaks`, then check with `gitleaks version`.
- After cloning, run `./scripts/install-hooks.ps1` once to turn on the pre-commit and pre-push
  checks.
- Optional, only for the immutability check: the `sqlite3` command-line tool.

Commands are shown for PowerShell (Windows), with the bash equivalent where it differs.

## Automated verification

From the repository root:

```powershell
./scripts/preflight.ps1 -Stage pre-push   # format, build, lint, all backend + frontend tests, coverage checks
```

Or run the pieces yourself:

```powershell
dotnet test                                                     # domain rule tests + API acceptance and contract tests
cd src/frontend; npm ci; npx ng test --watch=false; cd ../..    # component and service tests
```

**Expected**: everything is green. Test names carry their spec IDs, so this lists what covers
each acceptance scenario:

```powershell
dotnet test --list-tests | Select-String -Pattern "FR-|US1-AS|US2-AS|RC-|EC-"
# bash: dotnet test --list-tests | grep -E "FR-|US1-AS|US2-AS|RC-|EC-"
```

## Run the app

Pin "today" to the date the scenarios below assume. This works in the Development environment
only:

```powershell
cd src/backend/Northgate.Api
$env:BusinessCalendar__FixedNow = "2026-12-05T10:00:00+01:00"; dotnet run   # API on http://localhost:5080
# bash: BusinessCalendar__FixedNow=2026-12-05T10:00:00+01:00 dotnet run
```

In a second terminal:

```powershell
cd src/frontend; npm ci; npx ng serve    # http://localhost:4200, /api proxied to :5080
```

## Manual validation scenarios

| # | Do | Expect | Spec |
|---|----|--------|------|
| 1 | Open http://localhost:4200, quote "Corner Books", Retail shop, 200000, start 2026-12-05 | The page shows "Today 05 Dec 2026". The quote document: reference `Q-…` in monospace, issued 05 Dec 2026, "Retail shop · 2.10"; annual premium **€420.00**; base €420.00 with "200,000 ÷ 1,000 × 2.10", loading €0.00, minimum adjustment €0.00; "Valid until **04 Jan 2027** · 30 days"; term 05 Dec 2026 → 04 Dec 2027 | US1-AS1, US1-AS4, FR-006 |
| 2 | Quote a Restaurant, 600000 | Annual premium **€2,244.00**; base €2,040.00 with "600,000 ÷ 1,000 × 3.40", loading €204.00 with "10% of base, value above €500,000.00" | US1-AS2, RC-02 |
| 3 | Quote an Office, 100000 | Annual premium **€150.00**; minimum adjustment €30.00 with "raised to the €150.00 minimum"; no working on the €0.00 loading | US1-AS3, RC-03 |
| 4 | Quote an Office, 125037.50 | Annual premium **€150.04** (half to even); base working "125,037.50 ÷ 1,000 × 1.20" | RC-11 |
| 5 | Start date 2027-01-15 | Term timeline 15 Jan 2027 → **14 Jan 2028** | US1-AS5 |
| 6 | Insured value 9999.99 | Error on the insured value field; no reference shown | US2-AS1 |
| 7 | Empty name and 3000000, submitted together | Both field errors shown at once | US2-AS3 |
| 8 | The date picker | Dates before 2026-12-05 and after 2027-02-03 cannot be picked | FR-006 |
| 9 | Time scenario 1 with a stopwatch, from an empty form to the priced result | Under 1 minute | SC-003 |
| 10 | Submit a valid form | The priced result appears in under 2 seconds | SC-004 |
| 11 | Narrow the browser to 390 px wide (device toolbar), then repeat scenario 2 | One field per line and a full-width "Get quote"; the document's two columns stack; nothing is cut off and the page never scrolls sideways (only the breakdown table may, inside its box) | R-14 |
| 12 | Reload, then quote with the keyboard only: Tab, type, arrow keys in the type list and Enter | Focus is always visible and moves name → type → insured value → start date → date picker → "Get quote"; Enter submits; the document appears | SC-003, R-14 |

## API spot checks

```powershell
Invoke-RestMethod http://localhost:5080/api/quote-options
# → today 2026-12-05, startDateMax 2027-02-03, 4 business types with rates

$body = '{"businessName":"Corner Books","businessType":"RETAIL_SHOP","insuredValue":200000.00,"startDate":"2026-12-05"}'
Invoke-RestMethod -Method Post http://localhost:5080/api/quotes -ContentType "application/json" -Body $body
# → 201, breakdown.annualPremium 420.00, validUntil 2027-01-04

$bad = '{"businessName":"  ","businessType":"RETAIL_SHOP","insuredValue":3000000,"startDate":"2026-12-04"}'
$bad | curl.exe -s -X POST http://localhost:5080/api/quotes -H "Content-Type: application/json" --data-binary "@-"
# JSON goes in on stdin: Windows PowerShell 5.1 strips the quotes from a JSON argument to curl.exe
# → 400 application/problem+json with BUSINESS_NAME_REQUIRED, INSURED_VALUE_OUT_OF_RANGE, START_DATE_OUT_OF_WINDOW
```

bash: use `curl -s` with the same URLs and JSON bodies.

## Immutability check (FR-012, needs `sqlite3`)

```powershell
sqlite3 src/backend/Northgate.Api/northgate.db "UPDATE Quotes SET AnnualPremium = 1 WHERE Id = 1;"
# → Error: Quotes are immutable
```

The same check runs automatically in the API tests (`QuoteImmutabilityTests`), so `sqlite3` is
optional.
