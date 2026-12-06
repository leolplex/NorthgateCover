# Quickstart: prove R02 works

How to check, end to end, that issuing behaves as the [spec](spec.md) says. Payloads and codes
are in [contracts/](contracts/); tables are in [data-model.md](data-model.md).

## Prerequisites

As R01 (README): .NET SDK 10.0.401, Node 22 and npm, run from `prueba/`.

## 1. Automated checks

```powershell
./scripts/preflight.ps1 -Stage pre-push
```

Expected: every check passes. The acceptance-coverage check lists every `003:` ID as covered
once the spec's Status is no longer Draft (it is not enforced while Draft).

The focused runs:

```powershell
dotnet build Northgate.slnx -warnaserror
dotnet test --solution Northgate.slnx --no-build -- --filter-trait "Spec=003:SC-002"   # 10 concurrent issues → 1 policy
dotnet test --solution Northgate.slnx --no-build -- --filter-trait "Spec=003:FR-012"   # triggers reject UPDATE and DELETE
cd src/frontend; npm.cmd test -- --watch=false; cd ../..
```

## 2. Run the app

```powershell
# Optional, Development only: pin the business clock so steps 6 and 7 can move it
$env:BusinessCalendar__FixedNow = "2026-12-05T10:00:00+01:00"
dotnet run --project src/backend/Northgate.Api
cd src/frontend; npm.cmd start
```

Open the app, enter your name in the header ("Issuing as …"), then:

| Step | Do | Expect | Spec |
|---|---|---|---|
| 1 | Create a quote: Corner Books, Retail shop, 200,000.00, a start date after today | Quote Q-…, premium 420.00, an **Issue policy** action | US1-AS5 |
| 2 | Issue it | Policy P-…, Active, the quote's term, premium in force 420.00, one ISSUE movement of 420.00 recorded by your name with reason "Issued from quote Q-…" | US1-AS1, US1-AS2 |
| 3 | Issue the same quote again (find it under **Find quote**) | Refused: already issued as policy P-…; nothing new is saved | US2-AS2, US3-AS3 |
| 4 | Clear your name and try to issue another quote | Asked for your name; nothing is saved | US2-AS6 |
| 5 | Find `q-999999` | "No quote has this reference." | US3-AS4, EC-006 |
| 6 | Set `BusinessCalendar__FixedNow` 31 days later, restart the API, find a quote from step 1's day that was never issued | Status Expired; issuing is refused with the date it expired | US2-AS1, US3-AS2 |
| 7 | Quote with start date = today, set the clock one day later, restart the API, find it | Status Valid, but it says the start date has passed; issuing is refused | US2-AS5, EC-004 |

## 3. The database stays append-only

```powershell
sqlite3 src/backend/Northgate.Api/northgate.db "UPDATE PremiumMovements SET Amount = 0;"
sqlite3 src/backend/Northgate.Api/northgate.db "DELETE FROM Policies;"
```

Expected: both fail with "… are append-only". Policy's migrations are listed in
`__EFMigrationsHistory_Policy`; Quoting's history table is unchanged.

## 4. Review gates before the PR

- `increment-reviewer` on the branch, `verification-reviewer` for the 003 IDs, and the
  `code-quality-loop` pre-push pass (constitution, Development Workflow).
- The spec's Status changes from Draft to Implemented in the last increment, which turns on
  acceptance-coverage enforcement for 003.
