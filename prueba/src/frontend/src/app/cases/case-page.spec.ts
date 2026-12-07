import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Observable, of, throwError } from 'rxjs';
import { AgentName } from '../core/agent-name';
import {
  IssuePolicyRequest,
  Policy,
  Quote,
  QuoteOptions,
  ReviewQuoteRequest,
} from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { APP_FEATURES } from '../core/features';
import { routes } from '../app.routes';
import { PolicyApi } from '../policies/policy-api';
import { QuoteApi } from '../quotes/quote-api';
import { QuotePage } from '../quotes/quote-page';
import { CaseApi, CaseData } from './case-api';
import { CasePage } from './case-page';

const options: QuoteOptions = {
  today: '2026-12-07',
  startDateMin: '2026-12-07',
  startDateMax: '2027-02-05',
  insuredValueMin: 10000,
  insuredValueMax: 2000000,
  businessNameMaxLength: 200,
  businessTypes: [
    { code: 'OFFICE', name: 'Office', ratePerThousand: 1.2 },
    { code: 'RETAIL_SHOP', name: 'Retail shop', ratePerThousand: 2.1 },
    { code: 'RESTAURANT', name: 'Restaurant', ratePerThousand: 3.4 },
    { code: 'WORKSHOP', name: 'Workshop', ratePerThousand: 4.5 },
  ],
  rating: { largeValueThreshold: 500000, largeValueLoadingPercent: 10, minimumPremium: 150 },
  reviewThreshold: 1000000,
};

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
    decision: null,
    reviewerName: null,
    reviewedOn: null,
    reason: null,
  },
};

const approved: Quote = {
  ...quote,
  review: {
    ...quote.review,
    decision: 'APPROVED',
    reviewerName: 'Ana Garcia',
    reviewedOn: '2026-12-08',
  },
};

const policy: Policy = {
  policyNumber: 'P-000010',
  quoteReference: 'Q-000028',
  businessName: 'Harbour Kitchen',
  businessType: 'RESTAURANT',
  insuredValue: 1200000,
  startDate: '2027-01-20',
  termEndDate: '2028-01-19',
  status: 'ACTIVE',
  premiumInForce: 4488,
  issuedOn: '2026-12-09',
  versions: [
    { number: 1, effectiveDate: '2027-01-20', insuredValue: 1200000, breakdown: quote.breakdown },
  ],
  movements: [
    {
      type: 'ISSUE',
      effectiveDate: '2027-01-20',
      amount: 4488,
      recordedBy: 'Luis Perez',
      recordedAt: '2026-12-09T09:00:00+00:00',
      recordedOn: '2026-12-09',
      reason: 'Issued from quote Q-000028',
    },
  ],
};

class FakeCaseApi {
  requested: string[] = [];
  result: Observable<CaseData> = of({
    quoteToIssue: { quote, status: 'VALID', policyNumber: null, blockedBy: null },
    policy: null,
  });

  loadCase(reference: string): Observable<CaseData> {
    this.requested.push(reference);
    return this.result;
  }
}

class FakeQuoteApi {
  reviews: { reference: string; request: ReviewQuoteRequest }[] = [];
  reviewResult: Observable<Quote> = of(approved);

  getOptions(): Observable<QuoteOptions> {
    return of(options);
  }

  reviewQuote(reference: string, request: ReviewQuoteRequest): Observable<Quote> {
    this.reviews.push({ reference, request });
    return this.reviewResult;
  }
}

class FakePolicyApi {
  issued: IssuePolicyRequest[] = [];
  issueResult: Observable<Policy> = of(policy);

  issuePolicy(request: IssuePolicyRequest): Observable<Policy> {
    this.issued.push(request);
    return this.issueResult;
  }
}

