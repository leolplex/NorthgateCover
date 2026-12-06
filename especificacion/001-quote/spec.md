# Feature Specification: Quote (R01)

**Feature Branch**: `feat/001-quote`

**Created**: 2026-12-05

**Status**: Implemented

**Input**: User description: "use R01 — Quote, also Requirements Context, Goal, Rating rules in ENUNCIADO.md for this first specification, let's make one by one respect constitution my intention is go one by one requirement"

## Context

Northgate Cover is a fictional insurer that covers small businesses against damage to their
premises and contents. Its agents currently price policies in spreadsheets, and different agents
get different numbers for the same business. This feature gives agents one shared quoting tool,
so that the same inputs always produce the same premium.

This is the first of a series of requirement-by-requirement specifications (R01 to R07, NFR1,
NFR2). It covers **R01 — Quote** and the **rating rules** that every later requirement reuses.

**Glossary**

- **Agent**: a Northgate employee who uses the system. There is a single agent role.
- **Quote**: a priced offer for a business. It is not a contract until a policy is issued from
  it (R02, out of scope here).
- **Insured value**: the amount the business wants to be covered for, in euros.
- **Annual premium**: the yearly price of cover, calculated by the rating rules.
- **Term**: the 12-month period a policy would cover, starting on the start date.
- **Business day "today"**: the current calendar date in the insurer's business time zone.

## Clarifications

### Session 2026-12-05

