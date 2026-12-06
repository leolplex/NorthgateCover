# Quickstart: validate the modular monolith restructure

How to prove the feature is done: nothing changed for agents, data survives, and the boundaries
are enforced. Commands run from the repository root (PowerShell or Git Bash).

## Prerequisites

As R01 (`especificacion/001-quote/quickstart.md`): .NET SDK 10.0.401, Node 22, `npm ci` in
`src/frontend`, hooks installed with `./scripts/install-hooks.ps1`.

## 1. Every backend test passes, with more than the baseline

```text
dotnet test --solution Northgate.slnx
```

Expected: all tests pass; the total is at least 156 baseline tests plus the characterization
(research M-08) and architecture tests (M-06). (SC-001)

## 2. Baseline assertions are unchanged

```text
git diff --stat main -- tests/backend
git diff main -M -- tests/backend ':!tests/backend/Northgate.ArchitectureTests'
```

Expected: moved test files show only `using`, `namespace` and project-reference lines changed;
no `Assert` line, expected value or `[Trait("Spec", …)]` of a baseline test differs. (FR-004)

## 3. Responses are identical to R01

The golden-response tests (`tests/scenarios/r01-golden-responses.json`) run in step 1. To look
by hand, start the API and the app as in R01's quickstart, then repeat R01 quickstart's
scenarios: same premiums, dates, references and messages. (SC-002, US1)

## 4. An R01 database still works

The upgrade test (research M-08) runs in step 1. By hand:

1. On `main` before this feature, run the API and create two quotes (Q-000001, Q-000002).
2. Stop it, switch to this branch, run the API again on the same `northgate.db`.
3. The API starts with no prompt or migration output for `Quotes`; a new quote gets Q-000003.
(US2, SC-003)

## 5. Boundaries are enforced

```text
dotnet test --project tests/backend/Northgate.ArchitectureTests
```

Expected: AR-1..AR-5 pass, and their five self-tests pass (each rule flags its deliberate
violation). To see a real failure, add to any host endpoint a call to
`PremiumCalculator.Calculate(...)` and rerun: the AR-4 test fails with
`AR-4 host without logic:` naming the endpoint. Revert. (US3, SC-004)

## 6. Checks and guidance

```text
./scripts/preflight.ps1 -Stage pre-push
git grep -n "Northgate.Domain" -- CLAUDE.md README.md scripts .github "docs/architecture/c4-*.md"
```

Expected: every preflight check passes, including acceptance coverage with 002 IDs counted as
`002:…` (research M-09) and the error catalogue at its new paths; the grep prints nothing.
`GuidanceTests` in step 1 runs the same check, and also checks that every type the as-built
diagrams name exists. The constitution's transition clause and the 001/002 specs still mention
it on purpose: they record history.
(FR-012, FR-013, SC-006)

## 7. Database migrations still run from the tools

```text
dotnet ef migrations list --project src/backend/Modules/Quoting/Northgate.Quoting.Infrastructure --startup-project src/backend/Northgate.Api
```

Expected: one migration, `20261205212006_InitialQuotes`.
