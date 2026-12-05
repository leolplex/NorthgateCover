<!--
Sync Impact Report
- Version change: (unversioned template) → 1.0.0
- Modified principles: none (initial adoption; all placeholders replaced)
- Added principles:
  - I. Specification First
  - II. Small Incremental Changes (NON-NEGOTIABLE)
  - III. Business Rules Proven by Tests
  - IV. Traceable, Immutable Premium Movements
  - V. One Error Contract
- Added sections:
  - Technology & Delivery Constraints
  - Development Workflow & Quality Gates
  - Governance
- Removed sections: none
- Templates requiring updates: none edited by this command; plan/spec/tasks templates read the
  constitution at runtime. ⚠ Consider aligning speckit-implement commits with Principle II.
- Deferred TODOs: none
- Revision before ratification merged: Principle II expanded with the full pattern text
  (generated kind, soft thresholds on size/files/subsystems, intermediate commits in
  unsupervised loops, feature flags, rollback/bisect, human-owned policy). Version kept at
  1.0.0 because 1.0.0 had not yet been merged.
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
  `format`, `test` or `docs`. A change that needs two kinds to describe is two increments;
  dependency updates and generated boilerplate are always isolated from functional changes.
- Each increment leaves the build and tests green and lands as its own commit whose message
  starts with its kind (e.g. `refactor: extract PremiumCalculator`), so every commit can be
  reverted and bisected on its own.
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
- When work exists as one large uncommitted diff, it MUST be split with `/split-change` before
  committing.
- Before opening a PR or delivering a milestone, the branch MUST be audited by the
  `increment-reviewer` agent (`.claude/agents/increment-reviewer.md`); any commit it flags
  (mixed, over threshold, unsafe refactor, unflagged partial feature) is split or justified
  before review. Human review starts from the agent's shape report.
- After any unsupervised agent loop, the resulting commits MUST be audited by the
  `increment-reviewer` agent before they are pushed for review.
- Commit as you go: history is delivered as many small commits, never a single commit.
- Gates for every increment: build passes, all tests pass, commit message carries its kind.

## Governance

This constitution supersedes other project practices. Amendments are made through
`/speckit-constitution`, recorded in the Sync Impact Report at the top of this file, and
committed as a `docs` increment.

Versioning follows semantic versioning: MAJOR for removing or redefining a principle, MINOR
for adding a principle or materially expanding guidance, PATCH for clarifications.

Compliance: `/speckit-plan` checks the plan against these principles; `/speckit-analyze` and
the `increment-reviewer` agent check the work. Any deviation MUST be justified in the plan's
complexity tracking or the PR description. The skills and agents named here are the runtime
guidance; when they and this document disagree, this document wins and the skill is updated.

**Version**: 1.0.0 | **Ratified**: 2026-12-05 | **Last Amended**: 2026-12-05