- Q: On which day does a quote stop being valid, for a quote created on 2026-12-05? → A: Valid through creation date + 30 days, inclusive (valid on 2027-01-04, expired on 2027-01-05).
- Q: How should the annual premium be rounded to cents when the calculation gives more than 2 decimals? → A: Round once at the end, with halves going to the nearest even cent (banker's rounding).
- Q: Which time zone defines "today" for the start-date window and for quote creation and expiry dates? → A: One configured business time zone, Europe/Madrid by default.
- Q: Should this R01 spec include reopening a saved quote by its reference, or should that wait for a later requirement? → A: Remove it from R01. The reference is shown only at creation; finding quotes moves to R02.
- Q: When a policy starts on 29 February, on which date should its 12-month term end? → A: The anniversary is 28 February, so the term ends 27 February (start 2028-02-29 → end 2029-02-27; 364 days).

## Rating Rules

These rules are the single definition of the annual premium. R01 applies them when quoting;
later features (R03 endorsements) reuse them unchanged.

1. **Base premium** = insured value ÷ 1,000 × the rate for the business type.
2. **Large-value loading**: if the insured value is **strictly above** 500,000.00, add 10% to
   the base premium.
3. **Minimum premium**: if the result is lower than 150.00, the annual premium is 150.00.
4. **Rounding**: the calculation keeps full precision through steps 1–3. The final annual
   premium is rounded once, to 2 decimals. An exact half goes to the nearest even cent, known
   as banker's rounding (240.495 → 240.50, but 150.045 → 150.04). Anything other than an exact
   half rounds to the nearest cent (419.753052 → 419.75).

| Business type | Rate per 1,000 of insured value |
|---------------|--------------------------------:|
| Office        | 1.20 |
| Retail shop   | 2.10 |
| Restaurant    | 3.40 |
| Workshop      | 4.50 |

**Allowed insured value**: from 10,000.00 to 2,000,000.00 inclusive, with at most 2 decimals.
All amounts are euros with 2 decimals.

**Term**: 12 months. It starts on the start date and ends on the day before the same calendar
date one year later (start 2027-01-15 → end 2028-01-14).

### Reference cases

Every implementation of the rating rules MUST produce exactly these results. The Base and
Loading columns show the exact values used during the calculation. The breakdown an agent sees
shows each line to the cent, with lines that add up to the annual premium (FR-003).

| Case | Business type | Insured value | Base | Loading | Annual premium | Rule exercised |
|------|---------------|--------------:|-----:|--------:|---------------:|----------------|
| RC-01 | Retail shop | 200,000.00 | 420.00 | — | 420.00 | base only |
| RC-02 | Restaurant | 600,000.00 | 2,040.00 | 204.00 | 2,244.00 | loading |
| RC-03 | Office | 100,000.00 | 120.00 | — | 150.00 | minimum |
| RC-04 | Office | 125,000.00 | 150.00 | — | 150.00 | exactly at minimum |
| RC-05 | Workshop | 500,000.00 | 2,250.00 | — | 2,250.00 | loading threshold, not above |
| RC-06 | Workshop | 500,000.01 | 2,250.000045 | 225.0000045 | 2,475.00 | loading threshold, just above |
| RC-07 | Workshop | 2,000,000.00 | 9,000.00 | 900.00 | 9,900.00 | maximum value |
| RC-08 | Workshop | 10,000.00 | 45.00 | — | 150.00 | minimum value |
| RC-09 | Restaurant | 123,456.78 | 419.753052 | — | 419.75 | rounding down |
| RC-10 | Office | 200,412.50 | 240.495 | — | 240.50 | half to even, rounds up (9 → 0 is even) |
| RC-11 | Office | 125,037.50 | 150.045 | — | 150.04 | half to even, rounds down (4 is even) |

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Price a quote for a business (Priority: P1)

An agent enters a business name, a business type, an insured value and a start date. The system
saves the quote and returns its annual premium calculated by the rating rules, together with a
quote reference, the date until which the quote is valid, and the term the cover would run for.
The agent also sees how the premium was built (base, loading, minimum adjustment), so they can
explain the price to the customer and trust that any other agent would get the same number.

**Why this priority**: quoting is the entry point of the whole policy life cycle, and consistent
premiums are the business problem Northgate needs solved.

**Independent Test**: create quotes for the reference cases RC-01 to RC-11 and check that each
returned premium matches the table exactly.

**Acceptance Scenarios**:

1. **US1-AS1** — **Given** today is 2026-12-05, **When** the agent quotes "Corner Books",
   Retail shop, 200,000.00, start date 2026-12-05, **Then** the quote is saved with an annual
   premium of 420.00, a unique quote reference, and a breakdown of base 420.00, no loading and
   no minimum adjustment.
2. **US1-AS2** — **Given** any valid start date, **When** the agent quotes a Restaurant with an
   insured value of 600,000.00, **Then** the annual premium is 2,244.00, and the breakdown shows
   base 2,040.00 and a large-value loading of 204.00.
3. **US1-AS3** — **Given** any valid start date, **When** the agent quotes an Office with an
   insured value of 100,000.00, **Then** the annual premium is 150.00, and the breakdown shows
   that the minimum premium was applied.
4. **US1-AS4** — **Given** today is 2026-12-05, **When** the agent creates a valid quote,
   **Then** the quote shows that it is valid until 2027-01-04 (creation date + 30 days).
5. **US1-AS5** — **Given** today is 2026-12-05, **When** the agent creates a valid quote with
   start date 2027-01-15, **Then** the quote shows the term 2027-01-15 to 2028-01-14.
6. **US1-AS6** — **Given** two agents enter identical business type and insured value, **When**
   each creates a quote, **Then** both quotes have exactly the same annual premium.

---

### User Story 2 - Get clear feedback on invalid quote input (Priority: P2)

When an agent enters data that breaks a rule (insured value out of range, start date in the past
or too far ahead, missing business name, unknown business type), the system refuses to create
the quote. It tells the agent which field is wrong and why, for every problem at once, so they
can correct everything in a single pass.

**Why this priority**: without it agents cannot recover from mistakes, but it adds no value
until quoting itself (US1) exists.

**Independent Test**: submit each invalid form input listed under Edge Cases and check that no
quote is created and that the agent sees a field-specific message naming the rule that failed.
An unreadable request (EC-015) gets its single form-level error instead.

**Acceptance Scenarios**:

1. **US2-AS1** — **Given** today is 2026-12-05, **When** the agent submits an insured value of
   9,999.99, **Then** no quote is created, and the agent sees on the insured value field that it
   must be between 10,000.00 and 2,000,000.00.
2. **US2-AS2** — **Given** today is 2026-12-05, **When** the agent submits start date 2026-12-04,
   **Then** no quote is created, and the agent sees on the start date field that it must be
   between 2026-12-05 and 2027-02-03.
3. **US2-AS3** — **Given** the agent leaves the business name empty and enters an insured value
   of 3,000,000.00, **When** they submit, **Then** no quote is created, and the agent sees both
   problems, each on its own field, in the same response.
4. **US2-AS4** — **Given** any input, **When** a rule is violated, **Then** the problem is
   reported with a stable, documented error code per rule, in the same format as every other
   error in the system (constitution Principle V).

---

### Edge Cases

Unless stated otherwise, today is 2026-12-05.

- **EC-001**: Insured value 10,000.00 is accepted; 9,999.99 is rejected.
- **EC-002**: Insured value 2,000,000.00 is accepted; 2,000,000.01 is rejected.
- **EC-003**: An insured value with more than 2 decimals (e.g. 150,000.005), a zero or a
  negative value is rejected. A non-numeric value is rejected as unreadable (EC-015).
- **EC-004**: Insured value 500,000.00 gets no loading (RC-05); 500,000.01 gets the loading
  (RC-06).
- **EC-005**: A calculated premium below 150.00 becomes 150.00 (RC-03, RC-08); exactly 150.00
  stays 150.00 (RC-04).
- **EC-006**: Rounding happens once, at the end. An exact half goes to the nearest even cent
  (RC-10 rounds up, RC-11 rounds down); anything else goes to the nearest cent (RC-09).
- **EC-007**: Start date today (2026-12-05) and today + 60 days (2027-02-03) are accepted;
  yesterday (2026-12-04) and today + 61 days (2027-02-04) are rejected.
- **EC-008**: "Today" is the business day in the configured business time zone (Europe/Madrid
  by default). A quote created at 00:30 local time is dated that day, even though it is still the
  previous day in UTC (Madrid is ahead of UTC).
- **EC-009**: A quote is valid through its creation date + 30 days, inclusive (created
  2026-12-05: valid on 2027-01-04, expired on 2027-01-05).
- **EC-010**: A business name that is empty or only whitespace is rejected. Leading and trailing
  spaces are trimmed. A name longer than 200 characters is rejected.
- **EC-011**: A business type other than the four listed is rejected.
- **EC-012**: A start date of 29 February has no same calendar date in the following year. The
  anniversary is taken as 28 February, so the term ends on 27 February and lasts 364 days
  (start 2028-02-29 → end 2029-02-27).
- **EC-013**: A term that crosses a leap day still ends on the day before the anniversary
  (start 2027-03-01 → end 2028-02-29).
- **EC-014**: A quote's premium, breakdown, validity date and term never change after creation,
  so a later feature that reads the saved quote (R02) sees exactly what the agent was shown.
- **EC-015**: A request that cannot be read at all (not valid data, or text where a number or
  date is expected) is rejected with a single "request could not be read" error, because the
  other fields cannot be checked. This is the only exception to reporting every problem at once
  (FR-011).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Agents MUST be able to create a quote from a business name, a business type, an
  insured value and a start date.
- **FR-002**: The system MUST calculate the annual premium exactly as defined in Rating Rules,
  and reproduce every reference case RC-01 to RC-11.
- **FR-003**: The system MUST show, with each quote, the premium breakdown: base premium,
  large-value loading (if any), minimum-premium adjustment (if any), and annual premium. Every
  line is shown to the cent, and the lines always add up exactly to the annual premium
  (RC-06: 2,250.00 + 225.00 = 2,475.00).
- **FR-004**: The system MUST accept only the four business types in the rate table.
- **FR-005**: The system MUST accept only insured values from 10,000.00 to 2,000,000.00
  inclusive, with at most 2 decimals.
- **FR-006**: The system MUST accept only start dates from today to today + 60 days inclusive,
  where "today" is the business day in the insurer's configured business time zone
  (Europe/Madrid by default).
- **FR-007**: The system MUST require a business name of 1 to 200 characters after trimming
  leading and trailing spaces.
- **FR-008**: The system MUST give each saved quote a unique, human-readable reference, shown to
  the agent when the quote is created.
- **FR-009**: The system MUST record each quote's creation date and show its validity date
  (creation date + 30 days, inclusive).
- **FR-010**: The system MUST show the term each quote would cover: the start date and the end
  date as defined in Rating Rules (see EC-012 and EC-013 for leap days).
- **FR-011**: The system MUST NOT save a quote when any input is invalid. It MUST report every
  violated rule at once, each tied to its field, with a stable error code, in the system's
  single error format (constitution Principle V). The only exception is an unreadable request
  (EC-015).
- **FR-012**: A saved quote's inputs, premium, breakdown, validity date and term MUST NOT change
  after creation.

### Key Entities

- **Quote**: a priced offer. Attributes: reference, business name, business type, insured value,
  start date, term end date, base premium, large-value loading, minimum adjustment, annual
  premium, creation date, validity date. Its status (valid or expired) is derived from today
  and the validity date. A quote becomes at most one policy (R02, later).
- **Business type**: one of Office, Retail shop, Restaurant, Workshop, each with a rate per
  1,000 of insured value.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of the reference cases RC-01 to RC-11 produce exactly the documented annual
  premium, to the cent.
- **SC-002**: Two agents who quote the same business type and insured value always get the same
  annual premium (0 discrepancies across repeated quotes).
- **SC-003**: An agent can create a quote, from an empty form to a priced result, in under
  1 minute.
- **SC-004**: The priced result appears within 2 seconds of submitting a valid form.
- **SC-005**: 100% of invalid form submissions show every problem, each on its own field, on the
  first attempt, with no quote saved. Unreadable requests (EC-015) cannot be produced through the
  form and are excluded.
## Assumptions

- **Single business time zone** (confirmed in Clarifications): "today", quote creation dates and
  validity use one configured business time zone for the insurer, Europe/Madrid by default.
  Every agent sees the same "today", whatever their own location. The zone can be changed by
  configuration.
- **Rounding** (confirmed in Clarifications): the final premium is rounded once to 2 decimals,
  with exact halves going to the nearest even cent (banker's rounding). The enunciado does not
  state a rounding method. Banker's rounding avoids a systematic upward bias across many
  quotes, but it differs from a spreadsheet's ROUND on exact halves (RC-11), so agents who
  compare with their old spreadsheets may see a one-cent difference.
- **Quote validity** (confirmed in Clarifications): valid through the creation date + 30 days,
  inclusive, counted in business days rather than exact time (EC-009). This also defines what
  "expired" means when issuing a policy (R02).
- **Leap day** (confirmed in Clarifications): a 29 February start uses 28 February as its
  anniversary, so the term ends 27 February and lasts 364 days (EC-012). The enunciado does not
  cover this case. The shorter term matters for the day counts in endorsements and
  cancellations (R03, R04).
- **Business name** is free text up to 200 characters. No uniqueness rule applies: the same
  business can have many quotes.
- **Rates** are fixed as in the rate table. Changing rates, and repricing existing quotes after a
  rate change, are out of scope.
- **No editing or deleting quotes**: an agent who needs a different price creates a new quote.
- **Authentication** is out of scope. A single agent role is assumed, and the creating agent is
  not recorded on the quote. Traceability (NFR1) applies to premium movements, which start at
  policy issue (R02).
- **Out of scope for this feature**: issuing a policy (R02), quote review rules (R07), any way
  to find, reopen or list saved quotes after creation (moved to R02), and any currency other
  than euros. The quote reference is shown only at creation.
- **Constitution**: the frontend–backend contract (endpoints, payloads, error codes) for this
  feature is produced in the planning phase, in `especificacion/001-quote/contracts/`, before
  implementation (Principles I and V).
