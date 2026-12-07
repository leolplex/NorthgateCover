# Error codes: Cancel a policy (R04)

Reused unchanged: `EFFECTIVE_DATE_REQUIRED`, `POLICY_NOT_FOUND`, `POLICY_NOT_ACTIVE`,
`ENDORSEMENT_DATE_OUT_OF_TERM`, `ENDORSEMENT_DATE_BEFORE_CURRENT_VERSION`,
`POLICY_CHANGED_CONCURRENTLY` (004), `AGENT_NAME_REQUIRED`, `AGENT_NAME_TOO_LONG` (003).

| Code | Field | Status | When | Message | Spec |
|---|---|---|---|---|---|
| `CANCELLATION_FAILED` | null | — | Client-only: no readable Problem body | The policy could not be cancelled. Check your connection and try again. | FR-006 |
