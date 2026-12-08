import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { Policy, Quote, QuoteToIssue } from '../core/api/api-models';
import { CaseApi } from './case-api';

const quote: Quote = {
  reference: 'Q-000028',
  businessName: 'Harbour Kitchen',
  businessType: 'RESTAURANT',
  insuredValue: 1200000,
  startDate: '2027-01-20',
  termEndDate: '2028-01-19',
  breakdown: {
    basePremium: 4080,
    largeValueLoading: 408,
    minimumAdjustment: 0,
    annualPremium: 4488,
  },
  createdOn: '2026-12-07',
  validUntil: '2027-01-06',
  review: {
    needed: true,
    threshold: 1000000,
    decision: 'APPROVED',
    reviewerName: 'Ana Garcia',
    reviewedOn: '2026-12-07',
    reason: null,
  },
} as Quote;

const policy = { policyNumber: 'P-000010', quoteReference: 'Q-000028' } as Policy;

describe('011:FR-001 CaseApi, a case loaded from the quote and its policy (research R-1)', () => {
  let api: CaseApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(CaseApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('011:FR-001 a quote not yet issued loads with one read and no policy', async () => {
    const loaded = firstValueFrom(api.loadCase('Q-000028'));
    const toIssue: QuoteToIssue = { quote, status: 'VALID', policyNumber: null, blockedBy: null };
    http.expectOne('/api/quotes/Q-000028').flush(toIssue);

    expect(await loaded).toEqual({ quoteToIssue: toIssue, policy: null });
  });

  it('011:FR-001 011:US1-AS3 an issued quote also loads the policy it was issued as', async () => {
    const loaded = firstValueFrom(api.loadCase('Q-000028'));
    const toIssue: QuoteToIssue = {
      quote,
      status: 'ISSUED',
      policyNumber: 'P-000010',
      blockedBy: null,
    };
    http.expectOne('/api/quotes/Q-000028').flush(toIssue);
    http.expectOne('/api/policies/P-000010').flush(policy);

    expect(await loaded).toEqual({ quoteToIssue: toIssue, policy });
  });

  it('011:FR-001 a policy number opens the case of its quote, reading the policy once', async () => {
    const loaded = firstValueFrom(api.loadCase(' p-000010 '));
    const toIssue: QuoteToIssue = {
      quote,
      status: 'ISSUED',
      policyNumber: 'P-000010',
      blockedBy: null,
    };
    http.expectOne('/api/policies/P-000010').flush(policy);
    http.expectOne('/api/quotes/Q-000028').flush(toIssue);

    expect(await loaded).toEqual({ quoteToIssue: toIssue, policy });
  });

  it('011:FR-001 the reference is encoded into the address', async () => {
    const loaded = firstValueFrom(api.loadCase('Q 1/2'));
    http
      .expectOne('/api/quotes/Q%201%2F2')
      .flush({ quote, status: 'VALID', policyNumber: null, blockedBy: null });
    await loaded;
  });

  it('011:EC-001 a quote that does not exist fails with the server refusal', async () => {
    const loaded = firstValueFrom(api.loadCase('Q-999999'));
    http
      .expectOne('/api/quotes/Q-999999')
      .flush({ status: 404, errors: [] }, { status: 404, statusText: 'Not Found' });

    const error = await loaded.catch((e: unknown) => e);
    expect(error).toBeInstanceOf(HttpErrorResponse);
    expect((error as HttpErrorResponse).status).toBe(404);
  });

  it('011:FR-009 searchQuotes sends the trimmed text and the page', async () => {
    const page = { items: [], page: 2, pageSize: 20, totalItems: 0, totalPages: 0 };
    const found = firstValueFrom(api.searchQuotes('  harbour ', 2));
    const request = http.expectOne((r) => r.url === '/api/quotes');
    expect(request.request.params.get('q')).toBe('harbour');
    expect(request.request.params.get('page')).toBe('2');
    request.flush(page);

    expect(await found).toEqual(page);
  });

  it('011:FR-009 empty text is not sent, so every quote is listed', async () => {
    const found = firstValueFrom(api.searchQuotes('   ', 1));
    const request = http.expectOne((r) => r.url === '/api/quotes');
    expect(request.request.params.has('q')).toBe(false);
    request.flush({ items: [], page: 1, pageSize: 20, totalItems: 0, totalPages: 0 });
    await found;
  });
});
