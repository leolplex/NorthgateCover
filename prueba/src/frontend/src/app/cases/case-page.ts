import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { Policy, Quote, QuoteOptions } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { toFormErrors } from '../core/api/problem-details';
import { displayBusinessDate } from '../core/business-date';
import { formatAmount } from '../core/money';
import { IssuePolicy } from '../policies/issue-policy';
import { PolicyTimeline } from '../policies/policy-timeline';
import { QuoteApi } from '../quotes/quote-api';
import { QuoteResult } from '../quotes/quote-result';
import { ReviewQuote } from '../quotes/review-quote';
import { CaseApi, CaseData } from './case-api';
import { CaseActivity } from './case-activity';
import { CaseCancel } from './case-cancel';
import { CaseEndorse } from './case-endorse';
import { CaseSearchBox } from './case-search-box';
import { CaseProgress } from './case-progress';
import { caseActivity, caseSteps, nextAction } from './case-state';

/**
 * One case: a quote and, once issued, its policy (011:FR-001). It shows where the case stands,
 * the policy and its history, the quote as priced, and what happened. The server's data decides
 * every state; the page only shows it (research R-1).
 */
@Component({
  selector: 'app-case-page',
  imports: [
    CaseActivity,
    CaseCancel,
    CaseEndorse,
    CaseProgress,
    CaseSearchBox,
    IssuePolicy,
    MatButtonModule,
    PolicyTimeline,
    QuoteResult,
    ReviewQuote,
    RouterLink,
  ],
  template: `
    @if (errors().length > 0) {
      <div class="errors" role="alert" data-testid="case-errors">
        @for (message of errors(); track $index) {
          <p>{{ message }}</p>
        }
      </div>
      <div class="not-found">
        <app-case-search-box />
        <a mat-stroked-button routerLink="/">New quote</a>
      </div>
    }
    @if (data(); as found) {
      <header class="case-head">
        <h1 data-testid="case-business">{{ found.quoteToIssue.quote.businessName }}</h1>
        <span class="meta">{{ typeName() }} · case opened {{ openedOn() }}</span>
      </header>

      <app-case-progress [steps]="steps()" />

      @if (stopped(); as step) {
        <div class="stopped" data-testid="case-stopped">
          <p>{{ step.note }}</p>
          <a mat-flat-button routerLink="/">New quote</a>
        </div>
      }

      @if (notice().length > 0) {
        <div class="notice" role="alert" data-testid="case-notice">
          @for (message of notice(); track $index) {
            <p>{{ message }}</p>
          }
        </div>
      }

      <div class="body">
        <div class="main">
          @if (reviewWhy(); as why) {
            <p class="review-why" role="status" data-testid="review-why">{{ why }}</p>
          }
          @if (found.policy; as policy) {
            @if (action() === 'change' && options(); as quoteOptions) {
              @switch (changing()) {
                @case ('endorse') {
                  <app-case-endorse
                    [policy]="policy"
                    [today]="quoteOptions.today"
                    (endorsed)="applyChange($event)"
                    (refused)="load(found.quoteToIssue.quote.reference, $event)"
                    (closed)="changing.set(null)"
                  />
                }
                @case ('cancel') {
                  <app-case-cancel
                    [policy]="policy"
                    [today]="quoteOptions.today"
                    (cancelled)="applyChange($event)"
                    (refused)="load(found.quoteToIssue.quote.reference, $event)"
                    (closed)="changing.set(null)"
                  />
                }
                @default {
                  <div class="changes">
                    <button
                      mat-flat-button
                      type="button"
                      data-testid="start-endorse"
                      (click)="changing.set('endorse')"
                    >
                      Endorse
                    </button>
                    <button
                      mat-stroked-button
                      type="button"
                      class="danger"
                      data-testid="start-cancel"
                      (click)="changing.set('cancel')"
                    >
                      Cancel policy
                    </button>
                  </div>
                }
              }
            }
            <app-policy-timeline [policy]="policy" />
          }
          @if (options(); as quoteOptions) {
            <app-quote-result
              [quote]="found.quoteToIssue.quote"
              [options]="quoteOptions"
              [issuable]="false"
            />
          }
          @if (action() === 'issue') {
            <app-issue-policy
              [quoteReference]="found.quoteToIssue.quote.reference"
              (issued)="applyIssue($event)"
            />
          }
          @if (action() === 'review') {
            <app-review-quote
              [quoteReference]="found.quoteToIssue.quote.reference"
              (reviewed)="applyReview($event)"
              (refused)="load(found.quoteToIssue.quote.reference, $event)"
            />
          }
        </div>
        <aside>
          <app-case-activity [entries]="activity()" />
        </aside>
      </div>
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 1.25rem;
    }

    .case-head {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      align-items: baseline;
      gap: 0.5rem;
    }

    h1 {
      margin: 0;
      font: var(--mat-sys-headline-small);
      font-weight: 600;
      overflow-wrap: anywhere;
    }

    .meta {
      color: var(--mat-sys-on-surface-variant);
    }

    .errors {
      color: var(--mat-sys-error);
    }

    .errors p {
      margin: 0;
    }

    .notice {
      color: var(--mat-sys-error);
    }

    .notice p {
      margin: 0;
    }

    /* Information, not an error (011:FR-004). */
    .review-why {
      margin: 0;
      padding: 0.75rem 1rem;
      border-radius: 8px;
      background: var(--mat-sys-tertiary-container);
      color: var(--mat-sys-on-tertiary-container);
    }

    .not-found {
      display: flex;
      flex-direction: column;
      align-items: flex-start;
      gap: 0.75rem;
      max-width: 32rem;
    }

    .not-found app-case-search-box {
      align-self: stretch;
    }

    .changes {
      display: flex;
      flex-wrap: wrap;
      gap: 0.75rem;
    }

    .stopped {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 0.75rem 1.5rem;
      padding: 1rem 1.25rem;
      background: #ffffff;
      border: 1px solid var(--mat-sys-outline-variant);
      border-radius: 12px;
    }

    .stopped p {
      margin: 0;
    }

    .body {
      display: flex;
      flex-wrap: wrap;
      gap: 1.25rem;
      align-items: flex-start;
    }

    .main {
      flex: 999 1 35rem;
      min-width: 0;
      display: flex;
      flex-direction: column;
      gap: 1.25rem;
    }

    aside {
      flex: 1 1 18rem;
      min-width: 0;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CasePage {
  /** The case's quote reference or policy number, from the route `cases/:reference`. */
  readonly reference = input.required<string>();

  private readonly cases = inject(CaseApi);
  private readonly quotes = inject(QuoteApi);
  private readonly destroyRef = inject(DestroyRef);
  private loading?: Subscription;

  protected readonly data = signal<CaseData | null>(null);
  protected readonly options = signal<QuoteOptions | null>(null);
  protected readonly errors = signal<string[]>([]);
  /** A refused action's messages, shown over the reloaded case. */
  protected readonly notice = signal<string[]>([]);
  /** The change form open on the case, if any (011:FR-003). */
  protected readonly changing = signal<'endorse' | 'cancel' | null>(null);

  protected readonly steps = computed(() => {
    const found = this.data();
    return found ? caseSteps(found) : [];
  });
  protected readonly activity = computed(() => {
    const found = this.data();
    return found ? caseActivity(found) : [];
  });
  /** The step the case stopped at, if it cannot go on (011:US1-AS4). */
  protected readonly stopped = computed(
    () => this.steps().find((step) => step.state === 'stopped') ?? null,
  );
  /** The action the case offers now (011:FR-003). */
  protected readonly action = computed(() => nextAction(this.steps()));
  /** Why the quote needs review, shown before the quote while Review is current (011:FR-004). */
  protected readonly reviewWhy = computed(() => {
    const quote = this.data()?.quoteToIssue.quote;
    if (this.action() !== 'review' || !quote) {
      return null;
    }
    const threshold = formatAmount(quote.review.threshold ?? 0);
    return `Needs review: the insured value ${formatAmount(quote.insuredValue)} is ${threshold} or more.`;
  });
  protected readonly typeName = computed(() => {
    const quote = this.data()?.quoteToIssue.quote;
    const type = this.options()?.businessTypes.find((t) => t.code === quote?.businessType);
    return type?.name ?? quote?.businessType ?? '';
  });
  protected readonly openedOn = computed(() => {
    const quote = this.data()?.quoteToIssue.quote;
    return quote ? displayBusinessDate(quote.createdOn) : '';
  });

  constructor() {
    // Type names and rates for the quote document, as on the New quote page.
    this.quotes
      .getOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (options) => this.options.set(options),
        error: () => this.errors.set([clientErrorMessage('QUOTE_OPTIONS_UNAVAILABLE')]),
      });

    effect(() => {
      const reference = this.reference();
      untracked(() => this.load(reference));
    });
  }

  /**
   * The review was saved: show the returned quote at once, then load the case again for the
   * server's state (011:FR-006).
   */
  protected applyReview(quote: Quote): void {
    const found = this.data();
    if (found !== null) {
      this.data.set({ ...found, quoteToIssue: { ...found.quoteToIssue, quote } });
    }
    this.load(quote.reference);
  }

  /**
   * The policy was issued: the case shows it at once, Policy done and Changes current, in place
   * of the issue action, then loads again for the server's state (011:US2-AS3).
   */
  protected applyIssue(policy: Policy): void {
    const found = this.data();
    if (found !== null) {
      this.data.set({
        quoteToIssue: {
          ...found.quoteToIssue,
          status: 'ISSUED',
          policyNumber: policy.policyNumber,
          blockedBy: null,
        },
        policy,
      });
    }
    this.load(policy.quoteReference);
  }

  /**
   * The policy was endorsed or cancelled: the case shows it at once, then loads again for the
   * server's state and the new history entry (011:US2-AS4).
   */
  protected applyChange(policy: Policy): void {
    const found = this.data();
    if (found !== null) {
      this.data.set({ ...found, policy });
    }
    this.load(policy.quoteReference);
  }

  /**
   * Loads the case and closes any change form; a refusal (not found) shows the server's message,
   * never a blank page.
   * `notice` is an action's refusal to keep showing over the reloaded case (011:EC-003).
   */
  protected load(reference: string, notice: string[] = []): void {
    this.loading?.unsubscribe();
    this.errors.set([]);
    this.notice.set([]);
    this.changing.set(null);
    this.loading = this.cases
      .loadCase(reference)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (found) => {
          this.data.set(found);
          this.notice.set(notice);
        },
        error: (error: unknown) => {
          const { fieldErrors, formErrors } = toFormErrors(error, 'CASE_LOAD_FAILED');
          const messages = [...notice, ...Object.values(fieldErrors), ...formErrors];
          if (this.data()?.quoteToIssue.quote.reference === reference) {
            // Reloading after an action: keep the case as last shown, with the message.
            this.notice.set(messages);
            return;
          }
          this.data.set(null);
          this.errors.set(messages);
        },
      });
  }
}
