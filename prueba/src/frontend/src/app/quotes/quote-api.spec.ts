import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { CreateQuoteRequest, Quote, QuoteOptions } from '../core/api/api-models';
import { QuoteApi } from './quote-api';

describe('QuoteApi', () => {
  let api: QuoteApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(QuoteApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('FR-004 FR-005 FR-006 getOptions() reads GET /api/quote-options', async () => {
    const options: QuoteOptions = {
      today: '2026-12-05',
      startDateMin: '2026-12-05',
      startDateMax: '2027-02-03',
      insuredValueMin: 10000,
      insuredValueMax: 2000000,
      businessNameMaxLength: 200,
      businessTypes: [{ code: 'OFFICE', name: 'Office', ratePerThousand: 1.2 }],
      rating: { largeValueThreshold: 500000, largeValueLoadingPercent: 10, minimumPremium: 150 },
      reviewThreshold: 1000000,
    };

    const result = firstValueFrom(api.getOptions());
    const req = http.expectOne('/api/quote-options');
    expect(req.request.method).toBe('GET');
    req.flush(options);

    expect(await result).toEqual(options);
  });

  it('FR-001 createQuote() posts the request unchanged and returns the typed quote', async () => {
    const request: CreateQuoteRequest = {
      businessName: 'Corner Books',
      businessType: 'RETAIL_SHOP',
      insuredValue: 200000,
      startDate: '2026-12-05',
    };
    const quote: Quote = {
      reference: 'Q-000001',
      businessName: 'Corner Books',
      businessType: 'RETAIL_SHOP',
      insuredValue: 200000,
      startDate: '2026-12-05',
      termEndDate: '2027-12-04',
      breakdown: {
        basePremium: 420,
        largeValueLoading: 0,
        minimumAdjustment: 0,
        annualPremium: 420,
      },
      createdOn: '2026-12-05',
      validUntil: '2027-01-04',
      review: {
        needed: false,
        threshold: null,
        decision: null,
        reviewerName: null,
        reviewedOn: null,
        reason: null,
      },
    };

    const result = firstValueFrom(api.createQuote(request));
    const req = http.expectOne('/api/quotes');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    req.flush(quote, { status: 201, statusText: 'Created' });

    expect(await result).toEqual(quote);
  });

  it('008:FR-003 reviewQuote() posts the request to the encoded reference and returns the quote', async () => {
    const request = { decision: 'DECLINE' as const, reviewerName: 'Ana Garcia', reason: 'No' };
    const reviewed = { reference: 'Q-000001' } as Quote;

    const result = firstValueFrom(api.reviewQuote('Q 1/2', request));
    const req = http.expectOne('/api/quotes/Q%201%2F2/review');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    req.flush(reviewed);

    expect(await result).toEqual(reviewed);
  });
});
