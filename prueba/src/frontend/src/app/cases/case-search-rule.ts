import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, of } from 'rxjs';
import { toFormErrors } from '../core/api/problem-details';
import { PolicyApi } from '../policies/policy-api';

/** Said when a reference or policy number finds no case (011:EC-002, US3-AS3). */
export const NO_CASE_MATCHES = 'No case matches your search.';

/** Where a search leads: a case, the results list, nothing, or an error to show. */
export type CaseSearchOutcome =
  | { readonly kind: 'open'; readonly reference: string }
  | { readonly kind: 'list'; readonly q: string }
  | { readonly kind: 'none'; readonly message: string }
  | { readonly kind: 'error'; readonly messages: string[] };

const QUOTE_REFERENCE = /^Q-\d+$/i;
const POLICY_NUMBER = /^P-\d+$/i;

/**
 * The header search rule (011 research R-3). The text is trimmed. A quote reference opens its
 * case, a policy number the case of the quote it was issued from; either, when not found, says
 * no case matches and is not searched as a name (EC-002). Any other text lists the matches.
 */
@Injectable({ providedIn: 'root' })
export class CaseSearchRule {
  private readonly policies = inject(PolicyApi);

  resolve(text: string): Observable<CaseSearchOutcome> {
    const trimmed = text.trim();
    if (QUOTE_REFERENCE.test(trimmed)) {
      const reference = trimmed.toUpperCase();
      return this.policies.getQuoteToIssue(reference).pipe(
        map((): CaseSearchOutcome => ({ kind: 'open', reference })),
        catchError((error: unknown) => of(failed(error))),
      );
    }
    if (POLICY_NUMBER.test(trimmed)) {
      return this.policies.getPolicy(trimmed.toUpperCase()).pipe(
        map((policy): CaseSearchOutcome => ({ kind: 'open', reference: policy.quoteReference })),
        catchError((error: unknown) => of(failed(error))),
      );
    }
    return of({ kind: 'list', q: trimmed });
  }
}

/** Not found means no case matches; any other failure is shown as the server said it. */
function failed(error: unknown): CaseSearchOutcome {
  if (error instanceof HttpErrorResponse && error.status === 404) {
    return { kind: 'none', message: NO_CASE_MATCHES };
  }
  const { fieldErrors, formErrors } = toFormErrors(error, 'CASE_SEARCH_FAILED');
  return { kind: 'error', messages: [...Object.values(fieldErrors), ...formErrors] };
}
