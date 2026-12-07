# Data model: Case view (011)

Nothing new is stored. A **case** is worked out in the browser (research R-1) from:

- `QuoteToIssue` (003, `GET /api/quotes/{reference}`): `quote`, `status` (`VALID`, `EXPIRED`,
  `ISSUED`), `policyNumber`, `blockedBy`.
- `Policy` (006, `GET /api/policies/{number}`), when `status` is `ISSUED`: `status` (`ACTIVE`,
  `CANCELLED`, `EXPIRED`), versions, movements, premium in force.

## Case

| Field | From |
|---|---|
| `reference` | `quote.reference` (the case's address) |
| `businessName`, `businessType` | `quote` |
| `quote` | `QuoteToIssue.quote` |
| `issueStatus`, `blockedBy` | `QuoteToIssue` |
| `policy` | `Policy` or null |
| `steps` | below |
| `activity` | below |

## Case steps

Each step has a state: `done`, `current`, `notYet`, `notNeeded` or `stopped` (with the reason
shown). Rules, top to bottom, first match wins:

| Step | State |
|---|---|
| Quote | always `done` |
| Review | `notNeeded` if `!review.needed`; `done` if `APPROVED`; `stopped` "Declined by {reviewer}: {reason}" if `DECLINED`; `stopped` "Expired on {validUntil}" if `EXPIRED`; else `current` |
| Policy | `done` if `ISSUED`; `notYet` if Review is `current` or `stopped`; `stopped` with `blockedBy.message` if `blockedBy` is set (expired, start date passed); else `current` |
| Changes | `notYet` unless `ISSUED`; `current` if the policy is `ACTIVE`; `done` "Cancelled" or "Expired" otherwise |

The actions offered follow the current step (FR-003): Review → Approve / Decline; Policy → Issue;
Changes → Endorse / Cancel; any `stopped` → New quote.

## Case activity

Oldest first (FR-007):

| Entry | From | Who |
|---|---|---|
| Priced | `quote.createdOn` | not recorded (spec Assumptions) |
| Approved / Declined | `review.reviewedOn` | `review.reviewerName` |
| Issued, Endorsed, Cancelled | each `movement` by `recordedOn` | `movement.recordedBy` |

## Quote search item (API, new)

`GET /api/quotes?q=&page=&pageSize=` returns one page, newest quote first, of:

| Field | Meaning |
|---|---|
| `reference` | Quote reference |
| `businessName` | As priced |
| `createdOn` | Date priced |
| `annualPremium` | From the breakdown |
| `reviewNeeded`, `reviewDecision` | `APPROVED`, `DECLINED` or null |
| `issueStatus` | `VALID`, `EXPIRED` or `ISSUED`, as 003 FR-015 |
| `policyNumber` | Set when `ISSUED` |

Paging fields as 007: `page`, `pageSize`, `totalItems`, `totalPages`. `q` in the form of a
quote reference (`Q-` and digits, trimmed, ignoring case) matches that reference only, and finds
nothing if no quote has it (EC-002). Any other `q` matches part of the business name ignoring
case. Empty `q` lists every quote.
