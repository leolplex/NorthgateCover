# Tasks: Cancel a policy (R04)

**Input**: [spec.md](spec.md), [plan.md](plan.md), [data-model.md](data-model.md), [contracts/](contracts/)

Tests first, IDs qualified `005:`; each task is one increment of the kind in brackets.

## Phase 1: Foundational

- [X] T001 (behavior) `PolicyStatus.Cancelled`, `PremiumMovementType.Cancellation`; status and premium in force derived from a CANCELLATION movement in src/backend/Modules/Policy/Northgate.Policy.Contracts/PolicyStatus.cs and src/backend/Modules/Policy/Northgate.Policy.Domain/Policy.cs; `CANCELLATION` code in src/backend/Modules/Policy/Northgate.Policy.Infrastructure/Persistence/PolicyConfiguration.cs
- [X] T002 (generated + behavior) Migration: filtered unique index on PremiumMovements(PolicyId) where Type = 'CANCELLATION' in src/backend/Modules/Policy/Northgate.Policy.Infrastructure/Persistence/Migrations/; store maps its violation to `ConcurrentChangeException` in PolicyStore.cs

## Phase 2: User Story 1 — Cancel an active policy (P1) 🎯 MVP

**Independent test**: cancel P-000001 on 2027-07-15 → Cancelled, −211.73, premium in force 0.00.

- [X] T003 [US1] (behavior) `Policy.Cancel(effectiveDate, agentName, now, calendar)` reusing EndorseRules' date checks and proration in src/backend/Modules/Policy/Northgate.Policy.Domain/Policy.cs; tests US1-AS1..AS4, US2-AS2..AS4, EC-001 in tests/backend/Modules/Policy/Northgate.Policy.Tests/Domain/PolicyCancelTests.cs
- [X] T004 [US1] (behavior) `IPolicyModule.CancelPolicyAsync`, `CancelPolicy` contract in src/backend/Modules/Policy/Northgate.Policy.Contracts/CancelPolicy.cs and PolicyModule.cs; tests in tests/backend/Modules/Policy/Northgate.Policy.Tests/Application/CancelPolicyTests.cs
- [X] T005 [US1] (behavior) `POST /api/policies/{policyNumber}/cancellation` in src/backend/Northgate.Api/Policies/CancelPolicyEndpoint.cs (+ DTO, Program.cs, ProblemResults); tests in tests/backend/Northgate.Api.Tests/Policies/CancelPolicyTests.cs; re-record the golden OpenAPI case
- [X] T006 [US1] (behavior) Page `CancelPolicy` in src/frontend/src/app/policies/cancel-policy.ts (route `policies/cancel`, nav link), `cancelPolicy` in policy-api.ts, `CANCELLATION_FAILED` in error-messages.ts, Cancelled/Cancellation names in issued-policy.ts; spec cancel-policy.spec.ts

## Phase 3: User Story 2 — Refusals (P1)

- [X] T007 [US2] (test) Over HTTP: unknown policy 404, cancelled twice 422 `POLICY_NOT_ACTIVE`, endorsing a cancelled policy 422, field errors 400, each saving nothing, in tests/backend/Northgate.Api.Tests/Policies/CancelPolicyTests.cs

## Phase 4: Polish

- [X] T008 (docs) README R04 lines
- [X] T009 (docs) Spec Status Implemented; mark tasks [X]; `scripts/preflight.ps1 -Stage pre-push` passes

## Dependencies

T001 → T002 → T003 → T004 → T005 → T006/T007 [P, different files] → T008 → T009.

## Implementation Strategy

MVP = T001–T005 (cancel over the API); then the page, refusal tests and polish.
