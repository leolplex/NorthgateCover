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

## As run (T024, 2026-12-06)

Every step gave the expected result. What differed from the commands above:

- **A throwaway database.** Policy's tables are append-only, so issuing in the developer
  `northgate.db` leaves rows that cannot be removed. The run pointed the API at a scratch file
  instead: `$env:ConnectionStrings__Northgate = "Data Source=<scratch>/qs.db"`. Moving the clock
  for steps 6 and 7 meant stopping and restarting the API with a new
  `BusinessCalendar__FixedNow` on that same file; the quotes for steps 6 and 7 were created on
  step 1's day, before the restarts.
- **No `sqlite3` CLI** on the machine. The append-only probe ran through Python's built-in
  `sqlite3` module (the same engine): `UPDATE PremiumMovements`, `UPDATE PolicyVersions`,
  `DELETE FROM Policies` and `DELETE FROM PremiumMovements` were all refused with
  "… are append-only", and one row stayed in each table after steps 2–4.
- **Steps 1–7 were driven through the API** (`curl`, the same calls the UI makes); their UI
  side is covered by the component tests (`issue-policy.spec.ts`, `agent-name-field.spec.ts`,
  `quote-lookup.spec.ts`), not clicked through in a browser.
- `scripts/preflight.ps1 -Stage pre-push`: 12 of 12 checks passed. The coverage check showed
  003 at 47 of 50 IDs until 001's reference cases were cited as `001:RC-…` in the spec.

## 4. Review gates before the PR

- `increment-reviewer` on the branch, `verification-reviewer` for the 003 IDs, and the
  `code-quality-loop` pre-push pass (constitution, Development Workflow).
- The spec's Status changes from Draft to Implemented in the last increment, which turns on
  acceptance-coverage enforcement for 003.
