# Feature Specification: Issue a Policy (R02)

**Feature Branch**: `feat/003-issue-policy`

**Created**: 2026-12-06

**Status**: Implemented

**Input**: User description: "let's make R02 — Issue from ENUNCIADO.md"

## Context

R01 (`especificacion/001-quote/`) lets an agent price a quote. A quote is only an offer: the
business is not covered until a **policy** is issued from it. This feature covers
**R02 — Issue**: an agent turns a valid quote into a policy that takes the quote's premium. An
expired quote cannot be issued, and a quote becomes at most one policy.

Issuing is also the first **premium movement**, so this feature starts the traceability that
NFR1 requires: every movement records who made it, when and why, and can never be altered.
Later features build on what is created here: endorsements (R03) and cancellations (R04) add
movements to the policy, history (R05) shows its versions and movements, and search (R06) finds
it.

R01 deferred one capability to this feature: finding a saved quote again by its reference
(001 Clarifications). An agent needs it to issue a quote they did not create in the same session.

IDs from earlier specs are written with their feature number: `001:FR-009` is FR-009 of the
quote spec. Bare IDs are this spec's own.

**Glossary** (terms from 001 keep their meaning)

- **Policy**: a contract that covers a business for its term in exchange for its premium.
- **Policy number**: the unique, human-readable identifier of a policy.
- **Issue**: creating a policy from a quote.
- **Valid quote**: a quote whose validity date (001:FR-009) is today or later.
- **Premium movement**: an increase or decrease of a policy's premium. Issuing records the first
  one; R03 and R04 add more.
- **Policy version**: the policy's insured value and annual premium from a given date. Issuing
  creates version 1; each endorsement (R03) adds a version.
- **Premium in force**: the annual premium of the policy's current version.

## Clarifications

### Session 2026-12-06

- Q: What happens when a valid quote's start date is already in the past on the day of issue? → A: It is refused with `QUOTE_START_DATE_PASSED`; the agent creates a new quote. No policy is issued with a past start date.
- Q: With no sign-in, how does the system know who issued a policy (NFR1)? → A: The agent enters their name once; the browser remembers it and sends it with every action that records a movement. The name is not verified.

## User Scenarios & Testing *(mandatory)*

Unless stated otherwise, the examples use quote **Q-000001**, created on 2026-12-05 for
"Corner Books", Retail shop, insured value 200,000.00, start date 2027-01-15, annual premium
420.00, valid until 2027-01-04, term 2027-01-15 to 2028-01-14.

### User Story 1 - Issue a policy from a valid quote (Priority: P1)

The customer accepts the price. The agent issues a policy from the quote. The system creates
the policy with the quote's business, cover, term and premium, records the issue as the
policy's first premium movement, and shows the agent the new policy number and the premium in
force. The agent can issue straight from the quote they have just created.

**Why this priority**: issuing is what turns a price into cover. Without it the business is
never insured, and none of R03–R06 have a policy to work on.

**Independent Test**: create a quote, issue it, and check that the policy shows the quote's
business, term and premium, and that exactly one issue movement was recorded with who, when and
why.

**Acceptance Scenarios**:

1. **US1-AS1** — **Given** today is 2026-12-10 and quote Q-000001 is valid, **When** the agent
   issues it, **Then** a policy is created with a unique policy number and status Active, for
   "Corner Books", Retail shop, insured value 200,000.00, term 2027-01-15 to 2028-01-14, and a
   premium in force of 420.00.
2. **US1-AS2** — **Given** the issue in US1-AS1, **When** it completes, **Then** exactly one
   premium movement is recorded: type Issue, effective date 2027-01-15, amount 420.00, who
   issued it, the moment it was recorded, and why.
3. **US1-AS3** — **Given** today is 2027-01-04, the last day Q-000001 is valid, **When** the
   agent issues it, **Then** the policy is created.
4. **US1-AS4** — **Given** a valid quote for a Workshop insured for 500,000.01 (premium
   2,475.00, breakdown 2,250.00 + 225.00, 001:RC-06), **When** the agent issues it, **Then**
   the policy's premium in force is 2,475.00 and it keeps the same breakdown. The premium is
   taken from the quote, not calculated again.
5. **US1-AS5** — **Given** the agent has just created a quote, **When** they choose to issue
   it from the quote result, **Then** the policy is issued without the agent typing the quote
   reference.

---

