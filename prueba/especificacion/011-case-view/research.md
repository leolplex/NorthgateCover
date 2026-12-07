# Research: Case view (011)

Each decision names what was chosen, why, and what was rejected.

## R-1 A case is worked out in the browser from two existing reads

**Decision**: the case page loads `GET /api/quotes/{reference}` (003, quote with issue status and
policy number) and, when the quote is issued, `GET /api/policies/{number}` (006). It works out
the steps and the activity list from them (data-model.md). No case endpoint and no stored case.

**Rationale**: both reads exist and are tested; the spec says a case is not stored and changes no
rule. Working out a display state from data the API returns is presentation, not a business rule:
every action is still decided by the server.

**Rejected**: `GET /api/cases/{reference}` joining both. It would add a second shape of the same
data to keep in step, for one saved round trip.

## R-2 Quote search lives in the Policy module, like the quote lookup

**Decision**: `GET /api/quotes?q=&page=&pageSize=` (`searchQuotes`). `IPolicyModule.SearchQuotesAsync`
asks `IQuotingModule.SearchQuotesAsync` for one page of quotes (Quoting's tables: reference exact,
else business name contains, newest first), then adds each one's issue status and policy number
from Policy's own tables, as `FindQuoteToIssueAsync` does for one quote (003 research P-03).

**Rationale**: whether a quote was issued is known only by Policy, and Policy already depends on
Quoting's contract (IX: contract-only access, no cross-module join). One row per quote is one row
per case (FR-010): every policy comes from one quote and keeps its business name.

**Rejected**: search in Quoting alone (cannot say "issued as P-…" without reading Policy's
tables); merging quote and policy search results in the browser (duplicates, two pagers).

## R-3 A policy number in the header search opens the case through the policy

**Decision**: the header search trims the text. A quote reference (`Q-` and digits) opens
`/cases/{reference}`. A policy number (`P-` and digits) reads `GET /api/policies/{number}` and
opens the case of its `quoteReference`. A reference or policy number that is not found shows
"No case matches your search." and is not searched as a name. Any other text lists
`searchQuotes` results (EC-002). This matches how 007 treats a policy number.

**Rationale**: exact matches go straight to the case (US3-AS1) with reads that exist; names fall
back to the list.

## R-4 Dates typed as day/month/year without a new dependency

**Decision**: every date field uses the Material date picker with `MAT_DATE_LOCALE` `en-IE` and
a small `NativeDateAdapter` subclass, `BusinessDateAdapter`, that parses `dd/mm/yyyy` (and
`d/m/yyyy`) and formats the same way. Endorse and cancel drop `<input type="date">`, whose
display follows the browser's locale (mm/dd/yyyy in en-US).

**Rationale**: `NativeDateAdapter.parse` uses `Date.parse`, which reads `01/03/2027` as 3 January.
A 20-line adapter fixes that; it is tested with the boundaries of the start-date window.

**Rejected**: `@angular/material-date-fns-adapter` plus `date-fns` (a `deps` increment and a new
library for one format).

## R-5 One set of controls

**Decision**: all buttons are Material buttons in three kinds: main (`mat-flat-button`), other
(`mat-stroked-button`), destructive (`mat-stroked-button` with the error colour, class
`danger`). All fields are `mat-form-field` outlined. Shared rules live in `styles.scss`; the
hand-styled buttons and inputs in policy and review pages go.

**Rationale**: the quote form already uses Material; the other pages drifted to their own styles
(four button styles found). One place to change the look.

## R-6 The stepper is a list, not `mat-stepper`

**Decision**: `CaseProgress` renders an `<ol>` of the four steps with a text state each and
`aria-current="step"` on the current one; a polite live region announces a state change (EC-005).

**Rationale**: `mat-stepper` is a form wizard that lets the user move between steps; here the
steps are a read-only status the server's data decides.

## R-7 Built behind a flag, switched on at the end

**Decision**: an `APP_FEATURES` injection token, `{ caseView: false }`. While off, the `cases` and
`cases/:reference` routes do not match (a `canMatch` guard reads the flag), so those addresses
fall through to New quote, and the menu, pricing and old addresses behave as today. Tests turn
the flag on by providing the token. The last increment turns it on: the new header, landing on the case after
pricing, and the old addresses redirecting (EC-004, `contracts/routes.md`). A following
increment removes the flag and the replaced pages.

**Rationale**: Principle II requires incomplete user-visible behaviour behind a flag, off by
default. A token is the simplest flag that tests can turn on.

## R-8 Allowed effective dates are shown, not enforced, by the page

**Decision**: endorse and cancel on the case show "Between {earliest} and {term end}", where
earliest is the latest of today (from `quote-options`), the start date and the current version's
effective date, and set the date picker's min and max to them. The server still checks
(`ENDORSEMENT_DATE_OUT_OF_TERM`, `ENDORSEMENT_DATE_BEFORE_CURRENT_VERSION`) and its message wins.

**Rationale**: FR-005 asks for the dates before submitting; the inputs are in data the page
already has. Today comes from the server's business calendar, never `new Date()`.

## R-9 The header fits a phone by having less in it

**Decision**: with the case view on, the header holds the brand, the search, New quote and the
agent's name, wrapping to two rows under 600px; the six links go (FR-008, FR-012). Every page
gets a check at 390px that the document is no wider than the viewport.
