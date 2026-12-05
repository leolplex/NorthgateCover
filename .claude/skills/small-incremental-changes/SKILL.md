---
name: small-incremental-changes
description: "Deliver code changes as small, single-purpose increments. Use when implementing a feature, fix or refactor that touches more than one concern, when planning commits or PRs, or when a diff mixes refactoring, behavior, dependency or formatting changes."
---

# Small Incremental Changes

Source pattern: [especificacion/Patterns/Small Incremental Changes.md](../../../especificacion/Patterns/Small%20Incremental%20Changes.md).

Every change ships as a sequence of **increments**. An increment is single-purpose: it has exactly one **kind**, leaves the build and tests green, and lands as its own commit. A reviewer (human or agent) can say in one sentence what it does and why it is safe.

## Kinds

| Kind | What it is | Safety argument the reviewer checks |
|---|---|---|
| `refactor` | Restructure code; observable behavior identical | Existing tests pass unchanged; no test edits except renames/moves |
| `behavior` | New feature or bug fix; observable behavior changes | New or changed tests cover exactly the new behavior |
| `deps` | Add, remove or bump a dependency (lockfile included) | Changelog read; only code the bump forces is touched |
| `format` | Formatting, lint autofix, import ordering, renames done by a tool | Produced by a named tool/command, reproducible by rerunning it |
| `test` | Tests added for behavior that already exists | Production code untouched |
| `docs` | Documentation and comments only | No code paths touched |

A diff that needs two rows of this table to describe is two increments.

## Size

- Aim for an increment whose hand-written diff a reviewer reads in one sitting: roughly **≤ 200 changed lines** excluding `format`/generated output and lockfiles.
- `format` and mechanical renames may be large, because they are reproducible; isolate them so they never hide hand-written lines.
- When an increment grows past the bound, cut it: land the preparatory `refactor` first, then the `behavior` that uses it.

## Steps

1. **Plan the sequence.** Before editing, write the ordered list of increments, each as `<kind>: <one-line intent>`. Order enabling work first: `deps` → `refactor` (make the change easy) → `behavior` (make the easy change) → `test`/`docs`. Done when every part of the requested work maps to exactly one increment.
2. **Build one increment at a time.** Touch only what its kind and intent allow. When you notice work belonging to another kind (a tempting cleanup, an unrelated bug), append it to the plan as a new increment and keep going. Done when the increment's diff matches its single line in the plan.
3. **Verify green.** Run the project's build and tests. For `refactor`, the test suite passes with no test assertions changed. Done when the run is green.
4. **Commit.** One commit per increment, message prefixed by its kind, e.g. `refactor: extract PriceCalculator from OrderService`. Done when `git status` shows only the remaining planned work.
5. **Repeat** steps 2–4 until the plan is empty. Report the final list of increments and commits to the user.

When the work is already done as one large uncommitted diff, use the `/split-change` skill to carve it into increments. To audit a branch or commit range, dispatch the `increment-reviewer` agent.
