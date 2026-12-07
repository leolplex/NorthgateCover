---
name: small-incremental-changes
description: "Deliver code changes as small, single-purpose increments. Use when implementing a feature, fix or refactor that touches more than one concern, when running unsupervised in a loop, when planning commits or PRs, or when a diff mixes refactoring, behavior, dependency, generated or formatting changes."
---

# Small Incremental Changes

Source pattern: [especificacion/Patterns/Small Incremental Changes.md](../../../prueba/especificacion/Patterns/Small%20Incremental%20Changes.md).

Every change ships as a sequence of **increments**. An increment is single-purpose: it has exactly one **kind**, stays within the **thresholds**, leaves the build and tests green, and lands as its own commit. A reviewer (human or agent) can say in one sentence what it does and why it is safe, and can revert or bisect it alone.

## Policy (human-owned)

Humans own this section: the thresholds and decomposition conventions. Agents apply it as written and decompose on their own; they change it only when a human asks.

**Thresholds.** These are soft: crossing one triggers decomposition *before* review. An increment that still crosses one after an honest attempt to cut it carries a one-line justification in its commit message.

| Threshold | Bound | Counted over |
|---|---|---|
| Change size | ≤ 200 changed lines | hand-written lines; excludes lockfiles, `generated` and `format` increments |
| File count | ≤ 10 files | same exclusions |
| Subsystem breadth | 1 subsystem | `src/backend`, `src/frontend`, `especificacion`, tooling (`.claude`, `.specify`, CI). Tests count with the subsystem they test. |

**Decomposition conventions.**
- A change spanning subsystems is cut along the contract: backend lands first in a backward-compatible form, then the frontend consumes it.
- Behavior that is not ready for agents to use lands behind a **feature flag**, off by default, so increments merge before the feature is complete. Turning the flag on is its own `behavior` increment.

## Kinds

| Kind | What it is | Safety argument the reviewer checks |
|---|---|---|
| `refactor` | Restructure code; observable behavior identical | Existing tests pass unchanged; no test edits except renames/moves |
| `behavior` | New feature or bug fix; observable behavior changes, together with the tests written first for it | New or changed tests cover exactly the new behavior; they were seen failing before the code, and land in the same commit |
| `deps` | Add, remove or bump a dependency (lockfile included) | Changelog read; only code the bump forces is touched |
| `generated` | Output of a generator: scaffolding (`ng generate`, `dotnet new`), EF migrations, client code from an API spec | The generating command is named in the commit message and reproduces the diff; no hand edits |
| `build` | Build, CI and tooling configuration: build props, editor/lint/format config, dev proxy and launch settings, scripts, git hooks, CI workflows | No production code or tests touched; the checks it configures pass on the current code |
| `format` | Formatting, lint autofix, import ordering, tool-driven renames | Produced by a named command, reproducible by rerunning it |
| `test` | Tests added for behavior that already exists | Production code untouched |
| `docs` | Documentation and comments only | No code paths touched |

A diff that needs two rows of this table to describe is two increments. Hand edits to generated code are a separate `behavior` or `refactor` increment after the `generated` one.

## Steps

1. **Plan the sequence.** Before editing, write the ordered list of increments, each as `<kind>: <one-line intent>`. Order enabling work first: `deps` → `generated` → `build` → `refactor` (make the change easy) → `behavior` (make the easy change) → `test`/`docs`. Check every planned increment against the thresholds and cut any that cross one. Done when every part of the requested work maps to exactly one increment within the thresholds.
2. **Build one increment at a time.** Touch only what its kind and intent allow. When you notice work belonging to another kind or subsystem (a tempting cleanup, an unrelated bug), append it to the plan as a new increment and keep going. Done when the increment's diff matches its single line in the plan.
3. **Verify green.** Run the `pre-commit` checks from the `shift-left` skill's Policy for the touched subsystem, plus its build and tests. For `refactor`, the test suite passes with no test assertions changed. Done when every blocking check is green, so the commit is bisectable. Then run the `pre-commit` pass of the `code-quality-loop` skill on the increment's diff until it converges.
4. **Commit now.** One commit per increment, message prefixed by its kind, e.g. `refactor: extract PriceCalculator from OrderService`. Commit as each increment finishes, never batched at the end: in unsupervised loops the intermediate commits are the only review and rollback points. Done when `git status` shows only the remaining planned work.
5. **Repeat** steps 2–4 until the plan is empty. Report the list of increments and commits to the user so they can review the shape of the change set.

When the work is already done as one large uncommitted diff, use the `/split-change` skill to carve it into increments. To audit a branch or commit range, dispatch the `increment-reviewer` agent.
