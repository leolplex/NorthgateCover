import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Observable, of, throwError } from 'rxjs';
import { routes } from './app.routes';
import { CaseApi } from './cases/case-api';
import { CasePage } from './cases/case-page';
import { CaseSearch } from './cases/case-search';
import { Policy, QuoteSearchPage } from './core/api/api-models';
import { PolicyApi } from './policies/policy-api';
import { QuoteApi } from './quotes/quote-api';

describe('011:FR-013 011:EC-004 the old page addresses lead to the case or the search', () => {
  const emptyPage: QuoteSearchPage = {
    items: [],
    page: 1,
    pageSize: 20,
    totalItems: 0,
    totalPages: 0,
  };

  class FakePolicyApi {
    policyResult: Observable<Policy> = of({ quoteReference: 'Q-000028' } as Policy);
    getPolicy(): Observable<Policy> {
      return this.policyResult;
    }
    getQuoteToIssue() {
      return of();
    }
    searchPolicies() {
      return of(emptyPage);
    }
  }

  let policies: FakePolicyApi;

  async function land(url: string): Promise<{ page: unknown; url: string }> {
    policies = policies ?? new FakePolicyApi();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes, withComponentInputBinding()),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: PolicyApi, useValue: policies },
        { provide: CaseApi, useValue: { loadCase: () => of(), searchQuotes: () => of(emptyPage) } },
        { provide: QuoteApi, useValue: { getOptions: () => of() } },
      ],
    });
    const harness = await RouterTestingHarness.create();
    const page = await harness.navigateByUrl(url);
    return { page, url: TestBed.inject(Router).url };
  }

  beforeEach(() => {
    policies = new FakePolicyApi();
  });

  it('011:EC-004 Find quote with a reference opens that case', async () => {
    const landed = await land('/quotes/find?reference=Q-000028');

    expect(landed.url).toBe('/cases/Q-000028');
    expect(landed.page).toBeInstanceOf(CasePage);
  });

  it('011:EC-004 Find quote without one opens the search', async () => {
    const landed = await land('/quotes/find');

    expect(landed.url).toBe('/cases');
    expect(landed.page).toBeInstanceOf(CaseSearch);
  });

  it('011:EC-004 Policy history with a number opens the case of its quote', async () => {
    expect((await land('/policies/history?number=P-000010')).url).toBe('/cases/Q-000028');
  });

  it('011:EC-004 Policy history without a number, or with one no policy has, opens the search', async () => {
    expect((await land('/policies/history')).url).toBe('/cases');

    TestBed.resetTestingModule();
    policies.policyResult = throwError(() => new HttpErrorResponse({ status: 404 }));
    expect((await land('/policies/history?number=P-999999')).url).toBe('/cases');
  });

  it('011:EC-004 Endorse and Cancel open the search, as the action needs a case first', async () => {
    expect((await land('/policies/endorse')).url).toBe('/cases');

    TestBed.resetTestingModule();
    expect((await land('/policies/cancel')).url).toBe('/cases');
  });

  it('011:EC-004 Search policies keeps its text in the case search', async () => {
    const landed = await land('/policies/search?q=harbour');

    expect(landed.url).toBe('/cases?q=harbour');
    expect(landed.page).toBeInstanceOf(CaseSearch);
  });

  it('011:EC-004 011:FR-015 Search policies keeps its status too', async () => {
    expect((await land('/policies/search?q=harbour&status=CANCELLED')).url).toBe(
      '/cases?q=harbour&status=CANCELLED',
    );
  });
});
