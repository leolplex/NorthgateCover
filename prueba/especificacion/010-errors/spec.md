# Feature Specification: Errors (NFR2)

**Feature Branch**: `feat/010-errors` | **Created**: 2026-12-07 | **Status**: Implemented

**Input**: "NFR2 — Errors, keep it simple". Tests qualify IDs as `010:FR-001`.

## The requirement, and where it stands

**NFR2: every business-rule violation and validation failure is returned by the API in one
consistent, machine-readable format, and the frontend shows it to the user in a meaningful way.**

Features 001–009 built most of it. Every refusal is returned in one format: a status, a title and
a list of errors, each with a code, the field it concerns (or none), and a message for the agent.
Unknown addresses, unreadable requests and unexpected failures use the same format. Every code and
message comes from an error catalogue in the specification, and a check keeps the catalogue, the
API and the app in step. The app shows each message on its field, or above the form. What is
missing is:

1. **Proof for every request.** Only creating a quote has its refusals checked against the
   published contract. Nothing proves in one place that every request's refusals use the one
   format.
2. **Messages the app does not show.** When the server names a field that the quote form does
   not have, the message is lost. When the server sends two messages for the same field, only the
   first is shown. Either way the agent is not told everything that went wrong.
3. **The README does not mention NFR2.** It should say how NFR2 is met and which tests prove it.

This feature closes those three gaps and adds nothing else.

## User Scenarios & Testing

### User Story 1 - Every refusal has the same shape (Priority: P1)

A developer building against the API handles refusals from any request with one piece of code,
because every refusal looks the same.

**Acceptance Scenarios**:

1. **Given** each request the API offers (quotes, quote options, quote lookup, review, issue,
   policy options, policy lookup, history, search, endorsement, cancellation), **When** it is
   refused (at least one refusal per request that can refuse; quote options and policy options
   cannot), **Then** the response is in the one format: a status, a title, and at least one
   error, each with a code, a field or none, and a message. Each feature's own tests prove its
   other refusal reasons.
2. **Given** each such refusal, **When** its code is looked up, **Then** it is in the error
   catalogue with the same message, and the published contract declares that response in the one
   format.
3. **Given** an unknown address, an unsupported action, an unreadable request or an unexpected
   failure, **When** the API answers, **Then** it uses the same format, and an unexpected failure
   reveals nothing about the system's internals.

### User Story 2 - The agent sees every reason a request was refused (Priority: P1)

**Acceptance Scenarios**:

1. **Given** the agent submits a form the server refuses, **When** the refusal names a field the
   form shows, **Then** the message appears on that field.
2. **Given** a refusal that names no field, or a field the page does not show, **When** the page
   shows it, **Then** the message appears in the list above the form. No message is dropped.
3. **Given** a refusal with two messages for the same field, **When** the page shows it, **Then**
   the first appears on the field and the second in the list above the form.
4. **Given** the server cannot be reached or does not answer in the one format, **When** the
   request fails, **Then** the page shows its own message saying what could not be done and to try
   again, never a blank page, a status number or raw server text.

### User Story 3 - The README explains NFR2 (Priority: P2)

**Acceptance Scenarios**:

1. **Given** the README, **When** a reviewer reads it, **Then** it says what the one format is,
   where the error catalogue is, how the app shows errors, and which tests prove NFR2.

### Edge Cases

- **EC-001** A refusal with several errors lists them all, in the order the server found them, as
  for other requests. The page shows them all.
- **EC-002** An error message is shown as plain text, never interpreted as page content, even when
  it repeats what the agent typed.
- **EC-003** Messages shown above the form are announced to assistive technology when they appear,
  as the existing field and form messages are.

## Requirements

- **FR-001** Every refusal from every request uses the one format: a status, a title, and a list
  of at least one error, each with a code, the field it concerns (or none) and a message.
- **FR-002** Every code the API returns is in the error catalogue, with the message the API sends.
- **FR-003** The published contract declares every refusal response of every request in the one
  format, and a check fails if a refusal the API returns does not match it.
- **FR-004** Unknown addresses, unsupported actions, unreadable requests and unexpected failures
  use the one format. An unexpected failure exposes no internal detail.
- **FR-005** Every page shows every message of a refusal: a message for a field the page shows
  appears on that field, the first one only; every other message appears in the list above the
  form.
- **FR-006** When no refusal in the one format can be read, the page shows its own catalogue
  message for what failed.
- **FR-007** The README states how NFR2 is met and which tests prove it.

## Success Criteria

- **SC-001** 100% of the requests the API offers have their refusals checked against the one
  format, and 100% of the codes they return are in the catalogue.
- **SC-002** For any refusal, 100% of its messages are visible to the agent on the page.
- **SC-003** Each requirement here has at least one test that carries its ID.

## Assumptions

- The format stays as features 001–009 defined it. No code, message or status changes, so no
  client breaks.
- The error catalogues stay one per feature, in each feature's `contracts/error-codes.md`. This
  feature adds no new codes.
- "The published contract" is the contract each feature publishes for its requests, compared with
  what the running API declares, as 001 already does for creating a quote.
- Server messages are written for agents (the catalogue). The page shows them as they are and does
  not translate codes into other text.
- This Angular app is the only client of the API.
