import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, of, throwError } from 'rxjs';
import { Quote, ReviewQuoteRequest } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { AgentName } from '../core/agent-name';
import { QuoteApi } from './quote-api';
import { ReviewQuote } from './review-quote';

const reviewed = { reference: 'Q-000001' } as Quote;

class FakeQuoteApi {
  reviews: { reference: string; request: ReviewQuoteRequest }[] = [];
  reviewResult: Observable<Quote> = of(reviewed);

  reviewQuote(reference: string, request: ReviewQuoteRequest): Observable<Quote> {
    this.reviews.push({ reference, request });
    return this.reviewResult;
  }
}

/** The review decision, used on the case page (008:FR-003, 011:FR-004). */
describe('008:FR-003 ReviewQuote, the review decision', () => {
  let fixture: ComponentFixture<ReviewQuote>;
  let api: FakeQuoteApi;
  let emitted: { reviewed: Quote[]; refused: string[][] };

  beforeEach(async () => {
    api = new FakeQuoteApi();
    TestBed.configureTestingModule({ providers: [{ provide: QuoteApi, useValue: api }] });
    TestBed.inject(AgentName).set('Ana Garcia');
    fixture = TestBed.createComponent(ReviewQuote);
    fixture.componentRef.setInput('quoteReference', 'Q-000001');
    emitted = { reviewed: [], refused: [] };
    fixture.componentInstance.reviewed.subscribe((quote) => emitted.reviewed.push(quote));
    fixture.componentInstance.refused.subscribe((messages) => emitted.refused.push(messages));
    await fixture.whenStable();
  });

  afterEach(() => TestBed.inject(AgentName).clear());

  function root(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  async function click(testId: string): Promise<void> {
    root().querySelector<HTMLButtonElement>(`[data-testid="${testId}"]`)!.click();
    await fixture.whenStable();
  }

  it('008:US2-AS2 Approve sends the header name and emits the reviewed quote', async () => {
    await click('approve');

    expect(api.reviews).toEqual([
      {
        reference: 'Q-000001',
        request: { decision: 'APPROVE', reviewerName: 'Ana Garcia', reason: null },
      },
    ]);
    expect(emitted.reviewed).toEqual([reviewed]);
  });

  it('008:FR-003 without a name in the header nothing is sent', async () => {
    TestBed.inject(AgentName).clear();

    await click('approve');

    expect(api.reviews).toEqual([]);
    expect(root().textContent).toContain(clientErrorMessage('AGENT_NAME_REQUIRED'));
  });

  it('008:FR-005 008:US2-AS4 a 409 refusal is emitted with the server message', async () => {
    api.reviewResult = throwError(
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

    await click('approve');

    expect(emitted.refused).toEqual([['Quote Q-000001 has already been reviewed.']]);
  });

  it('008:FR-005 a review that gets no readable answer shows QUOTE_REVIEW_FAILED', async () => {
    api.reviewResult = throwError(() => new HttpErrorResponse({ status: 0 }));
    await click('decline');

    await click('confirm-decline');

    expect(root().querySelector('[data-testid="review-errors"]')?.textContent?.trim()).toBe(
      clientErrorMessage('QUOTE_REVIEW_FAILED'),
    );
    expect(emitted.refused).toEqual([]);
  });
});
