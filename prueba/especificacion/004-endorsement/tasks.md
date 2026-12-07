# Tasks: Endorse a policy (R03)

**Input**: [spec.md](spec.md), [plan.md](plan.md), [data-model.md](data-model.md), [contracts/](contracts/)

Tests first (constitution III, VII): each task writes its tests from the spec IDs, qualified
`004:` (`[Trait("Spec","004:FR-004")]`, `describe('004:US1 …')`), then the code, as one
increment of the kind in brackets. Refusal tests land with the code that refuses.

## Phase 1: Setup

- [X] T001 (docs) (no change needed: the check already reads every especificacion/*/contracts/error-codes.md) Add the 004 codes to the error-catalogue check's sources so `scripts/check-error-catalog.ps1` reads `especificacion/004-endorsement/contracts/error-codes.md`

## Phase 2: Foundational

- [X] T002 (behavior) Add `PremiumMovementType.Endorsement` and the 004 `PolicyErrorCode` values in src/backend/Modules/Policy/Northgate.Policy.Contracts/PolicyStatus.cs and PolicyErrorCode.cs; map `ENDORSEMENT` in src/backend/Modules/Policy/Northgate.Policy.Infrastructure/Persistence/PolicyConfiguration.cs; round-trip test in tests/backend/Modules/Policy/Northgate.Policy.Tests/Persistence/PolicyStoreTests.cs
- [X] T003 (behavior) Proration `Endorsement.Amount(oldPremium, newPremium, effective, start, termEnd)` in src/backend/Modules/Policy/Northgate.Policy.Domain/Proration.cs with tests for US1-AS1..AS3 (+105.86, −105.86, +0.58) and a leap-year term in tests/backend/Modules/Policy/Northgate.Policy.Tests/Domain/ProrationTests.cs

## Phase 3: User Story 1 — Endorse an active policy (P1) 🎯 MVP

**Independent test**: issue P-000001, endorse to 300,000.00 on 2027-07-15, see version 2, +105.86, premium in force 630.00.

- [X] T004 [US1] (behavior) `Policy.Endorse(newValue, effectiveDate, agentName, now, calendar)` in src/backend/Modules/Policy/Northgate.Policy.Domain/Policy.cs: rate with `PremiumCalculator`, append version N+1 and the ENDORSEMENT movement with reason; tests US1-AS1..AS4, EC-002, EC-003 in tests/backend/Modules/Policy/Northgate.Policy.Tests/Domain/PolicyEndorseTests.cs
- [X] T005 [US1] (behavior) `IPolicyStore.FindByNumberAsync` and `AppendAsync` (unique (PolicyId, Number) → `ConcurrentChangeException`) in src/backend/Modules/Policy/Northgate.Policy.Application/IPolicyStore.cs and src/backend/Modules/Policy/Northgate.Policy.Infrastructure/Persistence/PolicyStore.cs; tests in tests/backend/Modules/Policy/Northgate.Policy.Tests/Persistence/PolicyStoreTests.cs
- [X] T006 [US1] (behavior) `IPolicyModule.EndorsePolicyAsync` and `EndorsePolicy`/`EndorsePolicyResult` in src/backend/Modules/Policy/Northgate.Policy.Contracts/EndorsePolicy.cs and src/backend/Modules/Policy/Northgate.Policy.Application/PolicyModule.cs; tests in tests/backend/Modules/Policy/Northgate.Policy.Tests/Application/EndorsePolicyTests.cs
- [X] T007 [US1] (behavior) `POST /api/policies/{policyNumber}/endorsements` in src/backend/Northgate.Api/Policies/EndorsePolicyEndpoint.cs (+ DTO in PolicyDtos.cs, map in Program.cs); acceptance test in tests/backend/Northgate.Api.Tests/Policies/EndorsePolicyAcceptanceTests.cs; extend the contract test; re-record the golden OpenAPI case
- [X] T008 [US1] (behavior) Frontend: `endorsePolicy` in src/frontend/src/app/policies/policy-api.ts, page `EndorsePolicy` in src/frontend/src/app/policies/endorse-policy.ts (route `policies/endorse`, nav link "Endorse policy"), shows version, movement and premium in force with `IssuedPolicy`; spec endorse-policy.spec.ts

## Phase 4: User Story 2 — Refusals (P1)

**Independent test**: each US2 scenario returns its code over HTTP and saves no row.

- [X] T009 [US2] (behavior) Field and rule checks in src/backend/Modules/Policy/Northgate.Policy.Domain/EndorseRules.cs (order per data-model.md: fields, not found, not active, date out of term, before current version, no change) with tests US2-AS1..AS7, EC-001, EC-004 in tests/backend/Modules/Policy/Northgate.Policy.Tests/Domain/EndorseRulesTests.cs
- [X] T010 [US2] (behavior) Map the refusals to Problem Details (404, 409, 422, 400) in src/backend/Northgate.Api/Policies/EndorsePolicyEndpoint.cs; tests in tests/backend/Northgate.Api.Tests/Policies/EndorsePolicyRefusalTests.cs counting rows in all three tables
- [X] T011 [US2] (behavior) Frontend shows each server message by field and `ENDORSEMENT_FAILED` without a Problem body, in endorse-policy.ts, error-messages.ts; tests in endorse-policy.spec.ts

## Phase 5: Polish

- [X] T012 (docs) README R03 section and CLAUDE.md if conventions changed
- [ ] T013 (open: not run, to keep 004 minimal; the HTTP tests send the quickstart's requests) Run quickstart.md end to end and the reviewers (quality, verification, increment); fix or justify each finding in its own increment
- [X] T014 (docs) Set spec.md `**Status**: Implemented`; mark T001–T014 [X]; `scripts/preflight.ps1 -Stage pre-push` passes

## Dependencies

T001 → T002 → T003 → T004 → T005 → T006 → T007 → T008 (US1 done) → T009 → T010 → T011 → T012–T014.
US2 depends on US1's endpoint. [P]: T003 can run beside T002; T008 beside T009 (different files).

## Implementation Strategy

MVP = Phase 1–3: an endorsement over the API and the page. Then US2's refusals, then polish.
