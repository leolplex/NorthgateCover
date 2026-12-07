# Tasks: Traceability of premium movements (NFR1)

Write tests first from the `009:` IDs (design-for-verification). Each task is one green commit,
within the size thresholds or with an accurate `Size:` line (small-incremental-changes). Before
each commit, run `code-quality-loop` pre-commit (find → fix → re-check) and
`scripts/preflight.ps1 -Stage pre-commit` (shift-left). No migration: the schema does not change.

## US2: the agent says why a policy is cancelled

- [X] T001 [US2] (behavior) Backend cancellation reason:
  - **Contracts**: `CancelPolicy` gains `Reason` in
    src/backend/Modules/Policy/Northgate.Policy.Contracts/EndorsePolicy.cs.
    `CANCELLATION_REASON_REQUIRED` and its message go in
    src/backend/Modules/Policy/Northgate.Policy.Contracts/PolicyErrorCode.cs.
  - **Domain**: `EndorseRules.CheckReason` (trim, 1–500, `ReasonMaxLength` static property) in
    src/backend/Modules/Policy/Northgate.Policy.Domain/EndorseRules.cs. `Policy.Cancel` takes the
    reason and records it instead of "Policy cancelled", in
    src/backend/Modules/Policy/Northgate.Policy.Domain/Policy.cs.
  - **Application**: `CancelPolicyAsync` adds the reason error to the field errors before
    `ChangeAsync`, in src/backend/Modules/Policy/Northgate.Policy.Application/PolicyModule.cs.
  - **API**: `CancelPolicyRequestDto.Reason` in src/backend/Northgate.Api/Policies/PolicyDtos.cs,
    passed on by src/backend/Northgate.Api/Policies/CancelPolicyEndpoint.cs.
  - **Existing tests**: add `reason` to the cancellation calls in
    tests/backend/Northgate.Api.Tests/Policies/CancelPolicyTests.cs and in
    tests/backend/Modules/Policy/Northgate.Policy.Tests/Domain/PolicyCancelTests.cs. No contract
    test compared 005's request, so none changed here. T007 adds
    `Feature_009_cancelPolicy_request_matches_the_contract`.
  - **New tests**:
    - Domain: the reason is recorded and trimmed; empty, spaces only and 501 characters are
      refused; exactly 500 is accepted (009:FR-002, EC-002).
    - API: "Business closed" is saved and shown in the history (009:US2-AS1). No reason gives 400
      `CANCELLATION_REASON_REQUIRED` and nothing is recorded (009:US2-AS2). No date, no name and
      no reason are listed together (009:EC-003).
  - Re-record the golden responses. Spec Status becomes "In progress", so the catalogue check
    enforces the new code.
- [X] T002 [US2] (behavior) Frontend:
  - `reason` in `CancelPolicyRequest` in src/frontend/src/app/core/api/api-models.ts.
  - src/frontend/src/app/policies/cancel-policy.ts gains a required "Reason" textarea
    (`name="reason"`), sent with the request. The server's `reason` error shows on the field.
  - Spec in src/frontend/src/app/policies/cancel-policy.spec.ts: the reason is sent, and the
    error shows on the field (009:US2-AS3, FR-002).

## US1 and US3: every movement says who, when and why, and never changes

- [X] T003 [US1] (test) API test tests/backend/Northgate.Api.Tests/Policies/TraceabilityTests.cs:
  - P-000001 is issued by Ana Garcia, endorsed by Ben Ruiz to 300,000.00, and cancelled by Ana
    Garcia with "Business closed".
  - The history has three movements, each with a non-empty `recordedBy`, `recordedAt` and
    `reason`, with the expected values and in the recorded order (009:US1-AS1, US1-AS2, FR-001,
    FR-004, SC-001).
  - Movements recorded at 23:59 and at 00:01 Madrid keep their exact instants (009:EC-001).
- [X] T004 [US3] (test) In the same TraceabilityTests.cs, for each movement type, UPDATE and
  DELETE on `PremiumMovements` are refused and the row reads back unchanged (009:US3-AS1, FR-003,
  SC-002).
- [X] T005 [US3] (test) Architecture test in
  tests/backend/Northgate.ArchitectureTests/PremiumMovementImmutabilityTests.cs:
  - `PremiumMovement` has only get-only public properties.
  - No public member of `IPolicyStore` or `PolicyStore` is named Update*, Remove* or Delete*.
  - Tags: 009:US3-AS2, FR-003.

## Finish

- [X] T006 (docs) README:
  - An NFR1 section: what is recorded, the append-only triggers, the cancellation reason, and the
    tests that prove it (FR-005, SC-003).
  - Remove "NFR1 is not started".
  - Mark the spec Implemented and the tasks [X].
  - If a diagram names the cancellation request or the movement fields, update it with the
    c4-architecture skill (docs/architecture/c4-dynamic-*.md).
- [X] T007 Run the reviewers on the branch, and fix or justify each finding in its own increment:
  - `increment-reviewer` (kinds and sizes of every 009 commit);
  - `verification-reviewer` (every 009 ID has a test; the contract and the error catalogue
    match);
  - `quality-reviewer` via `code-quality-loop` pre-push (conventions, AR-1..AR-5, append-only,
    security);
  - last, `preflight` pre-push (12 checks).

  Record the fixed and justified findings under this task.

  **Fixed**:
  - quality F1, F7: no `maxlength` on the reason field, so the server's 500-character error is
    the one shown (a78d8d5).
  - quality F6: `Policy.Cancel` checks the reason itself, not only its caller (2165035).
  - quality F2, F4, F5 and the verification edges: FR-006 traits, a padded 501 and a trimmed
    500, the reason checked before the policy lookup, EC-003 counted before the request, amount
    and effective date in the unchanged check (3479485).
  - quality F3: a source scan for EF calls or SQL that change or remove movements (312ec4c).
  - `Policy.Versions` and `Movements` return read-only wrappers (b326533).
  - quality F9, verification: a contract test for the cancelPolicy request (1d875d2).
  - verification: "when" was only an instant, so EC-001 could not show the Madrid date. Every
    movement now carries `recordedOn` (5558e94, 962911e).
  - verification questions 1–5: spec assumptions on the 500 count, line breaks and the only
    client; FR-004 says what "when" is; 005's contract points to 009; T001's text corrected
    (f95e9f6).
  - preflight pre-push: FR-005 had no test; `TraceabilityReadmeTests` checks the README section
    and that the tests it names exist (81d752e).

  **Justified**:
  - increment: 4c7825c's message does not mention the spec Status change, and the Cancel page
    sends no reason until 0929df8, so the page is refused in between. Both are inside one
    branch that is squash-merged, so main never holds the gap; rewording pushed history is not
    worth it.
  - increment: 0929df8 carries a one-line format hunk in a file it changes anyway. Kept.
  - quality: "who" is the typed agent name, as in 003–008; verifying identity is out of scope
    (README, "Agent identity").

## Order

- T001, then T002 (the frontend needs the new field).
- T003 and T004 after T001, because the history must hold the typed reason. T005 can run any
  time.
- Then T006 and T007.

**MVP**: T001 and T003. They give the real "why", and one proof across a policy's life.
