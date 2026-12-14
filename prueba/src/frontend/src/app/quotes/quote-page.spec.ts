import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Observable, of, throwError } from 'rxjs';
import { CreateQuoteRequest, Quote, QuoteOptions } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { QuoteApi } from './quote-api';
import { QuoteForm } from './quote-form';
import { QuotePage } from './quote-page';

const options: QuoteOptions = {
  today: '2026-12-05',
  startDateMin: '2026-12-05',
  startDateMax: '2027-02-03',
  insuredValueMin: 10000,
  insuredValueMax: 2000000,
  businessNameMaxLength: 200,
  businessTypes: [{ code: 'RETAIL_SHOP', name: 'Retail shop', ratePerThousand: 2.1 }],
  rating: { largeValueThreshold: 500000, largeValueLoadingPercent: 10, minimumPremium: 150 },
  reviewThreshold: 1000000,
};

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
  breakdown: { basePremium: 420, largeValueLoading: 0, minimumAdjustment: 0, annualPremium: 420 },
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

class FakeQuoteApi {
  getOptionsCalls = 0;
  created: CreateQuoteRequest[] = [];
  createResult: Observable<Quote> = of(quote);
  optionsResult: Observable<QuoteOptions> = of(options);

  getOptions(): Observable<QuoteOptions> {
    this.getOptionsCalls++;
    return this.optionsResult;
  }

  createQuote(body: CreateQuoteRequest): Observable<Quote> {
    this.created.push(body);
    return this.createResult;
  }
}

