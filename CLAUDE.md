# Candidate package

- `prueba/`: the Northgate Cover project. Its conventions are below.
- `cuestionario/`: the questionnaire.
- `.githooks/` and `.github/`: the git hooks and CI.
- `.claude/`: the project skills and agents.

**Paths.** The project root is `prueba/`, one level below the git root. Project paths in
`.claude/` skills and agents, and in the conventions below (`scripts/`, `especificacion/`,
`src/`, `tests/`), are relative to `prueba/`. Run project commands from `prueba/`:
`dotnet test --solution` fails with `MSB1001: Unknown switch` from the git root, because
`prueba/global.json` opts into Microsoft.Testing.Platform.

@prueba/CLAUDE.md
