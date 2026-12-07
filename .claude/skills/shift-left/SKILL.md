---
name: shift-left
description: "Run deterministic checks (format, types, lint, tests, dependency policy, contract, secrets) while authoring, before commit and push, so review sees only judgment calls. Use when writing or changing code, before committing or pushing, when choosing which check runs at which stage, or when review feedback is mechanical."
---

# Shift Left

Source pattern: [especificacion/Patterns/Shift Left.md](../../../prueba/especificacion/Patterns/Shift%20Left.md).

Every objective concern is caught by a **deterministic check** at the earliest **stage** that can run it, while the author still has context. Review is reserved for **judgment**: architectural trade-offs, ambiguous requirements, operational risk, business intent. A change reaches review only after it has cleared the objective bar.

## Stages

| Stage | When | Budget | Scope |
|---|---|---|---|
| `author` | after each edit, during an increment | seconds | files touched |
| `pre-commit` | before each increment's commit | ≤ 10 s | staged files |
| `pre-push` | before pushing a branch | ≤ 2 min | subsystems touched |
| `ci` | on every PR; failing PRs are rejected before review | full | whole repo |

Every check runs at its stage and at every later stage. CI runs the same commands as the local stages, so a local pass predicts a CI pass.

## Policy (human-owned)

Humans own this section: which check runs at which stage, and whether a failure **blocks** or **warns**. Agents run it as written and change it only when a human asks (see `/encode-check`). A check whose subsystem does not exist yet is inactive; it activates when the subsystem lands, in the same increment as its config.

| Check | Catches | Command | Stage | On fail |
|---|---|---|---|---|
| backend format | formatting, style | `dotnet format --verify-no-changes` | pre-commit | block |
| backend build | type errors, analyzer rules | `dotnet build -warnaserror` | author | block |
| backend tests | rule regressions | `dotnet test` | pre-push | block |
| backend deps | vulnerable packages | `dotnet list package --vulnerable --include-transitive` | ci | block |
| frontend format | formatting | `npx prettier --check .` | pre-commit | block |
| frontend lint | lint, naming rules | `npx ng lint` | pre-commit | block |
| frontend types | type errors | `npx tsc --noEmit -p tsconfig.app.json` | author | block |
| frontend tests | UI and service regressions | `npx ng test --watch=false` | pre-push | block |
| frontend deps | vulnerable packages | `npm audit --audit-level=high` | ci | warn |
| API contract | schema mismatch between backend and spec contract | compare the backend's generated OpenAPI with the contract in `especificacion/` | pre-push | block |
| secrets | committed credentials | secret scanner on staged files | pre-commit | block |
| acceptance coverage | spec IDs (`FR-*`, `US*-AS*`, `EC-*`) with no test carrying them | script comparing IDs in the feature spec with IDs in test names, tags and `tests/scenarios/` | pre-push | block |
| whitespace | trailing whitespace, conflict markers, blank lines at end of file, in files no formatter covers (`.sql`, `.json`, `.ps1`, docs) | `git diff --cached --check`; at pre-push `git diff --check origin/main...HEAD` | pre-commit | block |
| test determinism | wall-clock reads, sleeps, unseeded randomness in tests | grep changed tests for `DateTime.Now`, `DateTime.UtcNow`, `new Date()`, `Thread.Sleep`, `setTimeout`, `Math.random` | pre-commit | block |
| flake detection | tests that pass and fail on the same code | rerun changed test files 3 times | ci | block |
| increment shape | mixed or oversized commits | `increment-reviewer` agent | pre-push | warn |

## Guidance artifacts

Repository-specific guidance lives in machine-readable artifacts that agents read **before** authoring, not at review:

- Tool config is the first home: `.editorconfig`, analyzer rule sets, ESLint and Prettier config, `tsconfig` strictness. A rule a tool can enforce lives there, and nowhere else.
- What no tool can enforce yet (architectural constraints, naming conventions with exceptions) lives in `CLAUDE.md` as short, checkable rules, each a candidate for a future check.
- `especificacion/` holds the API contract; the contract check compares against it.

## Steps

1. **Load guidance.** Before editing a subsystem, read its tool configs and the `CLAUDE.md` rules that apply to it. Done when you can name the active checks for every subsystem you will touch.
2. **Check while authoring.** After each edit, run the `author` checks for the touched subsystem and fix failures immediately. Done when they pass.
3. **Gate the commit.** Before each commit, run the `pre-commit` checks on staged files. A blocking failure is fixed in the same increment when it belongs to it; a pre-existing failure outside the increment becomes its own `format` or `refactor` increment (see `small-incremental-changes`). Done when every blocking check passes and warnings are listed in your report.
4. **Gate the push.** Before pushing, dispatch the `preflight` agent (or run the `pre-push` checks yourself) for the subsystems touched. Done when every blocking check passes.
5. **Report** which checks ran, their results, and any warnings, so the reviewer starts from a clean objective bar.

When review feedback repeats a mechanical concern, hand it to the human with `/encode-check` so it becomes a check here instead of a comment next time.
