# Feature Specification: Case view

**Feature Branch**: `feat/ux-ui` | **Created**: 2026-12-07 | **Status**: Implemented

**Input**: "UX/UI option C: case view with a lifecycle stepper. Keep it simple." Design reference:
the Option C artboard of the canvas "Northgate Cover — three UX/UI options". Tests qualify IDs
as `011:FR-001`.

## Why

Walking the running app showed that the agent's work on one business is spread over six pages
that do not know about each other:

1. Pricing, review, issue, endorsement, cancellation and history each have their own page, so
   the agent retypes the quote reference or policy number to go from one step to the next.
2. Endorse and cancel start from an empty policy-number box, without the current insured value,
   the term or the dates the change may take effect on.
3. After issuing, the new policy is squeezed into the quote's side panel, with no way on to it.
4. On the review page the decision comes before the quote being decided, and "needs review" is
   shown in the colour used for errors.
5. The pages do not look like one app: four button styles, two field styles, a date field in
   month/day/year order in an app that writes dates as day month year, a hint that spills out of
   the quote form, and a menu that does not fit a phone screen.

This feature puts each business case on one page that shows where the case stands and offers the
next step there. It changes how the app is laid out and navigated, not what the business rules
allow.

## User Scenarios & Testing

### User Story 1 - One page per case, with where it stands (Priority: P1)

An agent opens a case and sees at once which steps are done, which one is next, and the facts of
the quote and, once issued, the policy.

**Why this priority**: every other story acts on this page; without it nothing else has a home.

**Independent Test**: open the case of a quote in each state (valid, needs review, approved,
declined, expired, issued, endorsed, cancelled) and check the progress shown and the facts listed.

**Acceptance Scenarios**:

1. **Given** a quote, **When** the agent opens its case, **Then** the page shows the business,
   the quote's facts and premium breakdown, and a progress bar of four steps: Quote, Review,
   Policy, Changes. Each step is shown as done, current, not yet, not needed, or stopped with
   the reason.
2. **Given** a quote that does not need review, **When** its case opens, **Then** Review is shown
   as not needed and the current step is Policy.
3. **Given** a quote that has been issued, **When** its case opens, **Then** the policy's number,
   status, premium in force, insured value and term are shown with the quote, and the history of
   the policy is listed oldest first.
4. **Given** a quote that has expired or was declined, **When** its case opens, **Then** the
   progress stops at that step, says why (expired on which date, or declined by whom and why),
   and offers a new quote. No action that the rules would refuse is offered.
5. **Given** a case, **When** the agent reads its activity list, **Then** it lists what happened
   and when: priced, reviewed (by whom), issued, endorsed and cancelled (by whom), oldest first.

---

### User Story 2 - The next step happens on the case page (Priority: P1)

The agent reviews, issues, endorses or cancels from the case, with the facts the decision needs
in view, without typing a reference.

**Why this priority**: removing the retyping and the empty forms is the main reason for the
change.

**Independent Test**: take one large quote from pricing to cancellation using only the case page
and check that no reference or policy number is typed after pricing.

**Acceptance Scenarios**:

1. **Given** the agent prices a new quote, **When** the quote is created, **Then** the app opens
   that quote's case.
2. **Given** a quote that needs review, **When** the case is at Review, **Then** it shows, in this
   order, why review is needed, the quote being decided, and the decision: Approve, or Decline,
   which asks for a reason. "Needs review" is not shown as an error.
3. **Given** a quote ready to issue, **When** the agent issues it from the case, **Then** the case
   moves to Policy done and Changes current, and shows the new policy on the same page.
4. **Given** an active policy, **When** the agent starts an endorsement or a cancellation from the
   case, **Then** the form shows the current insured value and the dates the change may take
   effect on, and after it is recorded the case shows the new state and the new history entry.
5. **Given** a cancelled policy, **When** its case opens, **Then** no endorsement or cancellation
   is offered.
6. **Given** any refusal of these actions, **When** it comes back, **Then** it is shown on the
   case page as feature 010 requires: every message, on its field or above the form.

---

### User Story 3 - Find a case from anywhere (Priority: P2)

From the header on every page, the agent finds a case by quote reference, policy number or
business name.

**Why this priority**: it replaces the separate Find quote, Policy history and Search pages, but
cases can still be reached from pricing and links until it exists.

**Independent Test**: search for a quote reference, a policy number and part of a business name,
and open each case from the results.

**Acceptance Scenarios**:

1. **Given** an exact quote reference or policy number, **When** the agent searches, **Then** the
   app opens that case directly.
2. **Given** part of a business name, **When** the agent searches, **Then** the results list each
   matching case once, with business, quote reference, policy number if any, and where the case
   stands, newest first and in pages, and each opens its case.
3. **Given** a search that matches nothing, **When** it returns, **Then** the page says no case
   matches and keeps the search text.
4. **Given** a quote that was never issued, **When** the agent searches its business name,
   **Then** the case is found. Today only issued policies can be searched by name.

---

### User Story 4 - One consistent look that fits a phone (Priority: P2)

Every page uses the same buttons, fields and dates, and works on a phone screen.

