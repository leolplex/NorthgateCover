# Tasks: Review of quotes (R07)

Tests first from the `008:` IDs; each task is one green commit (a migration is its own
`generated` commit inside its task).

## US1 — a quote needs review, and says why

- [ ] T001 [US1] (behavior) `ReviewOptions` (`Review:InsuredValueThreshold`, default 1000000.00) bound in src/backend/Modules/Quoting/Northgate.Quoting.Infrastructure/QuotingModuleRegistration.cs; `Quote.ReviewThreshold` set at creation in src/backend/Modules/Quoting/Northgate.Quoting.Domain/Quote.cs; `QuoteOptions.ReviewThreshold`; `CreatedQuote.Review` (needed and threshold; decision fields null); `QuoteDto.review`, `QuoteOptionsDto.reviewThreshold`. Migration `QuoteReviewThreshold` (generated commit first). Tests: Quoting domain (1,000,000.00 needs review, 999,999.99 does not: 008:US1-AS1/AS2, FR-001), API options and quote body, and a host with `Review:InsuredValueThreshold=500000` (008:SC-002, FR-006); re-record golden
- [ ] T002 [US1] (behavior) Frontend: `review` in api-models; the quote document shows "Needs review: the insured value … is … or more."; the New quote form shows the threshold from the options (008:FR-002); specs in quote-result.spec.ts and quote-form.spec.ts

## US2 — review, then issue

- [ ] T003 [US2] (behavior) `QuoteReview` entity + `QuoteReviews` table (unique QuoteId, append-only triggers; migration `QuoteReviews`, generated commit first); `IQuotingModule.ReviewQuoteAsync`, error codes in QuoteErrorCode.cs; `POST /api/quotes/{reference}/review` in src/backend/Northgate.Api/Quotes/ReviewQuoteEndpoint.cs; `CreatedQuote.Review` filled from the review. Tests: tests/backend/Northgate.Api.Tests/Quotes/ReviewQuoteTests.cs (US2-AS2..AS4, EC-001 race, EC-002, EC-003, FR-003 triggers); re-record golden
- [ ] T004 [US2] (behavior) Policy: `IssuableQuote` carries the review; `IssueRules.CheckQuote` gives `QUOTE_REVIEW_REQUIRED` / `QUOTE_REVIEW_DECLINED` (PolicyErrorCode.cs); tests in Policy.Tests (IssueRules) and Api.Tests issue + lookup `blockedBy` (US2-AS1, AS2, AS3, FR-004)
- [ ] T005 [US2] (behavior) Frontend: Find quote shows the review result and, for a valid quote needing review, Approve and Decline (reason) using the header name; `reviewQuote` in quote-api.ts; `QUOTE_REVIEW_FAILED`; spec quote-lookup.spec.ts (FR-003, FR-005)

## Finish

- [ ] T006 (docs) README R07 (the rule, why, how to change it); as-built diagrams; Status Implemented; tasks [X]; pre-push passes

Order: T001 → T003 → T004 (backend), T002 after T001, T005 after T003–T004, then T006.
MVP: T001–T004 (rule, review and issue block over the API).
