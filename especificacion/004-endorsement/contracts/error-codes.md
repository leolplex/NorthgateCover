# Error codes: Endorse a policy (R03)

Same format as 001 and 003. Reused unchanged: `AGENT_NAME_REQUIRED`, `AGENT_NAME_TOO_LONG` (003),
`INSURED_VALUE_REQUIRED`, `INSURED_VALUE_OUT_OF_RANGE`, `INSURED_VALUE_TOO_PRECISE` (001).

| Code | Field | Status | When | Message | Spec |
|---|---|---|---|---|---|
| `EFFECTIVE_DATE_REQUIRED` | effectiveDate | 400 | Missing or not a date | Enter the effective date. | FR-002 |
| `POLICY_NOT_FOUND` | null | 404 | No policy has the number | No policy has this number. | US2-AS1 |
| `POLICY_NOT_ACTIVE` | null | 422 | The policy is not Active | Policy {policyNumber} is not active and cannot be endorsed. | US2-AS6 |
| `ENDORSEMENT_DATE_OUT_OF_TERM` | effectiveDate | 422 | Before today or outside the term | The effective date must be between {earliest} and {termEndDate}. | FR-002, US2-AS2 |
| `ENDORSEMENT_DATE_BEFORE_CURRENT_VERSION` | effectiveDate | 422 | Before the latest version's effective date | The effective date cannot be before {currentEffectiveDate}, when the current version starts. | FR-002, US2-AS3 |
| `ENDORSEMENT_NO_CHANGE` | insuredValue | 422 | Same insured value as now | The insured value is already {insuredValue}. | US2-AS5 |
| `POLICY_CHANGED_CONCURRENTLY` | null | 409 | Another endorsement saved first | The policy was changed by someone else. Reload and try again. | Assumptions |
| `ENDORSEMENT_FAILED` | null | — | Client-only: no readable Problem body | The policy could not be endorsed. Check your connection and try again. | FR-006 |

`{earliest}` is the later of today and the start date.
