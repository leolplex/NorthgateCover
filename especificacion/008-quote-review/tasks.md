# Tasks: Review of quotes (R07)

Tests first from the `008:` IDs (design-for-verification); each task is one green commit (a
migration is its own `generated` commit inside its task), within the size thresholds or with an
accurate `Size:` line (small-incremental-changes). Before each commit: `code-quality-loop`
pre-commit (find → fix → re-check) and `scripts/preflight.ps1 -Stage pre-commit` (shift-left).

## US1 — a quote needs review, and says why

- [X] T001 [US1] (behavior) `ReviewOptions` (`Review:InsuredValueThreshold`, default 1000000.00) bound in src/backend/Modules/Quoting/Northgate.Quoting.Infrastructure/QuotingModuleRegistration.cs; `Quote.ReviewRequirement` set at creation in src/backend/Modules/Quoting/Northgate.Quoting.Domain/Quote.cs, mapped to table `QuoteReviewRequirements`; `QuoteOptions.ReviewThreshold`; `CreatedQuote.Review` (needed and threshold; decision fields null); `QuoteDto.review`, `QuoteOptionsDto.reviewThreshold`. Migration `QuoteReviewRequirements` (generated commit first); the R01 upgrade and schema tests list the new tables and history row, R01's objects unchanged. Tests: Quoting domain (1,000,000.00 needs review, 999,999.99 does not: 008:US1-AS1/AS2, FR-001), API options and quote body, and a host with `Review:InsuredValueThreshold=500000` (008:SC-002, FR-006); re-record golden
- [X] T002 [US1] (behavior) Frontend: `review` in api-models; the quote document shows "Needs review: the insured value … is … or more."; the New quote form shows the threshold from the options (008:FR-002); specs in quote-result.spec.ts and quote-form.spec.ts

## US2 — review, then issue

- [X] T003 [US2] (behavior) `QuoteReview` entity + `QuoteReviews` table (unique QuoteId, append-only triggers; migration `QuoteReviews`, generated commit first); `IQuotingModule.ReviewQuoteAsync`, error codes in QuoteErrorCode.cs; `POST /api/quotes/{reference}/review` in src/backend/Northgate.Api/Quotes/ReviewQuoteEndpoint.cs; `CreatedQuote.Review` filled from the review. Tests: tests/backend/Northgate.Api.Tests/Quotes/ReviewQuoteTests.cs (US2-AS2..AS4, EC-001 race, EC-002, EC-003, FR-003 triggers); re-record golden
- [X] T004 [US2] (behavior) Policy: `IssuableQuote` carries the review; `IssueRules.CheckQuote` gives `QUOTE_REVIEW_REQUIRED` / `QUOTE_REVIEW_DECLINED` (PolicyErrorCode.cs); tests in Policy.Tests (IssueRules) and Api.Tests issue + lookup `blockedBy` (US2-AS1, AS2, AS3, FR-004)
- [X] T005 [US2] (behavior) Frontend: Find quote shows the review result and, for a valid quote needing review, Approve and Decline (reason) using the header name; `reviewQuote` in quote-api.ts; `QUOTE_REVIEW_FAILED`; spec quote-lookup.spec.ts (FR-003, FR-005)

## Finish

- [X] T006 (docs) README R07 (the rule, why, how to change it). As-built diagrams with the c4-architecture skill:
  - docs/architecture/c4-components-api.md gains `ReviewQuoteEndpoint`, `QuoteReview` and the `ReviewOptions` setting in the Quoting subgraph, and the review check in `IssueRules`;
  - docs/architecture/c4-containers.md gains the `QuoteReviews` table, the review route and the Find quote review actions;
  - docs/architecture/c4-dynamic-issue-policy.md shows the review check before the policy is saved;
  - the architecture guidance tests (tests/backend/Northgate.ArchitectureTests) still pass.
  Status Implemented; tasks [X].
- [X] T007 Run the reviewers on the branch and fix or justify each finding in its own increment:
  - `increment-reviewer` (kinds and sizes of every 008 commit);
  - `verification-reviewer` (every 008 ID has a test; contract and error catalogue match);
  - `quality-reviewer` via `code-quality-loop` pre-push (conventions, module boundaries AR-1..AR-5, append-only, security);
  - `preflight` pre-push (12 checks) last; record fixed and justified findings under this task.

  Fixed:
  - quality F1: the review threshold and the review state are required parameters (refactor).
  - quality F2: Find quote applies the reviewed quote and looks it up again after a 409 or 422
    refusal, so stale Approve and Decline go (behavior).
  - verification: FR-006 restart test; SC-001 tags; EC-003 100-character name and 1-character
    reason; REQUEST_MALFORMED on the review; an expired quote has no review actions; the check
    order (expired before already reviewed); `QuoteApi.reviewQuote` spec; the trigger test has its
    own host (tests).
  - verification contract: the 008 contract lists REQUEST_MALFORMED, says reason is ignored when
    approving, and notes the issue refusals; the reviewQuote request and 200 shapes are compared.
  - verification: every server code in the 008 catalogue is a module constant again, in .NET.
  - increment: wrong `Size:` counts and stale hashes in three unpushed commit messages reworded
    (the trees are unchanged).

  Justified:
  - quality F3, F4 and verification's unspecified behavior 1–5 and questions 1–3 and 5: recorded
    as spec Assumptions. These cover the threshold rule and turning review off, the trimmed
    decision, the reason ignored on approval, reviewing a quote whose start date has passed, the
    order of checks, how 002:FR-005 is read, and how EC-001 is proven.
  - verification question 4 (whoever priced a quote may approve it): already in the spec's
    Assumptions; there are no roles yet.
  - increment, splitting commits over the thresholds (T001, T003, T005, T002's 11 files) and moving
    `QuoteReview.Create` out of the generated commit: each commit builds and passes its tests, and
    the branch is squash-merged, so `main` gets 008 as one change. Rebuilding about 20 commits
    adds risk and changes nothing that ships.
  - increment, no feature flag: commits in the middle of the branch block issuing quotes of
    1,000,000.00 or more before Approve exists. They never reach `main` on their own (squash
    merge), so no user sees that state.

  Preflight pre-push: 12 checks, 0 failed.

Order: T001 → T003 → T004 (backend), T002 after T001, T005 after T003–T004, then T006 and T007.
MVP: T001–T004 (rule, review and issue block over the API).
