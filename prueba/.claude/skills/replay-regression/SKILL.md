---
name: replay-regression
description: "Capture a production or review defect as a replayable failing test before fixing it (Design for Verification pattern)."
argument-hint: "The defect: what happened, inputs, expected vs actual, and an issue reference if any"
disable-model-invocation: true
---

# Replay regression

Turn a defect into permanent executable evidence, per [design-for-verification](../design-for-verification/SKILL.md). Read its Traceability, Verification artifacts and Determinism sections first.

## User input

```text
$ARGUMENTS
```

## Steps

1. **Pin down the defect.** Write down the exact inputs (business type, insured value, dates, the fixed "today", prior policy state), the expected result, and the actual result. Name the spec IDs (`FR-*`, `US*-AS*`, `EC-*`) whose expectation it breaks. If the spec has no expectation that covers the case, stop and propose a spec change to the user: the defect may be a missing requirement. Done when expected vs actual is stated with concrete values and spec IDs.
2. **Replay it.** Add a test tagged `BUG-<ref>` and the spec IDs, or a scenario row when the case is an input/output pair for an existing rule. Put it in the suite closest to the defect (rule test, contract test or acceptance test). Run it. Done when it fails, and its failure message shows the actual wrong result from step 1.
3. **Commit the replay** on its own as a `test` increment: `test: replay BUG-<ref> <summary>`. If the failing test would break the build gate, mark it expected-to-fail with the `BUG-<ref>` reference, and remove that mark in the fix.
4. **Fix** in a separate `behavior` increment, following `small-incremental-changes`. Done when the replay passes, the rest of the suite passes, and the replay passes 3 runs in a row.
5. **Report** the defect, the replay test, the fix commit, and any spec change you proposed.