### User Story 2 - Refuse quotes that cannot be issued (Priority: P1)

When a quote is expired, already issued, unknown or past its start date, or the agent has not
given their name, the system refuses to issue it, saves
nothing, and tells the agent why. For a quote that is already issued, the agent sees the number
of the existing policy, so a repeated click or a retry after a lost connection never creates a
second policy and the agent can confirm the first one exists.

**Why this priority**: "an expired quote cannot be issued" and "a quote becomes at most one
policy" are the two rules R02 states. Without them issuing would create invalid or duplicate
contracts.

**Independent Test**: try to issue an expired quote, an issued quote and an unknown reference,
and check that each is refused with its own error and that no policy or movement is saved.

**Acceptance Scenarios**:

1. **US2-AS1** — **Given** today is 2027-01-05 (Q-000001 expired at the end of 2027-01-04),
   **When** the agent tries to issue Q-000001, **Then** no policy is created, and the agent
   sees that the quote expired on 2027-01-04 and that a new quote is needed.
2. **US2-AS2** — **Given** Q-000001 has already been issued as a policy, **When** the agent
   tries to issue it again, **Then** no second policy is created, and the agent sees that the
   quote was already issued, with the existing policy number.
3. **US2-AS3** — **Given** no quote has reference Q-999999, **When** the agent tries to issue
   it, **Then** nothing is created, and the agent sees that no quote has that reference.
4. **US2-AS4** — **Given** a valid quote, **When** two issue requests for it arrive at the same
   time, **Then** exactly one policy and one issue movement are created, and the other request
   gets the "already issued" refusal of US2-AS2.
5. **US2-AS5** — **Given** today is 2026-12-20 and a valid quote created on 2026-12-05 starts
   on 2026-12-05, **When** the agent tries to issue it, **Then** no policy is created, and the
   agent sees that the start date has passed and that a new quote is needed.
6. **US2-AS6** — **Given** the agent has not entered their name, **When** they try to issue a
   valid quote, **Then** no policy is created, and the agent is asked for their name.
7. **US2-AS7** — **Given** any refusal above, **When** it is returned, **Then** it uses a
   stable, documented error code in the system's single error format (constitution
   Principle V), and the agent sees the server's message.

---

### User Story 3 - Find a quote by its reference (Priority: P2)

The customer calls back days later with the quote reference. The agent enters it and sees the
quote as it was priced: business, cover, term, premium and breakdown, its validity date and its
status: Valid, Expired, or Issued with the policy number. From a valid quote the agent can
issue the policy.

**Why this priority**: customers rarely accept a price in the same conversation. Without it an
agent can only issue a quote they created in the current session (US1-AS5).

**Independent Test**: create quotes, issue one, let one expire, then look each up by reference
and check the details and status shown.

**Acceptance Scenarios**:

1. **US3-AS1** — **Given** today is 2026-12-10, **When** the agent looks up Q-000001, **Then**
   they see the quote's business, cover, term, premium, breakdown and validity date exactly as
   at creation, with status Valid and the option to issue it.
2. **US3-AS2** — **Given** today is 2027-01-05 and Q-000001 was never issued, **When** the
   agent looks it up, **Then** its status is Expired and it cannot be issued.
3. **US3-AS3** — **Given** Q-000001 was issued as a policy, **When** the agent looks it up on
   any later day, even after its validity date, **Then** its status is Issued and the policy
   number is shown.
4. **US3-AS4** — **Given** no quote has reference Q-999999, **When** the agent looks it up,
   **Then** they see that no quote has that reference.

---

### Edge Cases

- **EC-001**: Validity is judged on the business day in the configured business time zone
  (001:EC-008). Q-000001 can be issued at 23:59 on 2027-01-04 Madrid time. At 00:30 on
  2027-01-05 Madrid time it is expired, although it is still 2027-01-04 in UTC.
- **EC-002**: A request that reaches the system before midnight but is processed after it is
  judged on one reading of "today", taken once per request (as in 002:EC-001).
- **EC-003**: A retry after a lost response, or a double click, finds the quote already issued
  and gets the existing policy number (US2-AS2). It never creates a second policy.
- **EC-004**: A quote whose start date is already in the past on the day of issue (quoted on
  2026-12-05 to start 2026-12-05, issued on 2026-12-20) is refused with
  `QUOTE_START_DATE_PASSED`, even though it is still valid. A start date of today is accepted
  (quoted on 2026-12-05 to start 2026-12-20, issued on 2026-12-20). When a quote is both
  expired and past its start date, `QUOTE_EXPIRED` is reported.
