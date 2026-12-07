# Quickstart: Traceability of premium movements (NFR1)

1. Issue P-000001 as Ana Garcia (004's quickstart, steps 1–3), then endorse it to 300,000.00 as
   Ben Ruiz (004).
2. `POST /api/policies/P-000001/cancellation` `{effectiveDate: "2027-07-15", agentName: "Ana Garcia"}`
   → 400 `CANCELLATION_REASON_REQUIRED` "Enter why the policy is cancelled, in 500 characters or
   fewer." Nothing is recorded.
3. The same request with `reason: "Business closed"` → 200, status CANCELLED.
4. `GET /api/policies/P-000001`: three movements, each with `recordedBy`, `recordedAt` and
   `reason`. They read "Issued from quote Q-000001", the endorsement's old and new values, and
   "Business closed".
5. The Cancel policy page asks for a reason. Policy history shows who, when and why for every
   movement.
6. In the database, `UPDATE PremiumMovements …` or `DELETE FROM PremiumMovements` is refused.
7. `scripts/preflight.ps1 -Stage pre-push` passes, including the error catalogue check.
