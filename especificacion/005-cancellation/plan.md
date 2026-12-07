# Implementation Plan: Cancel a policy (R04)

**Branch**: `feat/005-cancellation` | **Date**: 2026-12-07 | **Spec**: [spec.md](spec.md)

## Summary

`POST /api/policies/{policyNumber}/cancellation` in the Policy module. `Policy.Cancel(...)` checks
the R03 date rules, appends one CANCELLATION movement with the prorated refund, and the derived
status becomes Cancelled. A "Cancel policy" page in the frontend.

## Technical Context

- **Stack**: unchanged (.NET 10, EF Core 10 on SQLite, Angular 20).
- **Module**: Policy only.
- **Storage**: one new movement row. A migration adds a filtered unique index on
  PremiumMovements(PolicyId) where Type = 'CANCELLATION', so a policy is cancelled at most once,
  also under concurrency.
- **Testing**: domain tests for the refund (US1-AS1..AS3), API tests for each refusal, a Vitest
  spec for the page.

## Constitution Check

I spec first · II small increments · III rules proven by tests · IV append-only (movement insert
only) · V one error contract (codes reused; one client-only code added) · VI–VIII same gates ·
IX all code in Policy, host maps the route. **Pass**, no violations.

## Project Structure

```text
especificacion/005-cancellation/  spec plan research data-model quickstart contracts/
src/backend/Modules/Policy/       Contracts (CancelPolicy, Cancelled, Cancellation) · Domain (Policy.Cancel)
                                  Application (PolicyModule.CancelPolicyAsync) · Infrastructure (code, index migration)
src/backend/Northgate.Api/Policies/CancelPolicyEndpoint.cs
src/frontend/src/app/policies/cancel-policy.ts
```

## Complexity Tracking

None.
