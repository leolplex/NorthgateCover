import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, firstValueFrom, of, throwError } from 'rxjs';
import { Policy, QuoteToIssue } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { PolicyApi } from '../policies/policy-api';
import { CaseSearchRule, NO_CASE_MATCHES } from './case-search-rule';

const notFound = (message: string) =>
  new HttpErrorResponse({
    status: 404,
    error: { status: 404, errors: [{ code: 'NOT_FOUND', field: null, message }] },
  });

class FakePolicyApi {
  quotesAsked: string[] = [];
  policiesAsked: string[] = [];
  quoteResult: Observable<QuoteToIssue> = of({} as QuoteToIssue);
  policyResult: Observable<Policy> = of({ quoteReference: 'Q-000028' } as Policy);

  getQuoteToIssue(reference: string): Observable<QuoteToIssue> {
    this.quotesAsked.push(reference);
    return this.quoteResult;
  }

  getPolicy(policyNumber: string): Observable<Policy> {
    this.policiesAsked.push(policyNumber);
    return this.policyResult;
  }
}

describe('011:US3-AS1 CaseSearchRule, where the header search leads (research R-3)', () => {
  let rule: CaseSearchRule;
  let policies: FakePolicyApi;

  beforeEach(() => {
    policies = new FakePolicyApi();
    TestBed.configureTestingModule({ providers: [{ provide: PolicyApi, useValue: policies }] });
    rule = TestBed.inject(CaseSearchRule);
  });

  const resolve = (text: string) => firstValueFrom(rule.resolve(text));

  it('011:US3-AS1 a quote reference opens its case, trimmed and in capitals', async () => {
    expect(await resolve('  q-000028 ')).toEqual({ kind: 'open', reference: 'Q-000028' });
    expect(policies.quotesAsked).toEqual(['Q-000028']);
  });

  it('011:US3-AS1 a policy number opens the case of the quote it was issued from', async () => {
    expect(await resolve(' p-000010')).toEqual({ kind: 'open', reference: 'Q-000028' });
    expect(policies.policiesAsked).toEqual(['P-000010']);
  });

  it('011:EC-002 a quote reference no quote has says no case matches, not a name search', async () => {
    policies.quoteResult = throwError(() => notFound('No quote has this reference.'));

    expect(await resolve('Q-999999')).toEqual({ kind: 'none', message: NO_CASE_MATCHES });
  });

  it('011:EC-002 a policy number no policy has says no case matches', async () => {
    policies.policyResult = throwError(() => notFound('No policy has this number.'));

    expect(await resolve('P-999999')).toEqual({ kind: 'none', message: NO_CASE_MATCHES });
    expect(NO_CASE_MATCHES).toBe('No case matches your search.');
  });

  it('011:US3-AS2 any other text lists the matching cases, trimmed', async () => {
    expect(await resolve('  harbour ')).toEqual({ kind: 'list', q: 'harbour' });
    expect(await resolve('Q-12a')).toEqual({ kind: 'list', q: 'Q-12a' });
    expect(policies.quotesAsked).toEqual([]);
    expect(policies.policiesAsked).toEqual([]);
  });

  it('011:US3-AS2 empty text lists every case', async () => {
    expect(await resolve('   ')).toEqual({ kind: 'list', q: '' });
  });

  it('011:FR-008 when the server cannot be reached, says the search could not be run', async () => {
    policies.policyResult = throwError(() => new HttpErrorResponse({ status: 0 }));

    expect(await resolve('P-000010')).toEqual({
      kind: 'error',
      messages: [clientErrorMessage('CASE_SEARCH_FAILED')],
    });
  });
});
