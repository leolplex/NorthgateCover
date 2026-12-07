# Implementation Plan: Review of quotes (R07)

**Branch**: `feat/008-quote-review` | **Spec**: [spec.md](spec.md) | **Contracts**:
[openapi.yaml](contracts/openapi.yaml), [error-codes.md](contracts/error-codes.md)

## Quoting module (owns quotes and their reviews)

- **Setting**: `ReviewOptions` bound to `Review:InsuredValueThreshold` (default 1000000.00) in
  `QuotingModuleRegistration`, read at startup (FR-006).
- **Quote**: gains `ReviewRequirement` (`Threshold`, INTEGER cents): present when the quote needed
  review at creation, else null (FR-001). It is mapped to its own table `QuoteReviewRequirements`
  (key `QuoteId`), saved with the quote, because the `Quotes` table stays R01's byte for byte
  (002:FR-006, `r01-quotes-schema.sql`). Migration `QuoteReviewRequirements`.
- **QuoteReview** (new, append-only): `QuoteId` (unique), `Decision` (`APPROVED`/`DECLINED`),
  `ReviewerName`, `Reason` (null for an approval), `ReviewedAt`, `ReviewedOn` (business date).
  Migration `QuoteReviews`: the table, its unique index (EC-001: the second insert fails →
  `QUOTE_ALREADY_REVIEWED`).
- Both tables reject UPDATE and DELETE (triggers). A database written by R01 gets these two
  migrations and keeps every R01 object and row unchanged (002:FR-005).
- **IQuotingModule**: `CreatedQuote` gains `Review` (`Needed`, `Threshold`, `Decision`,
  `ReviewerName`, `ReviewedOn`, `Reason`); `QuoteOptions` gains `ReviewThreshold`; new
  `ReviewQuoteAsync(ReviewQuote)` checks fields (decision, reviewer name 1–100, reason 1–500 for a
  decline), then not found → 404, expired → 422 `QUOTE_EXPIRED`, not needed → 422, already
  reviewed → 409, then saves. Today from `BusinessCalendar`, read once.

## Policy module

`IssuableQuote` carries the review; `IssueRules.CheckQuote` adds, after expiry and start date:
needs review with no decision → `QUOTE_REVIEW_REQUIRED`, declined → `QUOTE_REVIEW_DECLINED`
(422, field `quoteReference`). So Find quote's `blockedBy` shows it too (FR-004).

## API (host maps only)

`POST /api/quotes/{reference}/review` `{decision, reviewerName, reason}` → 200 Quote (with
`review`) | 400 | 404 | 409 | 422. `QuoteDto` gains `review`; `QuoteOptionsDto` gains
`reviewThreshold`. Golden OpenAPI re-recorded.

## Frontend

The quote document shows "Needs review: …" or the review result; the New quote form shows "Quotes
of €1,000,000.00 or more need review before a policy can be issued." from the options; Find quote
offers Approve and Decline (with a reason) for a valid quote that needs review, using the
header's name as the reviewer.

## Constitution Check

Spec first; one increment per task; tests from IDs (SC-002 runs a host with another threshold);
append-only review records with triggers (IV); errors in the catalogue first; today only from
`BusinessCalendar`; Quoting owns its new table, Policy reads the review only through
`IQuotingModule` (IX). **Pass.** No research needed: settings binding and migrations follow the
existing `BusinessCalendar` options and Policy migrations.