- **EC-005**: A quote whose term starts on 29 February keeps its 364-day term on the policy
  (001:EC-012: start 2028-02-29, end 2029-02-27).
- **EC-006**: A quote reference is matched after trimming spaces and ignoring letter case
  (" q-000001 " finds Q-000001). Text that is not in quote-reference form finds no quote
  (US3-AS4) rather than giving a validation error.
- **EC-007**: Quotes saved before this feature existed can be looked up and issued like any
  other.
- **EC-008**: Issuing does not change the quote (001:FR-012). Its Issued status comes from the
  policy that exists for it, and the quote's premium, breakdown and validity date stay as they
  were.
- **EC-009**: The policy, its first version and its issue movement are saved together or not at
  all. A failure part-way leaves no policy, no version and no movement, and the quote stays
  issuable.
- **EC-010**: A policy whose start date is in the future is Active from the moment it is issued.
  Cover itself begins on the start date (see Assumptions).
- **EC-011**: The agent's name is trimmed and must be 1 to 100 characters. An empty or
  whitespace-only name, or a longer one, is refused (`AGENT_NAME_REQUIRED`,
  `AGENT_NAME_TOO_LONG`) and nothing is saved. A name entered once is remembered by the browser
  the agent uses and can be changed at any time. Another browser asks again.
- **EC-012**: When a quote cannot be issued for more than one reason, one refusal is reported,
  in this order: `QUOTE_NOT_FOUND`, `QUOTE_ALREADY_ISSUED`, `QUOTE_EXPIRED`,
  `QUOTE_START_DATE_PASSED`. An invalid agent name is reported together with a quote refusal,
  because it is about a different field.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Agents MUST be able to issue a policy from a quote, identified by its reference
  or chosen from the quote they have just created.
- **FR-002**: The system MUST issue only valid quotes: today, as the business day in the
  configured business time zone, is on or before the quote's validity date (001:FR-009).
- **FR-003**: The system MUST refuse to issue an expired quote with the error code
  `QUOTE_EXPIRED`, naming the date it expired, and save nothing.
- **FR-004**: The system MUST create at most one policy per quote, including when several issue
  requests for the same quote arrive at the same time. Every request after the first MUST be
  refused with `QUOTE_ALREADY_ISSUED`, naming the existing policy number, and save nothing.
- **FR-005**: The system MUST refuse a reference that matches no quote with `QUOTE_NOT_FOUND`
  and save nothing.
- **FR-006**: The policy MUST take from the quote, unchanged: business name, business type,
  insured value, start date, term end date, annual premium and its breakdown, and the quote
  reference. The premium MUST NOT be calculated again.
- **FR-007**: The system MUST give each policy a unique, human-readable policy number and show
  it when the policy is issued.
- **FR-008**: The system MUST record version 1 of the policy, effective from the start date,
  with the insured value and the annual premium. Its annual premium is the premium in force.
- **FR-009**: The system MUST record the issue as a premium movement: type Issue, effective
  date equal to the policy start date, amount equal to the annual premium, who issued it
  (FR-010), the moment it was recorded, and why (FR-011).
- **FR-010**: The issue movement MUST record who issued the policy as the agent's name. The
  agent enters it once, the browser remembers it and sends it with each issue, and the agent can
  change it. The system MUST refuse an issue without a valid name (EC-011) and save nothing. The
  name is not verified (no sign-in).
- **FR-011**: The issue movement MUST record why: "Issued from quote <reference>"
  (e.g. "Issued from quote Q-000001").
- **FR-012**: Premium movements and policy versions MUST be append-only: no action in the system
  changes or deletes them after they are recorded (constitution Principle IV, NFR1).
- **FR-013**: The policy, its first version and its issue movement MUST be saved together or not
  at all (EC-009).
- **FR-014**: A newly issued policy MUST have status Active. Its premium in force is the annual
  premium of version 1.
- **FR-015**: Agents MUST be able to look up a quote by its reference (EC-006) and see its
  business, cover, term, premium, breakdown, validity date and status: Valid, Expired, or
  Issued with the policy number. Issued takes precedence over Expired. A valid quote that
  cannot be issued because its start date has passed (FR-018) says so before the agent tries.