describe('011:FR-001 CasePage, one page per case', () => {
  let fixture: ComponentFixture<CasePage>;
  let api: FakeCaseApi;
  let quotes: FakeQuoteApi;
  let policies: FakePolicyApi;

  beforeEach(() => {
    api = new FakeCaseApi();
    quotes = new FakeQuoteApi();
    policies = new FakePolicyApi();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: CaseApi, useValue: api },
        { provide: QuoteApi, useValue: quotes },
        { provide: PolicyApi, useValue: policies },
      ],
    });
  });

  function button(testId: string): HTMLButtonElement | null {
    return root().querySelector<HTMLButtonElement>(`[data-testid="${testId}"]`);
  }

  async function click(testId: string): Promise<void> {
    button(testId)!.click();
    await fixture.whenStable();
  }

  function currentStep(): string | null | undefined {
    return root().querySelector('app-case-progress li[aria-current="step"] .label')?.textContent;
  }

  async function render(reference = 'Q-000028'): Promise<void> {
    fixture = TestBed.createComponent(CasePage);
    fixture.componentRef.setInput('reference', reference);
    await fixture.whenStable();
  }

  function root(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function text(selector: string): string | undefined {
    return root().querySelector(selector)?.textContent?.replace(/\s+/g, ' ').trim();
  }

  it('011:FR-001 011:US1-AS1 shows the business, where the case stands, the quote and the activity', async () => {
    await render();

    expect(api.requested).toEqual(['Q-000028']);
    expect(text('h1')).toBe('Harbour Kitchen');
    expect(text('.meta')).toBe('Restaurant · case opened 07 Dec 2026');
    expect(root().querySelectorAll('app-case-progress li').length).toBe(4);
    expect(
      root().querySelector('app-case-progress li[aria-current="step"] .label')?.textContent,
    ).toBe('Review');
    expect(text('app-quote-result [data-testid="reference"]')).toBe('Q-000028');
    expect(text('app-quote-result [data-testid="annual-premium"]')).toBe('€4,488.00');
    expect(text('app-case-activity li')).toContain('Quote Q-000028 priced');
  });

  it('011:FR-001 the quote document has no Issue action of its own; the case offers it', async () => {
    api.result = of({
      quoteToIssue: { quote: approved, status: 'VALID', policyNumber: null, blockedBy: null },
      policy: null,
    });
    await render();

    expect(root().querySelector('app-quote-result app-issue-policy')).toBeNull();
  });

  it('011:US1-AS3 an issued case shows the policy, its status and its history with the quote', async () => {
    api.result = of({
      quoteToIssue: {
        quote: approved,
        status: 'ISSUED',
        policyNumber: 'P-000010',
        blockedBy: null,
      },
      policy,
    });
    await render();

    expect(text('app-policy-timeline [data-testid="policy-number"]')).toBe('P-000010');
    expect(text('app-quote-result [data-testid="reference"]')).toBe('Q-000028');
    expect(
      root().querySelector('app-case-progress li[aria-current="step"] .label')?.textContent,
    ).toBe('Changes');
    expect(text('app-case-activity')).toContain('Policy P-000010 issued');
  });

  it('011:US1-AS4 a case that cannot go on says why and offers a new quote', async () => {
    const declined: Quote = {
      ...quote,
      review: {
        ...quote.review,
        decision: 'DECLINED',
        reviewerName: 'Ana Garcia',
        reviewedOn: '2026-12-08',
        reason: 'Kitchen fire risk',
      },
    };
    api.result = of({
      quoteToIssue: { quote: declined, status: 'VALID', policyNumber: null, blockedBy: null },
      policy: null,
    });
    await render();

    expect(text('[data-testid="case-stopped"] p')).toBe(
      'Declined by Ana Garcia: Kitchen fire risk',
    );
    const link = root().querySelector('[data-testid="case-stopped"] a');
    expect(link?.textContent?.trim()).toBe('New quote');
    expect(link?.getAttribute('href')).toBe('/');
  });

  it('011:EC-001 a reference no quote has shows the server message, never a blank page', async () => {
    api.result = throwError(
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
    await render('Q-999999');

    expect(text('[role="alert"]')).toBe('No quote has this reference.');
    expect(root().querySelector('app-case-progress')).toBeNull();
    expect(text('a[href="/"]')).toBe('New quote');
  });

  it('011:FR-001 when the server cannot be reached, says the case could not be loaded', async () => {
    api.result = throwError(() => new HttpErrorResponse({ status: 0 }));
    await render();

    expect(text('[role="alert"]')).toBe(clientErrorMessage('CASE_LOAD_FAILED'));
  });

  it('011:FR-001 opening another reference loads that case', async () => {
    await render('Q-000028');
    fixture.componentRef.setInput('reference', 'Q-000029');
    await fixture.whenStable();

    expect(api.requested).toEqual(['Q-000028', 'Q-000029']);
  });

  describe('011:FR-004 review on the case', () => {
    const atReview: CaseData = {
      quoteToIssue: {
        quote,
        status: 'VALID',
        policyNumber: null,
        blockedBy: {
          code: 'QUOTE_REVIEW_REQUIRED',
          field: 'quoteReference',
          message: 'Quote Q-000028 needs review before a policy can be issued.',
        },
      },
      policy: null,
    };
    const afterApproval: CaseData = {
      quoteToIssue: { quote: approved, status: 'VALID', policyNumber: null, blockedBy: null },
      policy: null,
    };

    beforeEach(() => {
      localStorage.clear();
      TestBed.inject(AgentName).set('Ana Garcia');
      api.result = of(atReview);
    });

    afterEach(() => TestBed.inject(AgentName).clear());

    it('011:FR-004 011:US2-AS2 shows why review is needed, then the quote, then the decision', async () => {
      await render();

      const why = root().querySelector('[data-testid="review-why"]')!;
      const document = root().querySelector('app-quote-result')!;
      const decision = root().querySelector('app-review-quote')!;
      expect(why.textContent?.replace(/\s+/g, ' ').trim()).toBe(
        'Needs review: the insured value 1,200,000.00 is 1,000,000.00 or more.',
      );
      expect(why.compareDocumentPosition(document) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
      expect(
        document.compareDocumentPosition(decision) & Node.DOCUMENT_POSITION_FOLLOWING,
      ).toBeTruthy();
      expect(button('approve')?.textContent?.trim()).toBe('Approve');
      expect(button('decline')?.textContent?.trim()).toBe('Decline…');
    });

    it('011:FR-004 011:US2-AS2 "needs review" is information, not an error', async () => {
      await render();

      const why = root().querySelector('[data-testid="review-why"]')!;
      expect(why.getAttribute('role')).toBe('status');
      expect(why.closest('[role="alert"]')).toBeNull();
      expect(root().querySelector('[role="alert"]')).toBeNull();
    });

    it('011:FR-004 Decline… asks for the reason before anything is sent', async () => {
      await render();
      expect(root().querySelector('textarea[name="reason"]')).toBeNull();

      await click('decline');

      expect(root().querySelector('textarea[name="reason"]')).not.toBeNull();
      expect(quotes.reviews).toEqual([]);
    });

    it('011:FR-014 011:US2-AS2 011:FR-006 Approve posts the 008 review body and the case moves on', async () => {
      await render();
      api.result = of(afterApproval);

      await click('approve');

      expect(quotes.reviews).toEqual([
        {
          reference: 'Q-000028',
          request: { decision: 'APPROVE', reviewerName: 'Ana Garcia', reason: null },
        },
      ]);
      expect(api.requested).toEqual(['Q-000028', 'Q-000028']);
      expect(currentStep()).toBe('Policy');
      expect(root().querySelector('app-review-quote')).toBeNull();
    });

    it('011:FR-014 011:US2-AS2 Decline sends the reason as typed', async () => {
      await render();
      await click('decline');
      const field = root().querySelector<HTMLTextAreaElement>('textarea[name="reason"]')!;
      field.value = 'Kitchen fire risk';
      field.dispatchEvent(new Event('input'));
      await fixture.whenStable();

      await click('confirm-decline');

      expect(quotes.reviews[0].request).toEqual({
        decision: 'DECLINE',
        reviewerName: 'Ana Garcia',
        reason: 'Kitchen fire risk',
      });
    });

    it('011:FR-006 011:EC-003 a refused review reloads the case and keeps the message', async () => {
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
                  message: 'Quote Q-000028 has already been reviewed.',
                },
              ],
            },
          }),
      );
      await render();
      api.result = of(afterApproval);

      await click('approve');

      expect(api.requested).toEqual(['Q-000028', 'Q-000028']);
      expect(text('[data-testid="case-notice"]')).toBe('Quote Q-000028 has already been reviewed.');
      expect(currentStep()).toBe('Policy');
    });

    it('011:FR-003 no review decision is offered once the quote is reviewed', async () => {
      api.result = of(afterApproval);
      await render();

      expect(root().querySelector('app-review-quote')).toBeNull();
      expect(root().querySelector('[data-testid="review-why"]')).toBeNull();
    });
  });

  describe('011:US2-AS3 issue on the case', () => {
    const readyToIssue: CaseData = {
      quoteToIssue: { quote: approved, status: 'VALID', policyNumber: null, blockedBy: null },
      policy: null,
    };
    const issued: CaseData = {
      quoteToIssue: {
        quote: approved,
        status: 'ISSUED',
        policyNumber: 'P-000010',
        blockedBy: null,
      },
      policy,
    };

    beforeEach(() => {
      localStorage.clear();
      TestBed.inject(AgentName).set('Luis Perez');
      api.result = of(readyToIssue);
    });

    afterEach(() => TestBed.inject(AgentName).clear());

    it('011:US2-AS3 a quote ready to issue offers Issue policy', async () => {
      await render();

      expect(currentStep()).toBe('Policy');
      expect(button('issue-policy')?.textContent?.trim()).toBe('Issue policy');
    });

    it('011:FR-014 011:US2-AS3 011:FR-006 Issue posts the 003 body and the case shows the policy on the same page', async () => {
      await render();
      api.result = of(issued);

      await click('issue-policy');

      expect(policies.issued).toEqual([{ quoteReference: 'Q-000028', agentName: 'Luis Perez' }]);
      expect(api.requested).toEqual(['Q-000028', 'Q-000028']);
      expect(currentStep()).toBe('Changes');
      expect(text('app-policy-timeline [data-testid="policy-number"]')).toBe('P-000010');
      expect(root().querySelector('app-issued-policy')).toBeNull();
      expect(button('issue-policy')).toBeNull();
    });

    it('011:FR-006 the issued policy shows even when the reload after it fails', async () => {
      await render();
      api.result = throwError(() => new HttpErrorResponse({ status: 0 }));

      await click('issue-policy');

      expect(currentStep()).toBe('Changes');
      expect(text('app-policy-timeline [data-testid="policy-number"]')).toBe('P-000010');
    });

    it('011:US2-AS6 a refused issue shows the server message on the case', async () => {
      policies.issueResult = throwError(
        () =>
          new HttpErrorResponse({
            status: 422,
            error: {
              status: 422,
              errors: [
                {
                  code: 'QUOTE_EXPIRED',
                  field: 'quoteReference',
                  message: 'Quote Q-000028 expired on 2027-01-06. Create a new quote.',
                },
              ],
            },
          }),
      );
      await render();

      await click('issue-policy');

      expect(root().textContent).toContain(
        'Quote Q-000028 expired on 2027-01-06. Create a new quote.',
      );
    });
  });
});

describe('011 research R-7 the case route is behind the caseView flag', () => {
  async function landOn(caseView: boolean): Promise<unknown> {
    TestBed.configureTestingModule({
      providers: [
        // As app.config.ts: route parameters bind to component inputs.
        provideRouter(routes, withComponentInputBinding()),
        { provide: APP_FEATURES, useValue: { caseView } },
        { provide: CaseApi, useClass: FakeCaseApi },
        { provide: QuoteApi, useClass: FakeQuoteApi },
      ],
    });
    const harness = await RouterTestingHarness.create();
    return harness.navigateByUrl('/cases/Q-000028');
  }

  it('011:FR-001 off, /cases/Q-… does not match and falls through to New quote', async () => {
    expect(await landOn(false)).toBeInstanceOf(QuotePage);
  });

  it('011:FR-001 on, /cases/Q-… opens the case page', async () => {
    expect(await landOn(true)).toBeInstanceOf(CasePage);
  });
});
