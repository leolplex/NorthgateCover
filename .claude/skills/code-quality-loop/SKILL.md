---
name: code-quality-loop
description: "Run a review agent alongside authoring in a find → fix → re-check loop until it converges, at author, pre-commit and pre-push. Use when writing or changing code, before committing or pushing an increment, or when running unsupervised and no human will see the code until the PR."
---

# Continuous Code Quality Loop

Source pattern: [especificacion/Patterns/Continuous Code Quality Loop.md](../../../prueba/especificacion/Patterns/Continuous%20Code%20Quality%20Loop.md).

Review is a cycle built into authoring, not a gate at the end. You are the **author**; the `quality-reviewer` agent is the **reviewer**. The reviewer reasons about intent, context and behavior. Mechanical concerns (formatting, types, lint, known vulnerabilities) belong to the `shift-left` checks, which run alongside the loop, never inside it. The loop **converges**, hands off, and stops; it does not go looking for new problems once the old ones are resolved.

## Loop points

| Point | When | Reviewer scope | Depth |
|---|---|---|---|
| `author` | after a meaningful edit inside an increment (a function, a class, an endpoint) | the artifact just written | lightweight: immediate improvements, at most the top 3 findings |
| `pre-commit` | before committing each increment | the increment's full diff as one coherent unit | thorough: every quality dimension; most issues are caught here |
| `pre-push` | before pushing a branch | the commit set since `main` | consistency across commits, regressions from accumulated changes, readiness for CI and formal review |

## Finding format

The reviewer returns structured findings, and only these count:

`F<n> | <dimension> | <severity: high, medium, low> | <file:line> | <issue> | <remediation: concrete change or corrected code> | <confidence: high, low>`

## Policy (human-owned)

Humans own this section: the quality dimensions, convergence criteria and risk tiers. Agents change it only when a human asks (see `/tune-quality-loop`). The loop catches only what is written here or in the context it reads.

**Quality dimensions.**

| Dimension | Ask in this project |
|---|---|
| correctness | Does it satisfy the spec IDs (`FR-*`, `US*-AS*`, `EC-*`) it implements? Are rating, date-window, term and proration rules exact, using decimal euros to 2 places and the injected clock? |
| security | Injection (raw SQL, unvalidated query parameters), insecure defaults (CORS, verbose errors leaking internals), validation that runs only on the client |
| conventions | Layering and naming per `CLAUDE.md`. Every error uses the one Problem Details contract with a stable `code`. Premium movements are append-only, with no update or delete path. |
| performance | N+1 queries, unpaginated searches (R06), loading whole aggregates to read one field, change-detection churn in Angular |
| verification | Each changed behavior has a test carrying its spec ID, and tests are deterministic (see `design-for-verification`) |

**Convergence.** The loop stops at the first of:
1. **Clean pass**: no high or medium findings.
2. **Iteration cap**: 3 author ↔ reviewer iterations at one loop point.
3. **Accepted residual risk**: only low findings remain, or findings the reviewer flags with low confidence.

Anything unresolved at the stop becomes a **residual finding**, handed off in the report, never dropped silently.

**Risk tiers.** These decide whether the loop replaces or complements later review:
- **High**: rating and proration rules, premium movements and history, persistence and migrations, the error contract. The loop complements: `verification-reviewer` and human review still follow.
- **Standard**: everything else. A converged loop with no residual findings may stand in for human line-by-line review; the human reviews the loop summary.

## Steps

At each loop point:

1. **Run the mechanical checks.** Run the `shift-left` checks for this stage and fix their failures, so the reviewer never spends its reasoning on what a tool decides. Done when the blocking checks pass.
2. **Request review.** Dispatch `quality-reviewer` with the loop point, the target (artifact, increment diff or branch), the spec IDs in scope and the risk tier. Done when you have its findings in the finding format.
3. **Remediate.** Apply each high and medium finding's remediation, or regenerate the affected code. When you disagree with a finding, record why instead of applying it. Done when every high and medium finding is applied or disputed with a reason.
4. **Re-check.** Dispatch `quality-reviewer` again in re-check mode, with the previous findings and the remediation diff. It confirms each fix worked and that the fix introduced nothing new; it does not re-review untouched code. Done when every previous finding is marked resolved or open.
5. **Converge.** Repeat steps 3–4 until a convergence criterion in the Policy is met. Done when one is met.
6. **Hand off** with a loop summary: loop point, iterations, findings resolved, findings disputed (with reasons), residual findings, and the criterion that stopped the loop. At `pre-push`, this summary goes into the PR description so the human starts from it.

The reviewer is the same model family as the author and can share its assumptions. Independent or specialist review of high-risk changes is a later tier, not part of this loop.
