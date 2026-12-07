import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map, of, switchMap } from 'rxjs';
import { Policy, QuoteSearchPage, QuoteToIssue } from '../core/api/api-models';
import { PolicyApi } from '../policies/policy-api';

/** What a case page reads: the quote with its issue status, and its policy once issued. */
export interface CaseData {
  readonly quoteToIssue: QuoteToIssue;
  readonly policy: Policy | null;
}

/**
 * Loads a case from the reads that exist (011 research R-1): the quote with its issue status
 * (003), then the policy it was issued as (006). A refusal of either passes through unchanged.
 */
@Injectable({ providedIn: 'root' })
export class CaseApi {
  private readonly http = inject(HttpClient);
  private readonly policies = inject(PolicyApi);

  loadCase(reference: string): Observable<CaseData> {
    return this.policies
      .getQuoteToIssue(reference)
      .pipe(
        switchMap((quoteToIssue) =>
          quoteToIssue.status === 'ISSUED' && quoteToIssue.policyNumber !== null
            ? this.policies
                .getPolicy(quoteToIssue.policyNumber)
                .pipe(map((policy): CaseData => ({ quoteToIssue, policy })))
            : of<CaseData>({ quoteToIssue, policy: null }),
        ),
      );
  }

  /** One page of quotes matching the text, newest first; empty text lists every quote (011:FR-009). */
  searchQuotes(q: string, page: number): Observable<QuoteSearchPage> {
    let params = new HttpParams().set('page', page);
    if (q.trim().length > 0) {
      params = params.set('q', q.trim());
    }
    return this.http.get<QuoteSearchPage>('/api/quotes', { params });
  }
}
