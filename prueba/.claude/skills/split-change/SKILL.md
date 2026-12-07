---
name: split-change
description: "Split the current uncommitted diff into small, single-purpose commits (Small Incremental Changes pattern)."
argument-hint: "Optional: paths to limit the split to"
disable-model-invocation: true
---

# Split change

Carve a large working-tree diff into **increments** as defined in [small-incremental-changes](../small-incremental-changes/SKILL.md). Read its Policy and Kinds sections first; they are the rules for this skill.

## User input

```text
$ARGUMENTS
```

## Steps

1. **Inventory.** Run `git status` and `git diff` (plus `git diff --staged`), limited to the paths in the user input if any. List every changed hunk with its subsystem. Done when every hunk is on the list.
2. **Classify.** Assign each hunk exactly one kind. A hunk mixing two kinds (e.g. a reformatted line that also changes logic, or a hand edit inside generated code) is marked **tangled**. Done when every hunk has a kind or the tangled mark.
3. **Propose the plan.** Group hunks into ordered increments (`deps` → `generated` → `build` → `refactor` → `behavior` → `test`/`docs`; `format` first if the rest depends on it, otherwise last). Each increment gets a commit message `<kind>: <intent>`, its file/hunk list, and its line count, file count and subsystem against the thresholds. Cut any increment that crosses a threshold, or give a one-line justification. For tangled hunks, say how you will separate them (e.g. revert the formatting, commit the logic, re-run the formatter as its own increment). Show the plan to the user and wait for approval before changing the index or history.
4. **Execute.** For each increment in order: stage only its hunks (`git add -p` is interactive, so write a patch and run `git apply --cached`, or stage whole files when a file belongs to one increment), run the build and tests, and commit. If an increment does not build on its own, merge it with its neighbor and tell the user. Done when the planned changes are no longer in the working tree.
5. **Report** the new commits (`git log --oneline` for the range) and any increment that had to be merged, justified or left uncommitted.

Commit only; pushing is the user's call.