- **FR-016**: Every refusal MUST be returned with a stable error code in the system's single
  error format, and the agent MUST see the server's message (constitution Principle V). New
  codes are added to the error catalogue before they are implemented.
- **FR-017**: Issuing MUST NOT change the quote (001:FR-012, EC-008).
- **FR-018**: The system MUST refuse to issue a quote whose start date is before today with
  `QUOTE_START_DATE_PASSED` and save nothing (EC-004). A policy never starts in the past.
- **FR-019**: When a quote cannot be issued for several reasons, the system MUST report only the
  first in the order of EC-012.

### Key Entities

- **Policy**: a contract issued from exactly one quote. Attributes: policy number, quote
  reference, business name, business type, start date, term end date, status, issue date. Its
  insured value and premium in force come from its current version. Status in this feature is
  always Active; Cancelled (R04) and Expired (after the term end, R06) come later.
- **Policy version**: the cover from a given date. Attributes: version number (1 at issue),
  effective date, insured value, annual premium and its breakdown. Never changed once recorded.
- **Premium movement**: a change to a policy's premium. Attributes: type (Issue in this
  feature; Endorsement and Cancellation later), effective date, amount, who, recorded at, why.
  Never changed or deleted once recorded.
- **Quote** (from 001): unchanged. Its status (Valid, Expired, Issued) is derived from today,
  its validity date and whether a policy exists for it.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: For every reference case 001:RC-01 to 001:RC-11, the policy issued from the quote has
  exactly the quote's annual premium and breakdown, to the cent (0 differences).
- **SC-002**: No quote ever has more than one policy, including when 10 issue attempts for the
  same quote are made at the same time (exactly 1 succeeds, 9 are refused).
- **SC-003**: 100% of issue movements record who, when and why, and 0 recorded movements can be
  changed or deleted through the system.
- **SC-004**: An agent can find a quote by its reference and issue it in under 30 seconds.
- **SC-005**: The issued policy, or the reason for a refusal, appears within 2 seconds of the
  agent's action.
- **SC-006**: 100% of refused issues (expired, already issued, unknown quote, start date passed,
  missing agent name) show the agent the reason, and save no policy, version or movement.

## Assumptions

- **Quote review (R07) comes later**: until R07 adds its rule, every valid quote can be issued.
  R07 will add a refusal for quotes that need a person's review, without changing the rules
  here.
- **No acceptance steps**: payment, customer signature and policy documents are out of scope.
  The agent issues the policy once the customer accepts the price.
- **Active from issue** (EC-010): the enunciado has three statuses (active, cancelled,
  expired), so a policy whose start date is in the future is Active from issue. Endorsement and
  cancellation (R03, R04) judge their own dates against the term.
- **Issue reason**: the reason is fixed (FR-011). The agent does not type it.
- **No backdated cover** (confirmed in Clarifications): a policy never starts before the day it
  is issued (FR-018). A quote whose start date has passed must be quoted again, which also
  reprices it on today's rules.
- **Agent name** (confirmed in Clarifications): without sign-in, "who" is the name the agent
  enters, remembered by their browser (FR-010, EC-011). It is trusted, not verified; real
  identities need sign-in, which is out of scope. R03 and R04 record the same name.
- **Issue movement amount**: the full annual premium for the term, also for a 364-day term
  (EC-005). Proration applies only to endorsements and cancellations (R03, R04).
- **Business time zone**: the same configured zone as R01 (Europe/Madrid by default) defines
  "today" for validity.
- **Viewing the policy later**: after issue the agent sees the new policy number, status, term
  and premium in force. Opening a policy afterwards, with its versions and movements, is R05;
  searching policies is R06.
- **Architecture**: policies, versions and movements belong to a new Policy module that reads
  quotes only through the Quoting module's contract (constitution Principle IX). The details are
  for the plan.
- **Out of scope**: endorsement (R03), cancellation (R04), policy history view (R05), policy
  search (R06), quote review (R07), listing or searching quotes other than by exact reference,
  un-issuing or deleting a policy, the AI assistant (MCP) host, the transactional outbox,
  message broker and document service (drafts in `docs/architecture/`).
- **Constitution**: the frontend–backend contract (endpoints, payloads, error codes) is produced
  in the planning phase in `especificacion/003-issue-policy/contracts/`, before implementation
  (Principles I and V).
