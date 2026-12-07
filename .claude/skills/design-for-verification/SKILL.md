---
name: design-for-verification
description: "Make intent executable: turn acceptance criteria into tests before implementing, express service expectations as contract tests and schema validation, keep scenario datasets and regression replays in the repo, and keep tests deterministic. Use when implementing a spec requirement or user story, changing the API contract, writing or fixing tests, or when a test is flaky."
---

# Design for Verification

Source pattern: [especificacion/Patterns/Design for Verification.md](../../../prueba/especificacion/Patterns/Design%20for%20Verification.md).

Expected behavior is written down **before** implementation and lives next to the code as **executable** evidence. Review then asks "does the implementation satisfy the defined expectations?" instead of "does this code look reasonable?". The verification artifacts are part of the implementation: they land in the same increment as the code they verify, never as a follow-up.

## Traceability

Every expectation has an ID from the spec in `especificacion/`, and every test that proves it carries that ID:

- `FR-###`: a functional requirement.
- `US<n>-AS<m>`: acceptance scenario `m` of user story `n`, written Given/When/Then.
- `EC-###`: an edge case or failure scenario from the spec's Edge Cases section.
- `BUG-<ref>`: a captured regression, where `<ref>` is the issue or incident reference.

Put the ID in the test name or tag, e.g. `[Trait("Spec", "US1-AS2")]` in .NET, or `describe('US1-AS2 quote expires after 30 days', …)` in Angular. One test may carry several IDs. An ID with no test is **unverified**; behavior with no ID is **unspecified**.

## Verification artifacts

| Artifact | Expresses | Lives in |
|---|---|---|
| Acceptance tests | `US*-AS*` scenarios, end to end through the API | `tests/` (backend acceptance project) |
| Rule tests | `FR-*` business rules (rating, dates, proration) at unit level | next to the rule's tests |
| Contract tests and schema validation | Endpoints, payloads and error format match the OpenAPI contract in `especificacion/` | backend: tests over the generated OpenAPI and responses; frontend: API models generated from or checked against the contract |
| Scenario datasets | Representative inputs, boundaries and failure scenarios, shared by tests and readable by review agents | `tests/scenarios/` as JSON or CSV rows with expected outputs and the IDs they cover |
| Regression replays | A reproduced production or review defect | the suite where the defect lives, tagged `BUG-<ref>` |

Prefer a data row in a scenario dataset over a new hand-written test when the case is another input/output pair for an existing rule.

## Determinism

Flaky tests destroy the evidence, so test reliability is infrastructure:

- Time is injected: code reads "today" from a clock abstraction (`TimeProvider` in .NET, an injected clock service in Angular), and tests fix it. Rules in this domain (quote validity, start date window, term, proration) all depend on today.
- Tests own their data: each test creates what it needs, with no shared mutable state, order dependence, real network calls or sleeps.
- Amounts are compared exactly, as decimals to two places.

## Policy (human-owned)

Humans own this section; agents change it only when a human asks.

- A flaky test is a blocking bug. It is fixed in the next increment, or quarantined (skipped with a `FLAKY-<ref>` tag and an open issue) for at most 2 working days, then fixed or deleted.
- An acceptance scenario cannot be weakened to make a test pass. When the spec is wrong, the spec changes first, in its own `docs` increment.

## Steps

1. **Make the target executable.** Before implementing a requirement or story, check that each of its acceptance criteria in the spec has an ID and a measurable expected outcome. Fix gaps in the spec first. Then write the tests (and scenario rows) for the criteria this increment covers, and watch them fail for the right reason. Done when every covered ID has a failing test.
2. **Implement** until those tests pass, using `small-incremental-changes` for the sequence. A contract change updates the contract and its contract tests in the same increment. Done when the targeted tests pass and no other test broke.
3. **Probe the edges.** Add the boundary and failure cases for the rules you touched (min/max values, threshold ± 0.01, date limits, invalid input producing the documented error code), as scenario rows or tests tagged `EC-*`. Done when every boundary of every rule you touched has a case.
4. **Check determinism.** Run the new and changed tests at least 3 times, and with a different fixed "today". Done when results are identical every run.
5. **Report** the traceability for the increment: each ID it covers and the test that proves it.

To capture a production or review defect as a replayable test, use `/replay-regression`. To review a change against its expectations, dispatch the `verification-reviewer` agent.
