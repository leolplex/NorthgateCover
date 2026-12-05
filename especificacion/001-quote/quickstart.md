# Quickstart: Quote (R01)

A runnable guide to prove R01 works end to end. The contract is in
[contracts/openapi.yaml](contracts/openapi.yaml), the error codes in
[contracts/error-codes.md](contracts/error-codes.md), and the model in
[data-model.md](data-model.md).

## Prerequisites

- .NET SDK 10.0.x (`dotnet --list-sdks`)
- Node.js 22 and npm (`node --version`)
- No database install: SQLite is embedded, and the file is created on first run.

## Automated verification

From the repository root:

```bash
dotnet test                       # domain rule tests (RC-01..RC-11, EC-*) + API acceptance and contract tests
cd src/frontend && npm ci && npx ng test --watch=false   # component and service tests
```

**Expected**: everything is green. Test names carry their spec IDs, so this lists what covers
each acceptance scenario:

```bash
dotnet test --list-tests | grep -E "US1-AS|US2-AS|RC-|EC-"
```

## Run the app

Pin "today" to the date the scenarios below assume. This works in the Development environment
only:

```bash
cd src/backend/Northgate.Api
BusinessCalendar__FixedNow=2026-12-05T10:00:00+01:00 dotnet run     # API on http://localhost:5080
```

In a second terminal:

```bash
cd src/frontend && npm ci && npx ng serve    # http://localhost:4200, /api proxied to :5080
```

## Manual validation scenarios

| # | Do | Expect | Spec |
|---|----|--------|------|
| 1 | Open http://localhost:4200, quote "Corner Books", Retail shop, 200000, start 2026-12-05 | Premium **420.00**; breakdown base 420.00, loading 0.00, minimum 0.00; reference `Q-…`; valid until **2027-01-04**; term 2026-12-05 → 2027-12-04 | US1-AS1, US1-AS4 |
| 2 | Quote a Restaurant, 600000 | Premium **2,244.00**; base 2,040.00 + loading 204.00 | US1-AS2, RC-02 |
| 3 | Quote an Office, 100000 | Premium **150.00**; minimum adjustment 30.00 shown | US1-AS3, RC-03 |
| 4 | Quote an Office, 125037.50 | Premium **150.04** (half to even) | RC-11 |
| 5 | Start date 2027-01-15 | Term 2027-01-15 → **2028-01-14** | US1-AS5 |
| 6 | Insured value 9999.99 | Error on the insured value field; no reference shown | US2-AS1 |
| 7 | Empty name and 3000000, submitted together | Both field errors shown at once | US2-AS3 |
| 8 | The date picker | Dates before 2026-12-05 and after 2027-02-03 cannot be picked | FR-006 |

## API spot checks

```bash
curl -s http://localhost:5080/api/quote-options
# → today "2026-12-05", startDateMax "2027-02-03", 4 business types with rates

curl -s -X POST http://localhost:5080/api/quotes -H "Content-Type: application/json" \
  -d '{"businessName":"Corner Books","businessType":"RETAIL_SHOP","insuredValue":200000.00,"startDate":"2026-12-05"}'
# → 201, breakdown.annualPremium 420.00, validUntil "2027-01-04"

curl -s -X POST http://localhost:5080/api/quotes -H "Content-Type: application/json" \
  -d '{"businessName":"  ","businessType":"RETAIL_SHOP","insuredValue":3000000,"startDate":"2026-12-04"}'
# → 400 application/problem+json with BUSINESS_NAME_REQUIRED, INSURED_VALUE_OUT_OF_RANGE, START_DATE_OUT_OF_WINDOW
```

## Immutability check (FR-012)

```bash
sqlite3 src/backend/Northgate.Api/northgate.db "UPDATE Quotes SET AnnualPremium = 1 WHERE Id = 1;"
# → Error: Quotes are immutable
```
