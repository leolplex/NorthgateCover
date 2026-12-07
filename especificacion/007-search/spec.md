# Feature Specification: Search policies (R06)

**Feature Branch**: `feat/007-search` | **Created**: 2026-12-07 | **Status**: Implemented

**Input**: "R06 — Search from ENUNCIADO.md, keep it simple". Tests qualify IDs as `007:FR-001`.

## User Scenarios & Testing

### User Story 1 - Find policies (Priority: P1)

An agent types a policy number or part of a business name, optionally picks a status, and gets a
page of matching policies; opening one shows its history (006).

**Acceptance Scenarios**:

1. **Given** P-000001 "Corner Books" (active) and P-000002 "Bella Pasta" (cancelled), **When** the
   agent searches "corner", **Then** only P-000001 is listed with its business name, status, term
   and premium in force.
2. **Given** the same policies, **When** the agent searches "p-000002", **Then** only P-000002 is
   listed.
3. **Given** the same policies, **When** the agent leaves the text empty and picks Cancelled,
   **Then** only P-000002 is listed.
4. **Given** 25 policies, **When** the agent searches with no text and no status, **Then** page 1
   lists 20 policies, newest first, says "25 policies, page 1 of 2", and page 2 lists the other 5.
5. **Given** no match, **When** the agent searches, **Then** they see "No policies match your
   search." and no pages.

### Edge Cases

- **EC-001** Text is trimmed; matching ignores case. A policy number matches exactly (`P-000002`,
  `p-000002`); any other text matches a business name containing it.
- **EC-002** A page beyond the last returns an empty page with the same total; a page or size out
  of range (page < 1, size outside 1–100) is rejected with `SEARCH_PAGE_INVALID`.
- **EC-003** A policy whose term has ended and that was not cancelled is Expired from the day
  after its term end date (business calendar).

## Requirements

- **FR-001** An agent can search policies by policy number (exact) or business name (contains),
  both ignoring case; empty text matches every policy.
- **FR-002** An agent can filter by status: Active, Cancelled or Expired, or any.
- **FR-003** Results are paginated: 20 per page by default, newest policy first, with the total
  number of matches and of pages.
- **FR-004** Each result shows policy number, business name, status, term and premium in force,
  and links to the policy history (006).
- **FR-005** Status is derived the same way everywhere: Cancelled if it has a cancellation,
  otherwise Expired if today is after the term end date, otherwise Active. The policy history
  (006) shows Expired too.
- **FR-006** Invalid input (`SEARCH_PAGE_INVALID`, unknown status `SEARCH_STATUS_INVALID`) uses
  the single error format. Searching changes nothing.
- **FR-007** A "Search policies" page from the navigation offers the text, the status and the
  pages.

## Success Criteria

- **SC-001** Each acceptance scenario returns exactly the listed policies, in order.
- **SC-002** A search over 1,000 policies answers within 1 second on a developer machine.

## Assumptions

- No sorting options, saved searches or quote search; page size is chosen by the API caller, the
  page always asks for 20.
- An expired policy cannot be endorsed or cancelled already (dates must be in term); FR-005 only
  names that state.
