# Tasks: Search policies (R06)

One story (US1); each task is one green commit, tests first from the `007:` IDs.

- [X] T001 [US1] (behavior) Expired status (FR-005, EC-003): `PolicyStatus.Expired`; `Policy.StatusOn(today)` and premium in force 0.00 unless Active, in src/backend/Modules/Policy/Northgate.Policy.Domain/Policy.cs; `PolicyModule` maps with today from `BusinessCalendar`; frontend `PolicyStatus` gains `'EXPIRED'` (name "Expired") in src/frontend/src/app/core/api/api-models.ts, issued-policy.ts and policy-timeline.ts. Tests: tests/backend/Modules/Policy/Northgate.Policy.Tests/Domain/PolicyStatusTests.cs (Active on the term end date, Expired the day after, Cancelled wins) and a `GetPolicyTests` case after the term; re-record the golden OpenAPI case
- [X] T002 [US1] (behavior) `GET /api/policies` search: `SEARCH_PAGE_INVALID`, `SEARCH_STATUS_INVALID` in PolicyErrorCode.cs; `PolicySearch`/`PolicySearchPage` contracts; `IPolicyStore.SearchAsync` in src/backend/Modules/Policy/Northgate.Policy.Infrastructure/Persistence/PolicyStore.cs; `IPolicyModule.SearchPoliciesAsync`; src/backend/Northgate.Api/Policies/SearchPoliciesEndpoint.cs and DTOs; Program.cs. Tests: tests/backend/Northgate.Api.Tests/Policies/SearchPoliciesTests.cs (US1-AS1..AS5, EC-001, EC-002, FR-002, FR-006 read-only); re-record the golden case
- [X] T003 [US1] (behavior) "Search policies" page src/frontend/src/app/policies/search-policies.ts (route `policies/search`, nav link, text, status select, Previous/Next, rows linking to `policies/history?number=`), `searchPolicies` in policy-api.ts, history page opens `?number=` on load, `POLICY_SEARCH_FAILED`; spec search-policies.spec.ts (FR-007, FR-004)
- [X] T004 (docs) README R06; as-built diagrams (search endpoint); Status Implemented; tasks [X]; pre-push passes

Order: T001 → T002 → T003 → T004 (T003 needs T002's contract). MVP: T001–T002 (search over the API).