describe('QuotePage', () => {
  let fixture: ComponentFixture<QuotePage>;
  let api: FakeQuoteApi;

  beforeEach(async () => {
    api = new FakeQuoteApi();
    await TestBed.configureTestingModule({
      imports: [QuotePage],
      providers: [
        { provide: QuoteApi, useValue: api },
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(QuotePage);
    await fixture.whenStable();
  });

  function root(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  async function submit(): Promise<void> {
    const form = fixture.debugElement.query(By.directive(QuoteForm)).componentInstance as QuoteForm;
    form.submitted.emit(request);
    await fixture.whenStable();
  }

  it('FR-004 FR-006 loads the quote options on start and shows the form', () => {
    expect(api.getOptionsCalls).toBe(1);
    expect(root().querySelector('app-quote-form')).not.toBeNull();
  });

  it('FR-006 EC-008 shows today from the options, not from the browser clock', async () => {
    // The browser says 15 Jun 2031; the page must still show the options' business day.
    vi.useFakeTimers({ toFake: ['Date'] });
    vi.setSystemTime(new Date(2031, 5, 15, 12, 0, 0));
    try {
      fixture = TestBed.createComponent(QuotePage);
      await fixture.whenStable();

      expect(root().querySelector('[data-testid="today"]')?.textContent?.trim()).toBe(
        'Today 05 Dec 2026',
      );
    } finally {
      vi.useRealTimers();
    }
  });

  it('FR-001 US1-AS1 a submit creates the quote and shows the priced result', async () => {
    await submit();

    expect(api.created).toEqual([request]);
    expect(root().querySelector('[data-testid="reference"]')?.textContent?.trim()).toBe('Q-000001');
    expect(root().querySelector('[role="alert"]')).toBeNull();
  });

  it('FR-006 EC-008 reloads the options after each quote, so a page left open past midnight moves on', async () => {
    api.optionsResult = of({ ...options, today: '2026-12-06', startDateMin: '2026-12-06' });

    await submit();

    expect(api.getOptionsCalls).toBe(2);
    expect(root().querySelector('[data-testid="today"]')?.textContent?.trim()).toBe(
      'Today 06 Dec 2026',
    );
    expect(root().querySelector('[data-testid="reference"]')?.textContent?.trim()).toBe('Q-000001');
  });

  it('FR-006 a failed refresh after a quote keeps the shown options and the quote, with no alert', async () => {
    api.optionsResult = throwError(() => new HttpErrorResponse({ status: 0 }));

    await submit();

    expect(root().querySelector('[data-testid="today"]')?.textContent?.trim()).toBe(
      'Today 05 Dec 2026',
    );
    expect(root().querySelector('[data-testid="reference"]')).not.toBeNull();
    expect(root().querySelector('[role="alert"]')).toBeNull();
  });

  it('FR-011 a failure that is not a Problem shows a generic alert and no result', async () => {
    api.createResult = throwError(() => new HttpErrorResponse({ status: 0 }));

    await submit();

    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      clientErrorMessage('QUOTE_REQUEST_FAILED'),
    );
    expect(root().querySelector('app-quote-result')).toBeNull();
  });

  it('FR-011 US1 options that cannot be loaded show the catalog message instead of the form', async () => {
    api.optionsResult = throwError(() => new HttpErrorResponse({ status: 0 }));
    fixture = TestBed.createComponent(QuotePage);
    await fixture.whenStable();

    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      clientErrorMessage('QUOTE_OPTIONS_UNAVAILABLE'),
    );
    expect(root().querySelector('app-quote-form')).toBeNull();
  });

  it('US2-AS1 US2-AS3 FR-011 a 400 puts each server message on its field and shows no result', async () => {
    api.createResult = throwError(
      () =>
        new HttpErrorResponse({
          status: 400,
          error: {
            type: 'https://northgate.example/problems/validation',
            title: 'The request has invalid fields.',
            status: 400,
            errors: [
              {
                code: 'BUSINESS_NAME_REQUIRED',
                field: 'businessName',
                message: 'Enter the business name.',
              },
              {
                code: 'INSURED_VALUE_OUT_OF_RANGE',
                field: 'insuredValue',
                message: 'The insured value must be between 10,000.00 and 2,000,000.00.',
              },
            ],
          },
        }),
    );

    await submit();

    const form = fixture.debugElement.query(By.directive(QuoteForm)).componentInstance as QuoteForm;
    expect(form.serverErrors()).toEqual({
      businessName: 'Enter the business name.',
      insuredValue: 'The insured value must be between 10,000.00 and 2,000,000.00.',
    });
    expect(root().querySelector('[role="alert"]')).toBeNull();
    expect(root().querySelector('app-quote-result')).toBeNull();
  });

  it('EC-015 a form-level server error shows in the alert region', async () => {
    api.createResult = throwError(
      () =>
        new HttpErrorResponse({
          status: 400,
          error: {
            type: 'https://northgate.example/problems/malformed',
            title: 'The request could not be read.',
            status: 400,
            errors: [
              {
                code: 'REQUEST_MALFORMED',
                field: null,
                message: 'The request could not be read. Check the values and try again.',
              },
            ],
          },
        }),
    );

    await submit();

    expect(root().querySelector('[role="alert"]')?.textContent).toContain(
      'The request could not be read. Check the values and try again.',
    );
  });

  describe('010:FR-005 the quote page shows every message', () => {
    function refuse(errors: { field: string | null; message: string }[]): void {
      api.createResult = throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: {
              type: 'https://northgate.example/problems/validation',
              title: 'The request has invalid fields.',
              status: 400,
              errors: errors.map((error, index) => ({ code: `CODE_${index}`, ...error })),
            },
          }),
      );
    }

    function alertText(): string {
      return root().querySelector('[role="alert"]')?.textContent ?? '';
    }

    it('010:US2-AS1 a field the form shows gets its message on the field', async () => {
      refuse([{ field: 'startDate', message: 'The start date must be between A and B.' }]);

      await submit();

      expect(root().querySelector('mat-error')?.textContent).toContain(
        'The start date must be between A and B.',
      );
      expect(root().querySelector('[role="alert"]')).toBeNull();
    });

    it('010:US2-AS2 a field the form does not show appears above the form', async () => {
      refuse([{ field: 'agentName', message: 'Enter your name.' }]);

      await submit();

      expect(alertText()).toContain('Enter your name.');
    });

    it('010:US2-AS3 a second message for a field appears above the form', async () => {
      refuse([
        { field: 'businessName', message: 'first' },
        { field: 'businessName', message: 'second' },
      ]);

      await submit();

      const form = fixture.debugElement.query(By.directive(QuoteForm))
        .componentInstance as QuoteForm;
      expect(form.serverErrors()).toEqual({ businessName: 'first' });
      expect(alertText()).toContain('second');
      expect(alertText()).not.toContain('first');
    });

    it('010:EC-002 a message is shown as text', async () => {
      refuse([{ field: null, message: '<b>x</b>' }]);

      await submit();

      const alert = root().querySelector('[role="alert"]');
      expect(alert?.textContent).toContain('<b>x</b>');
      expect(alert?.querySelector('b')).toBeNull();
    });

    it('010:EC-003 the list above the form is role="alert"', async () => {
      refuse([{ field: null, message: 'Something is wrong with the request.' }]);

      await submit();

      expect(root().querySelector('[role="alert"]')?.textContent).toContain(
        'Something is wrong with the request.',
      );
    });

    it('010:US2-AS4 an unreachable server shows the client message', async () => {
      api.createResult = throwError(
        () => new HttpErrorResponse({ status: 0, error: new ProgressEvent('error') }),
      );

      await submit();

      expect(alertText().trim()).toBe(clientErrorMessage('QUOTE_REQUEST_FAILED'));
      expect(alertText()).not.toMatch(/\d{3}/);
    });
  });
});
