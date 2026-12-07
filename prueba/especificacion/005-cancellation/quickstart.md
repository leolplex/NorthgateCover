# Quickstart: Cancel a policy (R04)

1. Issue P-000001 as in 004's quickstart (steps 1–3), clock on 2027-07-15.
2. `POST /api/policies/P-000001/cancellation` `{effectiveDate: "2027-07-15", agentName: "Ana"}` → 200,
   status CANCELLED, movement CANCELLATION −211.73, premium in force 0.00.
3. Same request again → 422 `POLICY_NOT_ACTIVE`; an endorsement → 422 `POLICY_NOT_ACTIVE`.
4. "Cancel policy" page with the same inputs shows the cancelled policy.
5. `scripts/preflight.ps1 -Stage pre-push` passes.
