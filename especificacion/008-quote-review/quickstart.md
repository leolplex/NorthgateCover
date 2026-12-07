# Quickstart: Review of quotes (R07)

1. Start the API with the default `Review:InsuredValueThreshold` (1000000.00) and the frontend.
2. `POST /api/quotes` OFFICE, insured value 1,200,000.00 → 201 with
   `review {needed: true, threshold: 1000000.00, decision: null}`. At 999,999.99 → `needed: false`.
3. `POST /api/policies` for that quote → 422 `QUOTE_REVIEW_REQUIRED`.
4. `POST /api/quotes/{reference}/review` `{decision: "APPROVE", reviewerName: "Ana Garcia"}` → 200,
   review APPROVED by Ana Garcia today. The same request again → 409 `QUOTE_ALREADY_REVIEWED`.
5. `POST /api/policies` again → 201.
6. Another quote of 1,200,000.00 declined with a reason → issuing it gives 422
   `QUOTE_REVIEW_DECLINED`.
7. In the app: New quote shows the threshold hint; Find quote shows "Needs review: …" with
   Approve and Decline, using the name in the header.
8. Restart with `Review:InsuredValueThreshold=500000`: new quotes of 500,000.00 need review, and
   existing quotes keep their decision.
9. `scripts/preflight.ps1 -Stage pre-push` passes.
