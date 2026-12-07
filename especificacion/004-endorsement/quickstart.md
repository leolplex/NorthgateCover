# Quickstart: Endorse a policy (R03)

1. Run the API with `BusinessCalendar__FixedNow=2027-01-10T10:00:00+01:00` on a scratch database.
2. `POST /api/quotes` Retail shop, 200000.00, start 2027-01-15 → Q-000001; `POST /api/policies` → P-000001.
3. Restart with `FixedNow=2027-07-15T10:00:00+02:00`.
4. `POST /api/policies/P-000001/endorsements` `{insuredValue: 300000.00, effectiveDate: "2027-07-15", agentName: "Ana"}`
   → 200, version 2 at 630.00, movement ENDORSEMENT +105.86, premiumInForce 630.00.
5. Same request again → 422 `ENDORSEMENT_NO_CHANGE`. Effective 2028-01-15 → 422 `ENDORSEMENT_DATE_OUT_OF_TERM`.
   `P-999999` → 404 `POLICY_NOT_FOUND`.
6. In the app: "Endorse policy" page, same inputs, shows the version, the movement and the premium in force.
7. `scripts/preflight.ps1 -Stage pre-push` passes.
