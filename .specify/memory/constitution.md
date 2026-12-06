<!--
Sync Impact Report
- Version change: 1.3.0 → 1.4.0 (MINOR: materially expanded guidance)
- Modified principles:
  - II. Small Incremental Changes: added the `build` kind (build, CI and tooling configuration),
    and stated that test-first tests land in the same commit as the behavior they drive, so every
    commit stays green
- Added sections: none
- Removed sections: none
- Source: /speckit-analyze on 001-quote found tooling tasks with no valid kind (C1) and
  test-first commits that would not compile (C2).
- Templates requiring updates: none edited by this command. The small-incremental-changes skill,
  split-change and increment-reviewer were updated alongside, as the single source of kinds.
- Deferred TODOs: none.
-->

# Northgate Cover Small Business Policies Constitution

## Core Principles

### I. Specification First

Every feature MUST be specified in `especificacion/` before it is implemented: scope,
requirements with measurable acceptance criteria, assumptions, and the frontend–backend
contract (endpoints, payloads, errors). Implementation that has no spec requirement to trace to
MUST NOT be merged; a gap found during implementation is fixed in the spec first.

Rationale: the delivery requires the specification to precede code, and agents (human and AI)
need one source of truth for what "done" means.

### II. Small Incremental Changes (NON-NEGOTIABLE)

Every change MUST ship as a sequence of **increments**, as defined by the
`small-incremental-changes` skill (`.claude/skills/small-incremental-changes/SKILL.md`, the
single source of truth for kinds, thresholds and decomposition conventions):

- Each increment has exactly one **kind**: `refactor`, `behavior`, `deps`, `generated`,
  `build`, `format`, `test` or `docs`. A change that needs two kinds to describe is two
  increments. Dependency updates, generated boilerplate, and build or tooling configuration are
  always isolated from functional changes.
- Each increment leaves the build and tests green and lands as its own commit whose message
  starts with its kind (e.g. `refactor: extract PremiumCalculator`), so every commit can be
  reverted and bisected on its own. Tests written first for new behavior (Principle VII) are
  seen failing during the increment and land in the same `behavior` commit as the code that
  makes them pass. A commit never contains code that does not compile.
- A `refactor` increment MUST NOT change observable behavior or existing test assertions.
- Soft thresholds on change size, file count and subsystem breadth MUST trigger decomposition
  before review begins; an increment that still crosses one carries a justification in its
  commit message.
- Agents MUST commit each increment as it completes, never batching a single large change set
  at the end; this applies most strictly when agents run unsupervised in loops.
- Incomplete user-visible behavior lands behind a feature flag, off by default, so the amount of
  code shipped is decoupled from the amount turned on.
- Work noticed mid-increment that belongs to another kind or subsystem is appended to the plan
  as a new increment, never folded into the current one.

Humans own the policy: they set the thresholds and decomposition conventions in the skill's
Policy section and review the shape of each change set; agents do the decomposition.

Rationale: AI-generated change sets tend to mix refactoring, behavior, dependency, generated
and formatting changes, which overwhelms human and AI reviewers and buries the parts that
matter. Small single-purpose increments shrink each unit of risk, make rollback, bisection and
regression correlation tractable, and make pre-commit checks and review loops faster and more
reliable.

### III. Business Rules Proven by Tests

Every rating rule, date rule and proration rule in the requirements (R01–R07) MUST be covered
by automated tests that assert exact euro amounts to two decimals, including boundaries:
insured value 10,000 / 500,000 / 500,000.01 / 2,000,000, the 150.00 minimum premium, quote
expiry at 30 days, start date up to 60 days ahead, and term-end dates. Monetary values MUST use
a decimal type, never binary floating point. A `behavior` increment MUST include or update the
tests that prove it.

Rationale: the business problem is that agents' numbers disagree; tests are the evidence the
system's numbers are correct and stable.

### IV. Traceable, Immutable Premium Movements

Every premium movement (issue, endorsement, cancellation) MUST record who, when and why, and
MUST be append-only: no update or delete path exists for a recorded movement, at the API or the
persistence layer. Corrections are new movements. Policy history (R05) is derived from versions
and movements, never from overwritten state.

Rationale: NFR1 requires traceability and that past movements cannot be altered.

### V. One Error Contract

