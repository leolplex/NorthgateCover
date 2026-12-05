One of the oldest software engineering practices becomes even more important in an AI assisted development environment: keeping changes small. Large changes are not only hard
for humans to review but also challenging for AI reviewers to reason about. The smaller the surface area of a change, the easier it is to understand what it does, whether it is safe, and what went wrong if something breaks.

AI agents make the problem of large changes worse before they make it better. Left
to their defaults, AI code generation tends to produce large, synthesized change sets that
mix mechanical refactoring, behavioral changes, dependency updates, and formatting all at
once. That combination overwhelms reviewers—human and machine—while burying the
parts of the change that actually matter.
The Small Incremental Changes pattern introduces smaller units of risk by separating refactors from