**Why this priority**: it removes the visual faults found, and the case page needs one set of
controls anyway.

**Independent Test**: open every page at desktop and phone width and compare buttons, fields,
dates and the header.

**Acceptance Scenarios**:

1. **Given** any page, **When** it shows actions, **Then** they use one of three button kinds:
   main action, other action, and destructive action (decline, cancel policy).
2. **Given** any date field, **When** the agent reads or types a date, **Then** it is in the
   app's day month year format, as dates are shown elsewhere.
3. **Given** a screen 390 pixels wide, **When** any page opens, **Then** nothing scrolls sideways,
   the header shows search, New quote and the agent's name, and every control can be reached.
4. **Given** the quote form, **When** the review hint is shown, **Then** it stays inside the form.

### Edge Cases

- **EC-001** A case address for a reference that does not exist shows the not-found message in
  the 010 format and the search, never a blank page.
- **EC-002** A search text in the form of a quote reference or policy number is looked up as
  that reference only: it opens the case when one exists, else the page says no case matches. It
  is not searched as part of a business name.
- **EC-003** A quote that expires while its case is open: the next action is refused with the
  existing message, and the case shows the new state after the refusal.
- **EC-004** The old page addresses (Find quote, Endorse, Cancel, Policy history, Search) still
  work and lead to the case or the search, so bookmarks do not break.
- **EC-005** The progress bar and step changes are announced to assistive technology; the current
  step is marked as current.
- **EC-006** Without an agent name, actions that record a name ask for it as they do today.

## Requirements

### Functional Requirements

- **FR-001** Each quote has one case page, reachable at a stable address from its quote
  reference, showing the quote and, once issued, its policy.
- **FR-002** The case page shows a progress bar of Quote, Review, Policy and Changes, each done,
  current, not yet, not needed, or stopped with the reason (expired, declined, or blocked from
  issue), worked out from the existing quote and policy data.
- **FR-003** The case page offers only the next actions the existing rules allow for its state:
  review, issue, endorse, cancel, or a new quote when the case cannot go on.
- **FR-004** Review shows why review is needed, then the quote, then the decision; declining asks
  for a reason. "Needs review" is shown as information, not as an error.
- **FR-005** Endorsement and cancellation on the case show the current insured value and the
  allowed effective dates before the agent submits.
- **FR-006** After pricing, issuing, reviewing, endorsing or cancelling, the agent stays on (or
  lands on) the case and sees its new state without typing a reference.
- **FR-007** The case shows an activity list, oldest first, from the data already recorded: when
  the quote was priced, who reviewed it, and who issued, endorsed or cancelled the policy and when.
- **FR-008** The header on every page has a search for quote reference, policy number or business
  name, a Cases link to every case, newest first, a New quote action and the agent's name.
- **FR-009** The API can search quotes by reference or part of the business name, in pages,
  newest first, telling whether and as which policy each was issued. Its refusals use the 010
  format with catalogued codes.
- **FR-010** Search results show each case once, whether found through its quote or its policy.
- **FR-011** Every page the app keeps (New quote, case, search) uses one main, one other and one
  destructive button style, one field style, and day month year dates for reading and typing.
  The pages the case view replaces are retired, not restyled.
- **FR-012** At 390 pixels wide none of those pages scrolls sideways, and every action stays
  reachable.
- **FR-013** The old page addresses keep working and lead to the case or the search.
- **FR-014** Pricing, review, issue, endorsement and cancellation behave as features 001–008
  define; this feature changes where they are done, not what they allow.
- **FR-015** The Cases page can be narrowed to the policies of one status (Active, Cancelled,
  Expired), with the search text and in pages, as 007's search does; each opens its case.

### Key Entities

- **Case**: one business's quote and, once issued, its policy. Identified by the quote reference.
  Not stored: worked out from the quote and the policy.
- **Case step**: Quote, Review, Policy or Changes, with a state: done, current, not yet or not
  needed.
- **Case activity**: one thing that happened to the case, with when it happened and, where
  recorded, who did it.

## Success Criteria

- **SC-001** From pricing a quote to cancelling its policy, the agent types no quote reference or
  policy number.
- **SC-002** Any case is found from the header with one search, by quote reference, policy number
  or business name, whether or not the quote was issued.
- **SC-003** Every page the app keeps, at 390 pixels wide, has no sideways scrolling.
- **SC-004** Across all pages there are exactly three button kinds and one date format.
- **SC-005** Each requirement here has at least one test that carries its ID.

## Assumptions

- A case is keyed by its quote reference: every policy comes from exactly one quote, and the quote
  lookup already names the policy it was issued as.
- The quote record does not say who priced it, so the activity list shows when it was priced but
  not by whom. No new data is recorded.
- Quote search pages work as policy search does (007).
- The case page replaces Find quote, Policy history, Endorse, Cancel and Search in the menu; their
  addresses remain (EC-004).
- The look stays the app's current one (IBM Plex, the existing blue, the dark header); this
  feature makes it consistent and does not restyle the brand.
- Error codes and messages for the new quote search are added to a catalogue before use, as the
  constitution requires.