Every validation failure and business-rule violation MUST be returned by the API in one
consistent, machine-readable format (Problem Details, RFC 9457, with a stable error `code`
per rule and per-field errors where relevant). The frontend MUST map each code to a meaningful
message shown next to the action that failed. New rules add a code to the contract in the spec
before they are implemented.

Rationale: NFR2 requires a single error format the frontend can rely on.

### VI. Shift Left

Every objective concern that a deterministic tool can detect (formatting, type errors, lint and
naming rules, dependency policy, API schema mismatches, committed secrets, test regressions)
MUST be enforced by a check at the earliest stage that can run it, as defined by the
`shift-left` skill (`.claude/skills/shift-left/SKILL.md`, the single source of truth for
stages, checks and block/warn policy):

- Checks run while authoring and at `pre-commit`, `pre-push` and `ci`; CI runs the same
  commands as the local stages.
- Local checks MUST stay fast (pre-commit ≤ 10 s, pre-push ≤ 2 min) or move to a later stage;
  a gate that feels like friction gets routed around.
- A PR that fails a blocking check is rejected before any human or agent reviews it.
- Repository guidance lives in machine-readable artifacts that agents read before authoring:
  tool configs first, `CLAUDE.md` for rules no tool can enforce yet, the API contract in
  `especificacion/`.
- Review comments address judgment only: architectural trade-offs, ambiguous requirements,
  operational risk and business intent.

Humans own the policy: which check runs at which stage, what blocks versus warns, and the
guidance artifacts. When the same mechanical review comment recurs, a human decides with
`/encode-check` whether it becomes a deterministic check.

Rationale: human attention and model reasoning are the scarcest resources in review, and
feedback is cheapest while the author still has context. Shifting objective checks left keeps
review focused on judgment, and it works best on the small, focused change sets that
Principle II produces.

### VII. Design for Verification

Expected behavior MUST be explicit and executable before it is implemented, as defined by the
`design-for-verification` skill (`.claude/skills/design-for-verification/SKILL.md`, the
single source of truth for traceability IDs, verification artifacts and determinism rules):

- Every acceptance criterion carries an ID (`FR-*`, `US*-AS*`, `EC-*`) and a measurable
  expected outcome before implementation starts; its tests are written first and carry the ID.
- Verification artifacts are part of the implementation: tests, scenario rows, contract tests
  and contract updates land in the same increment as the code they verify.
- Service expectations are contract tests and schema validation against the OpenAPI contract
  in `especificacion/`, never implicit assumptions.
- Representative datasets, boundaries and failure scenarios live in `tests/scenarios/`
  alongside the code.
- Every production or review defect is captured as a replayable failing test, tagged
  `BUG-<ref>`, before it is fixed.
- Tests are deterministic: "today" is injected, and tests own their data. A flaky test is a
  blocking bug, quarantined for at most 2 working days.
- An acceptance scenario is never weakened to make a test pass; a wrong spec is fixed first.

Humans own the flake and quarantine policy and the acceptance criteria themselves. Review asks
whether the implementation satisfies the defined expectations, and spends human judgment on
assumptions, edge cases, failure modes and business outcomes.

Rationale: AI generates implementation quickly while intent stays underspecified. Executable
expectations remove ambiguity, give review agents evidence instead of inference, and scale
where subjective review does not. Principle III defines the business rules this applies to
first; this principle defines how all expected behavior is made verifiable.

### VIII. Continuous Code Quality Loop

Code MUST be reviewed by a review agent while it is being written, in a find → fix → re-check
loop, as defined by the `code-quality-loop` skill (`.claude/skills/code-quality-loop/SKILL.md`,
the single source of truth for loop points, finding format, quality dimensions, convergence
criteria and risk tiers):

- The loop runs at `author` (lightweight), `pre-commit` (thorough, per increment) and
  `pre-push` (consistency across the commit set), before any PR exists.
- The review agent (`quality-reviewer`) reasons about intent, context and behavior against the
  quality dimensions: correctness against spec IDs, security, conventions, performance, and
  verification. Mechanical concerns are left to the Principle VI checks, which run alongside.
- Findings are structured: location, issue, concrete remediation, severity, confidence.
- Every fix is re-checked to confirm it worked and introduced nothing new. Re-checks review
  only the fix, never wider.
