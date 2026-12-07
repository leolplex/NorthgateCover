# Technical Assessment — Submission

This repository is your submission. Fill in this README, the questionnaire answers, and the technical exercise, then send us the repository URL.

## Before you start

- **The repository will be public.** Do not include any confidential information, in particular nothing that belongs to your current or previous employers.
- **Do not include your CV** or personal data (phone, address, national ID). Your CV is sent to us separately.
- **AI use.** The questionnaire is solved individually and without AI tools. The technical exercise requires AI tools, working from a specification. Declare what you used in the sections below.
- You are responsible for everything you deliver. In the interview you will be asked to explain it.

## What to deliver and where

| Part | Where | Indicative time |
|------|-------|-----------------|
| Questionnaire (16 scenarios) | Answers go in `cuestionario/respuestas.md`; the scenarios are in `cuestionario/PREGUNTAS.md` | 2-3 hours |
| Technical exercise | Statement in `prueba/ENUNCIADO.md`; your specification in `prueba/especificacion/`, backend code in `prueba/src/backend/`, frontend code in `prueba/src/frontend/`, tests in `prueba/tests/` | about 4 hours |
| This README | Complete every section below | included above |
| **Total** | | **about 6-7 hours** |

Use your own pace: commit as you work. Your commit history is part of what we read.

---

## AI tools used

List every AI tool you used (name, model or version if known) and for what: specification, code, tests, questionnaire, review.

- VsCode Claude Code [Opus 5.5] extension
- Claude
    - Design
    - Skills
    - Subagents
- Speckit
    - SubAgents
    - Skills
    - Lifeclycle

## Specification summary

Summarize your specification for the technical exercise: scope, the main requirements, and the assumptions you made.

I used **SpecKit** as the primary tool to define and structure the technical exercise specification. I followed an iterative specification-driven development approach, refining the requirements and scope as the solution evolved.

For each AI-generated recommendation or technical decision, I reviewed the proposal, evaluated the alternatives, and made the final decision whenever ambiguity or trade-offs were involved. This ensured that the specification reflected intentional architectural and technical choices rather than blindly accepting AI-generated assumptions.

The specification covered the project's scope, functional and non-functional requirements, architectural approach, technical constraints, and implementation expectations. Assumptions were explicitly evaluated and refined during each iteration to maintain alignment between the requirements and the final solution.



## Decisions taken

The significant decisions you made, and why.

I chose a **Modular Monolithic Architecture** because it provides a good balance between simplicity and maintainability. It allows the application to be organized into independent, well-defined modules with clear boundaries, reducing coupling and making the codebase easier to understand, test, and maintain. It also avoids the operational overhead of microservices while keeping the architecture prepared for a potential future transition to microservices if scalability or business requirements justify it.

Additionally, I introduced four engineering practices to improve development quality and consistency:

- **Continuous Code Quality Loop:**
- **Design for Verification:**
- **Shift Left:**
- **Small Incremental Changes:**

These practices were implemented as dedicated subagents and skills to make them reusable and consistently applied throughout the development process.

## Options discarded

What you considered and rejected, and the reason.

I discarded microservices as the primary architecture because they would introduce unnecessary complexity, including additional infrastructure, inter-service communication overhead, distributed transaction challenges, and higher maintenance costs for the current project scope. I also discarded a cloud-based deployment and a production-grade database for this iteration, since the project currently uses `Microsoft.EntityFrameworkCore.Sqlite` for simplicity and local development. These options could be reconsidered as the application grows and its scalability and infrastructure requirements increase.

## Corrections made to AI output

Concrete cases where AI-generated output was wrong, incomplete, or contradicted your specification, what you did about it, and how you detected it.

R01: explain step by ste´Reference cases cause RC-01 cause it is not match with my calculous

Question: On which day does a quote stop being valid, for a quote created on 2026-12-05? (FR-009)
Confirmed

How should the annual premium be rounded to cents when the calculation gives more than 2 decimals? (Rating Rules, rule 4)
	Round once at the end; halves to the nearest even cent, called "banker's rounding" (240.495 → 240.50, but 240.485 → 240.48

Should this R01 spec include reopening a saved quote by its reference (User Story 3), or should that wait for a later requirement? (FR-012)
Remove it from R01: the quote reference is only shown when the quote is created, and finding quotes moves to R02

When a policy starts on 29 February, on which date should its 12-month term end? (EC-012)

The anniversary is 28 February, so the term ends 27 February (start 2028-02-29 → end 2029-02-27; 364 days)


## How to run the tests

How to run the backend tests, the frontend tests, and any integration tests.

How to run the backend and the frontend **together**, step by step, from a clean checkout.


## Tests

Run these from `prueba/` (`cd prueba`). That is where `global.json` opts `dotnet test` into
Microsoft.Testing.Platform; from the git root, `dotnet test --solution` fails with
`MSB1001: Unknown switch`.

| Command | What it runs |
|---------|--------------|
| `dotnet test --solution Northgate.slnx` | All backend tests: rating rules, both modules, the API end to end, and architecture rules |
| `cd src/frontend; npm test -- --watch=false` | Frontend tests (`*.spec.ts` next to each component) |
| `./scripts/preflight.ps1 -Stage pre-push` | Everything: format, lint, build, all tests, spec coverage, error catalogue, secrets |

Each test names the spec IDs it proves, for example `[Trait("Spec","003:FR-004")]`. The preflight
fails if any spec ID has no test. CI (`.github/workflows/ci.yml`) runs the same preflight, plus
the vulnerable-package and `npm audit` checks.


## Observations

Known limits of your solution, what you would do with more time, and anything else the reader should know.

Wokking in UX, apply Cross Cutting Concerns, follow the target architecture explained in docs/architecture. Complete NFR2 — Errors

Cross Cutting Concerns:
* Authentication and Authorization
* Caching
* Configuration Management
* Monitoring
* Performance Optimization
* Data Validation
* Data Validation
* Concurrency and Synchronization
* Security | Encryption
* Security | Firewalls
* Security | Regular updates
* Security | Intrusion detection systems (IDS)