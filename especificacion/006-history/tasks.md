# Tasks: Policy history (R05)

- [X] T001 [US1] (behavior) `IPolicyStore.FindAsync`, `IPolicyModule.GetPolicyAsync`, `GET /api/policies/{policyNumber}` in src/backend/Northgate.Api/Policies/GetPolicyEndpoint.cs; tests in tests/backend/Northgate.Api.Tests/Policies/GetPolicyTests.cs; re-record the golden OpenAPI case
- [X] T002 [US1] (behavior) "Policy history" page src/frontend/src/app/policies/policy-history.ts (route `policies/history`, nav link), `getPolicy` in policy-api.ts, versions in issued-policy.ts, `POLICY_LOAD_FAILED`; spec policy-history.spec.ts
- [X] T003 (docs) README R05; Status Implemented; tasks [X]; pre-push passes
