# Quickstart: Policy history (R05)

1. Issue P-000001 as in 004's quickstart (steps 1–3), endorse it to 300,000.00 (004) and cancel it
   (005 step 2).
2. `GET /api/policies/P-000001` → 200: versions 1 and 2, movements ISSUE +420.00, ENDORSEMENT and
   CANCELLATION in the order recorded, status CANCELLED, premium in force 0.00.
3. `GET /api/policies/P-999999` → 404 `POLICY_NOT_FOUND` "No policy has this number."
4. The "Policy history" page with P-000001 shows the same summary, versions and movements.
5. `scripts/preflight.ps1 -Stage pre-push` passes.
