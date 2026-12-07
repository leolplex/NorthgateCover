# Implementation Plan: Policy history (R05)

**Branch**: `feat/006-history` | **Spec**: [spec.md](spec.md)

`GET /api/policies/{policyNumber}` returns the 003 Policy body (it already carries versions,
movements and premium in force) or 404 `POLICY_NOT_FOUND`. `IPolicyModule.GetPolicyAsync` reads
through `IPolicyStore.FindAsync` (no tracking). Frontend: a "Policy history" page that reuses
`IssuedPolicy`, extended with a versions list.

**Constitution Check**: spec first, small increments, tests from IDs, read-only (IV holds),
one error contract (code reused; client-only `POLICY_LOAD_FAILED`), all in the Policy module
(IX). **Pass.** No storage change; no research needed.
