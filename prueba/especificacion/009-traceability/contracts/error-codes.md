# Error codes: Traceability of premium movements (NFR1)

Reused unchanged: everything 005's cancellation already returns (`EFFECTIVE_DATE_REQUIRED`,
`AGENT_NAME_REQUIRED`, `AGENT_NAME_TOO_LONG`, `POLICY_NOT_FOUND`, `POLICY_NOT_ACTIVE`, the date
rules, `POLICY_CHANGED_CONCURRENTLY`).

| Code | Field | Status | When | Message | Spec |
|---|---|---|---|---|---|
| `CANCELLATION_REASON_REQUIRED` | `reason` | 400 | a cancellation with no reason, only spaces, or over 500 characters after trimming | Enter why the policy is cancelled, in 500 characters or fewer. | FR-002, US2-AS2, EC-002 |

- It is listed with the other field errors of the same request (EC-003), before the policy is
  looked up.