- The loop stops at a defined convergence criterion: a clean pass, the iteration cap, or an
  accepted residual risk. Unresolved findings are handed off as residual findings, never
  dropped.
- The risk tier decides whether the loop complements later review (high risk: rating and
  proration, premium movements, persistence, the error contract) or may stand in for
  line-by-line human review (standard risk).

Humans own the quality dimensions, convergence criteria and risk tiers. They review the loop
summary rather than each iteration. Every post-merge incident or recurring escape is fed back
through `/tune-quality-loop`, so the loop learns.

Rationale: AI authors produce code faster than any human can review it. Feedback is cheapest
while the change is being written, and a loop that verifies its own fixes and knows when to
stop raises the baseline before costlier review tiers. The reviewer shares the author's model
assumptions, so this loop is the first tier of review, not the last.

## Technology & Delivery Constraints

- Frontend: Angular single-page application in `src/frontend/`. It MUST obtain all data and
  perform all actions through the backend API; no isolated mocks in delivered code.
- Backend: .NET Web API in `src/backend/`. The persistence choice MUST be documented with its
  rationale in the README.
- Tests live in `tests/` or next to the code; their location MUST be stated in the README.
- Amounts are euros with two decimals; dates follow the term rule (start date to the day before
  the same calendar date one year later).
- Authentication is out of scope; a single agent role is assumed.
- `ENUNCIADO.md` is read-only.
- AI assistance MUST be declared in the README: tools used and corrections made to their output.
- No CV, confidential or personal data in the repository.

## Development Workflow & Quality Gates

- Flow: `/speckit-specify` → `/speckit-clarify` (as needed) → `/speckit-plan` →
  `/speckit-tasks` → `/speckit-implement`. Each task is implemented as one or more increments
  per Principle II.
- While implementing, agents MUST follow the `small-incremental-changes` skill: plan the
  increment sequence, build one increment at a time, verify green, commit.
- Each increment runs the `code-quality-loop` at `pre-commit` before it is committed, and each
  branch runs it at `pre-push`. The pre-push loop summary (resolved, disputed and residual
  findings) goes in the PR description, and human review starts from it at the depth its risk
  tier sets.
- Each task's acceptance criteria become failing tests before its implementation, per the
  `design-for-verification` skill. Defects are captured with `/replay-regression` before they
  are fixed.
- Before human review of any behavior change, the `verification-reviewer` agent
  (`.claude/agents/verification-reviewer.md`) maps spec IDs to tests. Unverified IDs are closed
  before review, and human review starts from the agent's questions on assumptions and failure
  modes.
- When work exists as one large uncommitted diff, it MUST be split with `/split-change` before
  committing.
- Before opening a PR or delivering a milestone, the branch MUST be audited by the
  `increment-reviewer` agent (`.claude/agents/increment-reviewer.md`); any commit it flags
  (mixed, over threshold, unsafe refactor, unflagged partial feature) is split or justified
  before review. Human review starts from the agent's shape report.
- After any unsupervised agent loop, the resulting commits MUST be audited by the
  `increment-reviewer` agent before they are pushed for review.
- Before pushing or opening a PR, the `preflight` agent (`.claude/agents/preflight.md`) MUST
  report the branch clear for review; blocked branches are fixed before review is requested.
- Reviewers comment on judgment only. A mechanical comment that recurs is handed to
  `/encode-check` instead of being repeated.
- Commit as you go: history is delivered as many small commits, never a single commit.
- Gates for every increment: blocking `pre-commit` checks pass, build passes, all tests pass,
  commit message carries its kind.

## Governance

This constitution supersedes other project practices. Amendments are made through
`/speckit-constitution`, recorded in the Sync Impact Report at the top of this file, and
committed as a `docs` increment.

Versioning follows semantic versioning: MAJOR for removing or redefining a principle, MINOR
for adding a principle or materially expanding guidance, PATCH for clarifications.

Compliance: `/speckit-plan` checks the plan against these principles; `/speckit-analyze` and
the `increment-reviewer`, `preflight`, `verification-reviewer` and `quality-reviewer` agents
check the work. Any
deviation MUST be justified in the plan's complexity tracking or the PR description. The skills and agents named here are the runtime
guidance; when they and this document disagree, this document wins and the skill is updated.

**Version**: 1.4.0 | **Ratified**: 2026-12-05 | **Last Amended**: 2026-12-05
