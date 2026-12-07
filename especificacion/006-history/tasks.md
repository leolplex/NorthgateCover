# Tasks: Policy history (R05)

- [X] T001 [US1] (behavior) `IPolicyStore.FindAsync`, `IPolicyModule.GetPolicyAsync`, `GET /api/policies/{policyNumber}` in src/backend/Northgate.Api/Policies/GetPolicyEndpoint.cs; tests in tests/backend/Northgate.Api.Tests/Policies/GetPolicyTests.cs; re-record the golden OpenAPI case
- [X] T002 [US1] (behavior) "Policy history" page src/frontend/src/app/policies/policy-history.ts (route `policies/history`, nav link), `getPolicy` in policy-api.ts, versions in issued-policy.ts, `POLICY_LOAD_FAILED`; spec policy-history.spec.ts
- [X] T003 (docs) README R05; Status Implemented; tasks [X]; pre-push passes
- [X] T004 (docs) Update the as-built diagrams with the c4-architecture skill: components and
  containers cover endorse, cancel and history (7bdf523).
- [X] T005 Run the reviewers on the branch and fix or justify each finding in its own increment.
  Fixed: movement order made explicit (b63fd20); who/why asserted, FR-002/FR-004 tags (389793d).
  Justified, no change:
  - 378258e's Size line: the count (313) is right; the page is 124 and its spec 150 lines.
  - A malformed number (`abc`) gives `POLICY_NOT_FOUND`, as in 004.
  - A 500 is the shared `INTERNAL_ERROR` path, tested in 001; a policy with only its issue
    movement is covered by 003's tests.
  - Later movements show who but not the business day; R03 stores no business date for them.
