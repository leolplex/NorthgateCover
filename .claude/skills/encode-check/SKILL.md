---
name: encode-check
description: "Turn a recurring review comment into a deterministic check (Shift Left pattern), or record it as judgment guidance when it cannot be automated."
argument-hint: "The recurring review feedback, e.g. 'controllers must not call DbContext directly'"
disable-model-invocation: true
---

# Encode check

Shift a recurring piece of review feedback left, per [shift-left](../shift-left/SKILL.md). Read its Stages, Policy and Guidance artifacts sections first. The human decides; you investigate and propose.

## User input

```text
$ARGUMENTS
```

## Steps

1. **Restate the feedback** as one rule with a pass/fail condition, and collect two or three concrete examples of violations (from the user input, review history, or the code). Done when the rule and its examples are written down.
2. **Classify it.** It is **deterministic** when a tool can decide pass/fail from the code alone, with no false positives you would accept a human overriding. It is **judgment** when deciding needs intent, trade-offs or context outside the code. Done when it has one class and a one-line reason.
3. **Propose.**
   - Deterministic: the cheapest mechanism that enforces it, in this order of preference: an existing tool's config rule (analyzer, ESLint, `.editorconfig`), then an architecture test (e.g. NetArchTest, dependency-cruiser), then a custom script. Give the stage (the earliest one whose budget it fits), block or warn, the exact config or code, and the new Policy row.
   - Judgment: a short, checkable rule for `CLAUDE.md`, phrased as what to do, for agents to read while authoring.

   Show the proposal and wait for the human to approve it.
4. **Apply** after approval, following `small-incremental-changes`: one increment adding the check and its Policy row. If existing code violates the new check, fix those violations first in their own increment, or set the check to `warn` until they are fixed. Run the check and show it passing on the current code and failing on one of the step 1 examples. Done when both runs are shown.
5. **Report** the commits and what the reviewer no longer needs to look for.
