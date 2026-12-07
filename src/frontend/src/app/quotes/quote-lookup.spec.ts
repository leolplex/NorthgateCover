import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, of, throwError } from 'rxjs';
import { Policy, Quote, QuoteOptions, QuoteToIssue } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { AgentName } from '../core/agent-name';
import { PolicyApi } from '../policies/policy-api';
import { QuoteApi } from './quote-api';
import { QuoteLookup } from './quote-lookup';

const options: QuoteOptions = {
  today: '2026-12-10',
  startDateMin: '2026-12-10',
  startDateMax: '2027-02-08',
  insuredValueMin: 10000,
  insuredValueMax: 2000000,
  businessNameMaxLength: 200,
  businessTypes: [{ code: 'RETAIL_SHOP', name: 'Retail shop', ratePerThousand: 2.1 }],
  rating: { largeValueThreshold: 500000, largeValueLoadingPercent: 10, minimumPremium: 150 },
  reviewThreshold: 1000000,
};

const quote: Quote = {
  reference: 'Q-000001',
  businessName: 'Corner Books',
  businessType: 'RETAIL_SHOP',
  insuredValue: 200000,
  startDate: '2027-01-15',
  termEndDate: '2028-01-14',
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

const valid: QuoteToIssue = { quote, status: 'VALID', policyNumber: null, blockedBy: null };

class FakePolicyApi {
  lookedUp: string[] = [];
  lookupResult: Observable<QuoteToIssue> = of(valid);

  getQuoteToIssue(reference: string): Observable<QuoteToIssue> {
    this.lookedUp.push(reference);
    return this.lookupResult;
  }

  issuePolicy(): Observable<Policy> {
    return of({
      policyNumber: 'P-000001',
      quoteReference: 'Q-000001',
      movements: [],
    } as unknown as Policy);
  }
}

class FakeQuoteApi {
  optionsResult: Observable<QuoteOptions> = of(options);

  getOptions(): Observable<QuoteOptions> {
    return this.optionsResult;
  }
}

describe('003:US3 QuoteLookup, the Find quote page', () => {
  let fixture: ComponentFixture<QuoteLookup>;
  let policies: FakePolicyApi;
  let quotes: FakeQuoteApi;

  beforeEach(async () => {
    policies = new FakePolicyApi();
    quotes = new FakeQuoteApi();
    await TestBed.configureTestingModule({
      imports: [QuoteLookup],
      providers: [
        { provide: PolicyApi, useValue: policies },
        { provide: QuoteApi, useValue: quotes },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(QuoteLookup);
    await fixture.whenStable();
  });

  function root(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function text(testId: string): string | undefined {
    return root()
      .querySelector(`[data-testid="${testId}"]`)
      ?.textContent?.replace(/\s+/g, ' ')
      .trim();
  }

  async function find(reference: string): Promise<void> {
    const input = root().querySelector<HTMLInputElement>('input[name="reference"]')!;
    input.value = reference;
    input.dispatchEvent(new Event('input'));
    root().querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  }

  function issueAction(): Element | null {
    return root().querySelector('app-issue-policy');
  }

  it('003:US3-AS1 003:EC-006 looks up the trimmed reference', async () => {
    await find('  q-000001 ');

    expect(policies.lookedUp).toEqual(['q-000001']);
    expect(root().querySelector('label')?.textContent?.trim()).toBe('Quote reference');
  });

  it('003:US3-AS1 shows a valid quote as priced, with its status and the issue action', async () => {
    await find('Q-000001');

    expect(text('reference')).toBe('Q-000001');
    expect(text('annual-premium')).toBe('€420.00');
    expect(text('quote-status')).toBe('Valid');
    expect(issueAction()).not.toBeNull();
  });

  it('003:US3-AS3 shows an issued quote with its policy number and no action', async () => {
    policies.lookupResult = of({
      quote,
      status: 'ISSUED',
      policyNumber: 'P-000001',
      blockedBy: {
        code: 'QUOTE_ALREADY_ISSUED',
        field: 'quoteReference',
        message: 'Quote Q-000001 has already been issued as policy P-000001.',
      },
    });

    await find('Q-000001');

    expect(text('quote-status')).toBe('Issued as policy P-000001');
    expect(issueAction()).toBeNull();
  });

  it('003:US3-AS2 shows an expired quote with the server message and no action', async () => {
    policies.lookupResult = of({
      quote,
      status: 'EXPIRED',
      policyNumber: null,
      blockedBy: {
        code: 'QUOTE_EXPIRED',
        field: 'quoteReference',
        message: 'Quote Q-000001 expired on 2027-01-04. Create a new quote.',
      },
    });

    await find('Q-000001');

    expect(text('quote-status')).toBe('Expired');
    expect(text('blocked-by')).toBe('Quote Q-000001 expired on 2027-01-04. Create a new quote.');
    expect(issueAction()).toBeNull();
  });

  it('003:FR-015 003:FR-018 a valid quote whose start has passed says so, with no action', async () => {
    policies.lookupResult = of({
      quote,
      status: 'VALID',
      policyNumber: null,
      blockedBy: {
        code: 'QUOTE_START_DATE_PASSED',
        field: 'quoteReference',
        message: 'The start date of quote Q-000001, 2026-12-05, has passed. Create a new quote.',
      },
    });

    await find('Q-000001');

    expect(text('quote-status')).toBe('Valid');
    expect(text('blocked-by')).toBe(
      'The start date of quote Q-000001, 2026-12-05, has passed. Create a new quote.',
    );
    expect(issueAction()).toBeNull();
  });

  it('003:US3-AS4 a 404 shows the server message and no quote', async () => {
    policies.lookupResult = throwError(
      () =>
        new HttpErrorResponse({
          status: 404,
          error: {
            type: 'https://northgate.example/problems/quote-not-found',
            title: 'Quote not found.',
            status: 404,
            errors: [
              { code: 'QUOTE_NOT_FOUND', field: null, message: 'No quote has this reference.' },
            ],
          },
        }),
    );

    await find('Q-999999');

    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      'No quote has this reference.',
    );
    expect(root().querySelector('app-quote-result')).toBeNull();
  });

  it('003:US3-AS4 a network failure shows QUOTE_LOOKUP_FAILED', async () => {
    policies.lookupResult = throwError(() => new HttpErrorResponse({ status: 0 }));

    await find('Q-000001');

    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      clientErrorMessage('QUOTE_LOOKUP_FAILED'),
    );
  });

  it('003:FR-001 an empty reference asks for one and sends no request', async () => {
    await find('   ');

    expect(policies.lookedUp).toEqual([]);
    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      clientErrorMessage('QUOTE_REFERENCE_REQUIRED'),
    );
  });

  it('003:US3-AS1 a new lookup replaces the previous quote and error', async () => {
    policies.lookupResult = throwError(() => new HttpErrorResponse({ status: 0 }));
    await find('Q-000001');

    policies.lookupResult = of(valid);
    await find('Q-000001');

    expect(root().querySelector('[role="alert"]')).toBeNull();
    expect(text('quote-status')).toBe('Valid');
  });

  it('003:FR-015 keeps the options message after a lookup, which still shows the status', async () => {
    quotes.optionsResult = throwError(() => new HttpErrorResponse({ status: 0 }));
    fixture = TestBed.createComponent(QuoteLookup);
    await fixture.whenStable();

    await find('Q-000001');

    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      clientErrorMessage('QUOTE_OPTIONS_UNAVAILABLE'),
    );
    expect(text('quote-status')).toBe('Valid');
  });

  it('003:US3-AS3 issuing from the page turns the status to Issued with the new number', async () => {
    localStorage.clear();
    TestBed.inject(AgentName).set('Ana Garcia');
    await find('Q-000001');

    (root().querySelector('button[data-testid="issue-policy"]') as HTMLButtonElement).click();
    await fixture.whenStable();

    expect(text('quote-status')).toBe('Issued as policy P-000001');
    expect(text('blocked-by')).toBeUndefined();
    localStorage.clear();
  });
});
