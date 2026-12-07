---
name: tune-quality-loop
description: "Feed a post-merge incident, production regression or recurring review finding back into the quality loop so it is caught earlier next time (Continuous Code Quality Loop pattern)."
argument-hint: "The issue that slipped through: what happened, where, and how it was found"
disable-model-invocation: true
---

# Tune quality loop

Turn an escaped issue into organizational learning. The loop catches only what is encoded in its configuration or the context it reads. This skill decides where the issue belongs and proposes the change; the human decides.

## User input

```text
$ARGUMENTS
```

## Steps

1. **Describe the escape.** State the issue, the commit or PR that introduced it, and the loop point and dimension that should have caught it (see the Policy in [code-quality-loop](../code-quality-loop/SKILL.md)). If the code is available, check what the loop saw at the time: the loop summary in the PR description, or the increment diff. Done when you can say why the loop missed it: no dimension covers it, a dimension is too vague, the context was missing, the loop converged too early, or the risk tier was wrong.
2. **Pick the cheapest durable home**, in this order:
   - A **deterministic check**, if a tool can decide it. Hand over to `/encode-check`.
   - An **executable expectation**, if it is a behavior the spec should state. Add a spec ID and use `/replay-regression`.
   - A **convention** in `CLAUDE.md`, if it is a project rule the reviewer needs as context.
   - A **Policy change** in `code-quality-loop`: a sharper question in a dimension, a new dimension, a convergence criterion or iteration cap, or a change to the risk tiers.

   Done when you have chosen one home, with a reason why the cheaper homes do not fit.
3. **Propose** the exact text or config change and one example the loop would now flag. Wait for the human to approve it.
4. **Apply** after approval, as one `docs` increment following `small-incremental-changes`. When the example code still exists, run `quality-reviewer` on it and show that the new finding appears. Done when the change is committed and the demonstration is shown, or you have said why no demonstration is possible.
5. **Report** the change, its home, and what the loop catches from now on.
