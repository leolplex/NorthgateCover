import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, of, throwError } from 'rxjs';
import {
  Policy,
  Quote,
  QuoteOptions,
  QuoteToIssue,
  ReviewQuoteRequest,
} from '../core/api/api-models';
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
  reviews: { reference: string; request: ReviewQuoteRequest }[] = [];
  reviewResult: Observable<Quote> = of(quote);

  reviewQuote(reference: string, request: ReviewQuoteRequest): Observable<Quote> {
    this.reviews.push({ reference, request });
    return this.reviewResult;
  }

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

  describe('008:FR-003 review from Find quote', () => {
    const needsReview: QuoteToIssue = {
      quote: {
        ...quote,
        insuredValue: 1200000,
        review: { ...quote.review, needed: true, threshold: 1000000 },
      },
      status: 'VALID',
      policyNumber: null,
      blockedBy: {
        code: 'QUOTE_REVIEW_REQUIRED',
        field: 'quoteReference',
        message: 'Quote Q-000001 needs review before a policy can be issued.',
      },
    };

    const approved: QuoteToIssue = {
      ...needsReview,
      quote: {
        ...needsReview.quote,
        review: {
          ...needsReview.quote.review,
          decision: 'APPROVED',
          reviewerName: 'Ana Garcia',
          reviewedOn: '2026-12-05',
        },
      },
      blockedBy: null,
    };

    function button(testId: string): HTMLButtonElement | null {
      return root().querySelector<HTMLButtonElement>(`[data-testid="${testId}"]`);
    }

    async function click(testId: string): Promise<void> {
      button(testId)!.click();
      await fixture.whenStable();
    }

    async function typeReason(reason: string): Promise<void> {
      const field = root().querySelector<HTMLTextAreaElement>('textarea[name="reason"]')!;
      field.value = reason;
      field.dispatchEvent(new Event('input'));
      await fixture.whenStable();
    }

    beforeEach(() => {
      TestBed.inject(AgentName).set('Ana Garcia');
      policies.lookupResult = of(needsReview);
    });

    afterEach(() => TestBed.inject(AgentName).clear());

    it('008:US2-AS1 008:FR-002 a valid quote that needs review offers Approve and Decline, not Issue', async () => {
      await find('Q-000001');

      expect(text('blocked-by')).toBe('Quote Q-000001 needs review before a policy can be issued.');
      expect(text('review')).toBe(
        'Needs review: the insured value 1,200,000.00 is 1,000,000.00 or more.',
      );
      expect(button('approve')).not.toBeNull();
      expect(button('decline')).not.toBeNull();
      expect(issueAction()).toBeNull();
    });

    it('011:FR-004 the decision comes after the quote being decided', async () => {
      await find('Q-000001');

      const document = root().querySelector('app-quote-result')!;
      const decision = root().querySelector('app-review-quote')!;
      expect(
        document.compareDocumentPosition(decision) & Node.DOCUMENT_POSITION_FOLLOWING,
      ).toBeTruthy();
    });

    it('008:US2-AS2 Approve sends the header name and shows the quote again', async () => {
      await find('Q-000001');

      await click('approve');

      expect(quotes.reviews).toEqual([
        {
          reference: 'Q-000001',
          request: { decision: 'APPROVE', reviewerName: 'Ana Garcia', reason: null },
        },
      ]);
      expect(policies.lookedUp).toEqual(['Q-000001', 'Q-000001']);
    });

    it('008:US2-AS3 008:EC-003 Decline sends the reason as typed', async () => {
      await find('Q-000001');
      await click('decline');
      await typeReason('Value not supported');

      await click('confirm-decline');

      expect(quotes.reviews[0].request).toEqual({
        decision: 'DECLINE',
        reviewerName: 'Ana Garcia',
        reason: 'Value not supported',
      });
    });

    it('008:FR-003 without a name in the header nothing is sent', async () => {
      TestBed.inject(AgentName).clear();
      await find('Q-000001');

      await click('approve');

      expect(quotes.reviews).toEqual([]);
      expect(root().textContent).toContain(clientErrorMessage('AGENT_NAME_REQUIRED'));
    });

    it('008:FR-005 008:US2-AS4 a refusal shows the server message', async () => {
      quotes.reviewResult = throwError(
        () =>
          new HttpErrorResponse({
            status: 409,
            error: {
              status: 409,
              errors: [
                {
                  code: 'QUOTE_ALREADY_REVIEWED',
                  field: 'quoteReference',
                  message: 'Quote Q-000001 has already been reviewed.',
                },
              ],
            },
          }),
      );
      await find('Q-000001');
      policies.lookupResult = of(approved);

      await click('approve');

      expect(policies.lookedUp).toEqual(['Q-000001', 'Q-000001']);
      expect(root().querySelector('.errors')?.textContent?.trim()).toBe(
        'Quote Q-000001 has already been reviewed.',
      );
      expect(button('approve')).toBeNull();
      expect(text('review')).toBe('Approved by Ana Garcia on 05 Dec 2026');
    });

    it('008:FR-003 a saved review is shown even when the lookup after it fails', async () => {
      quotes.reviewResult = of(approved.quote);
      await find('Q-000001');
      policies.lookupResult = throwError(() => new HttpErrorResponse({ status: 0 }));

      await click('approve');

      expect(button('approve')).toBeNull();
      expect(text('review')).toBe('Approved by Ana Garcia on 05 Dec 2026');
    });

    it('008:EC-002 an expired quote has no review actions', async () => {
      policies.lookupResult = of({ ...needsReview, status: 'EXPIRED', blockedBy: null });

      await find('Q-000001');

      expect(button('approve')).toBeNull();
    });

    it('008:FR-005 a review that gets no readable answer shows QUOTE_REVIEW_FAILED', async () => {
      quotes.reviewResult = throwError(() => new HttpErrorResponse({ status: 0 }));
      await find('Q-000001');
      await click('decline');

      await click('confirm-decline');

      expect(text('review-errors')).toBe(clientErrorMessage('QUOTE_REVIEW_FAILED'));
    });

    it('008:US2-AS4 a reviewed quote or one that does not need review has no review actions', async () => {
      policies.lookupResult = of(approved);
      await find('Q-000001');
      expect(button('approve')).toBeNull();
      expect(text('review')).toBe('Approved by Ana Garcia on 05 Dec 2026');

      policies.lookupResult = of(valid);
      await find('Q-000001');
      expect(button('approve')).toBeNull();
    });
  });
});
