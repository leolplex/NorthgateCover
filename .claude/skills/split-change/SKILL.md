---
name: split-change
description: "Split the current uncommitted diff into small, single-purpose commits (Small Incremental Changes pattern)."
argument-hint: "Optional: paths to limit the split to"
disable-model-invocation: true
---

# Split change

Carve a large working-tree diff into **increments** as defined in [small-incremental-changes](../small-incremental-changes/SKILL.md) — read its Kinds and Size sections first; they are the rules for this skill.

## User input

```text
$ARGUMENTS
```

## Steps

1. **Inventory.** Run `git status` and `git diff` (plus `git diff --staged`) limited to the paths in the user input, if any. List every changed hunk. Done when every hunk is on the list.
2. **Classify.** Assign each hunk exactly one kind. A hunk mixing two kinds (e.g. a reformatted line that also changes logic) is noted as **tangled**. Done when every hunk carries a kind or the tangled mark.
3. **Propose the plan.** Group hunks into ordered increments (`deps` → `refactor` → `behavior` → `test`/`docs`; `format` first if the rest depends on it, otherwise last), each with a commit message `<kind>: <intent>` and its file/hunk list. For tangled hunks, state how you'll separate them (e.g. revert formatting, commit logic, re-run the formatter as its own increment). Show the plan to the user and wait for approval before touching git history or the index.
4. **Execute.** For each increment in order: stage only its hunks (`git add -p` is interactive here, so stage by writing a patch and `git apply --cached`, or by staging whole files when the file belongs to one increment), run the build and tests, commit. If an intermediate increment does not build alone, merge it with its neighbor and tell the user. Done when the working tree is clean of the planned changes.
5. **Report** the resulting commits (`git log --oneline` for the new range) and any increment that had to be merged or left uncommitted.

Commit only; pushing is the user's call.
