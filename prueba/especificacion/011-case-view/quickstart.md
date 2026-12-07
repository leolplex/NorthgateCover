# Quickstart: Case view (011)

Proves the feature by hand once the flag is on. The automated proof is the tests carrying
`011:` IDs (`dotnet test --solution Northgate.slnx`, `npx ng test --watch=false`).

## Run

From `prueba/`:

```powershell
cd src/backend/Northgate.Api; dotnet run      # http://localhost:5080
cd src/frontend; npm start                    # http://localhost:4200
```

Set your name in the header (any name) before acting.

## 1. Quote search (FR-009)

```powershell
curl "http://localhost:5080/api/quotes?q=kitchen"     # name contains, newest first, issueStatus per row
curl "http://localhost:5080/api/quotes?q=q-000001"    # exact reference, any case
curl -i "http://localhost:5080/api/quotes?page=0"     # 400 application/problem+json SEARCH_PAGE_INVALID
```

## 2. One case from pricing to cancellation, no typing of references (SC-001)

1. New quote: Harbour Kitchen, Restaurant, 1,200,000, a start date in the window. **Expect** the
   app opens `/cases/Q-…`; steps Quote done, Review current.
2. Review shows why, then the quote, then Approve / Decline… "Needs review" is not red. Approve.
   **Expect** Review done, Policy current, an activity line "Approved by {you}".
3. Issue. **Expect** Policy done, Changes current, the policy's number, status Active, history.
4. Endorse: the form shows "Now insured for €1,200,000.00" and "Between … and …"; type
   `01/03/2027`. **Expect** a new history entry effective 01 Mar 2027 (not 3 Jan).
5. Cancel policy with a reason. **Expect** Changes done "Cancelled", no Endorse or Cancel offered.

## 3. Other states (US1-AS2, US1-AS4)

- A small quote: Review "Not needed", Policy current.
- A declined quote: stops at Review with who and why, offers New quote.
- With `BusinessCalendar__FixedNow` set 31 days after a quote was priced: stops at Review or
  Policy with "Expired on …".

## 4. Search from the header (US3)

- Type a quote reference → its case. Type a policy number → the case of its quote.
- Type part of a business name → a list, one row per case, newest first; a quote never issued is
  listed. Nonsense → "No case matches", the text kept.
- Open `/cases/Q-999999` → the not-found message and the search (EC-001).

## 5. Old addresses (EC-004)

`/quotes/find?reference=Q-…`, `/policies/history?number=P-…`, `/policies/search?q=…`,
`/policies/endorse` each land on the case or the search (contracts/routes.md).

## 6. Look and phone width (US4)

- Every action is one of three button kinds; every date field shows and accepts dd/mm/yyyy.
- In the browser's device mode at 390 × 844: no page scrolls sideways; the header shows search,
  New quote and your name; the review hint stays inside the quote form.
