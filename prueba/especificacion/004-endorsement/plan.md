# Implementation Plan: Endorse a policy (R03)

**Branch**: `feat/004-endorsement` | **Date**: 2026-12-06 | **Spec**: [spec.md](spec.md)

## Summary

Add `POST /api/policies/{policyNumber}/endorsements` to the Policy module. The Policy aggregate
gains `Endorse(...)`: it rates the new insured value with `PremiumCalculator`, appends version N+1
and one ENDORSEMENT movement with the prorated amount. The frontend gets an "Endorse policy" page.
No new tables and no migration: versions and movements are appended to the existing tables.

## Technical Context

- **Stack**: .NET 10 / EF Core 10 on SQLite; Angular 20 (unchanged from 003).
- **Module**: Policy only. It does not need Quoting: the business type is on the policy.
- **Storage**: `PolicyVersions` and `PremiumMovements` (003). Movement type is a text code, so
  `ENDORSEMENT` needs no schema change. The unique index (PolicyId, Number) on versions stops
  two concurrent endorsements from both writing version N+1.
- **Testing**: xUnit domain tests for the proration (spec US1-AS1..AS3), API tests for each
  refusal, a Vitest spec for the page.
- **Performance/scale**: one policy per request; no concern.

## Constitution Check

| Principle | How this plan meets it |
|---|---|
| I. Specification First | spec.md, contracts/ and this plan precede the code. |
| II. Small Incremental Changes | Tasks: domain → store → module → endpoint → page, one kind per commit. |
| III. Business Rules Proven by Tests | Proration and refusals are tested from the spec IDs first. |
| IV. Traceable, Immutable Movements | Only appends; the 003 triggers keep rejecting UPDATE/DELETE. |
| V. One Error Contract | New codes go in contracts/error-codes.md, then through `ProblemResults`. |
| VI. Shift Left / VII. Verification / VIII. Quality loop | Same preflight, tests carry `004:` IDs, reviewers before push. |
| IX. Modular Monolith | All code inside Policy; host only maps the route. |

Gate: **pass**, no violations.

## Project Structure

### Documentation (this feature)

```text
especificacion/004-endorsement/
├── spec.md  plan.md  research.md  data-model.md  quickstart.md
└── contracts/  openapi.yaml  error-codes.md
```

### Source Code (touched)

```text
src/backend/Modules/Policy/
├── Northgate.Policy.Contracts/     EndorsePolicy request/result, new error codes, PremiumMovementType.Endorsement
├── Northgate.Policy.Domain/        Policy.Endorse, EndorseRules (dates, no change), proration
├── Northgate.Policy.Application/   PolicyModule.EndorsePolicyAsync, IPolicyStore.FindByNumberAsync / SaveAsync
└── Northgate.Policy.Infrastructure PolicyStore (append version + movement), ENDORSEMENT code
src/backend/Northgate.Api/Policies/ EndorsePolicyEndpoint (route + DTO only)
src/frontend/src/app/policies/      endorse-policy.ts (page), policy-api.ts endorsePolicy
tests/backend/...Policy.Tests, ...Api.Tests/Policies/   tests/frontend specs next to the code
```

## Complexity Tracking

None.
