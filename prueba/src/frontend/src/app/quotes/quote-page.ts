import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { CreateQuoteRequest, Quote, QuoteOptions } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { toFormErrors } from '../core/api/problem-details';
import { displayBusinessDate } from '../core/business-date';
import { APP_FEATURES } from '../core/features';
import { QuoteApi } from './quote-api';
import { QuoteForm } from './quote-form';
import { QuoteResult } from './quote-result';

/**
 * Price a quote: load the options, submit the form, show the result (US1). A rejected
 * request shows each problem on its field and form-level problems above it (US2). With the case
 * view on, a priced quote opens its case instead (011:US2-AS1, 011:FR-006).
 */
@Component({
  selector: 'app-quote-page',
  imports: [QuoteForm, QuoteResult],
  template: `
    <div class="page-heading">
      <h1>New quote</h1>
      @if (options(); as quoteOptions) {
        <p class="today" data-testid="today">
          Today
          <time [attr.datetime]="quoteOptions.today">{{ display(quoteOptions.today) }}</time>
        </p>
      }
    </div>
    @if (formErrors().length > 0) {
      <div class="form-errors" role="alert">
        @for (message of formErrors(); track $index) {
          <p>{{ message }}</p>
        }
      </div>
    }
    @if (options(); as quoteOptions) {
      <app-quote-form
        [options]="quoteOptions"
        [busy]="busy()"
        [serverErrors]="fieldErrors()"
        (submitted)="create($event)"
      />
    } @else if (formErrors().length === 0) {
      <p>Loading…</p>
    }
    @if (quote(); as created) {
      @if (options(); as quoteOptions) {
        <app-quote-result [quote]="created" [options]="quoteOptions" />
      }
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 1.5rem;
    }

    .page-heading {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      align-items: baseline;
      gap: 0.5rem 1rem;
    }

    h1 {
      margin: 0;
      font: var(--mat-sys-title-large);
      font-weight: 600;
    }

    .today {
      margin: 0;
      color: var(--mat-sys-on-surface-variant);
    }

    .form-errors {
      color: var(--mat-sys-error);
      margin: 1rem 0;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class QuotePage {
  private readonly api = inject(QuoteApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly caseView = inject(APP_FEATURES).caseView;

  protected readonly options = signal<QuoteOptions | null>(null);
  protected readonly quote = signal<Quote | null>(null);
  protected readonly fieldErrors = signal<Record<string, string>>({});
  protected readonly formErrors = signal<string[]>([]);
  protected readonly busy = signal(false);
  protected readonly display = displayBusinessDate;

  constructor() {
    this.loadOptions(() => this.formErrors.set([clientErrorMessage('QUOTE_OPTIONS_UNAVAILABLE')]));
  }

  /**
   * Reads today, the date window and the rates from the API. Called on start and after each
   * quote, so a page left open past midnight in the business time zone moves on (FR-006).
   */
  private loadOptions(onError: () => void): void {
    this.api
      .getOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (options) => this.options.set(options), error: onError });
  }

  protected create(request: CreateQuoteRequest): void {
    this.busy.set(true);
    this.fieldErrors.set({});
    this.formErrors.set([]);
    this.quote.set(null);
    this.api
      .createQuote(request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (quote) => {
          if (this.caseView) {
            void this.router.navigate(['/cases', quote.reference]);
            return;
          }
          this.quote.set(quote);
          this.busy.set(false);
          // A failed refresh keeps the options already shown; the quote just made stays valid.
          this.loadOptions(() => undefined);
        },
        error: (error: unknown) => {
          const { fieldErrors, formErrors } = toFormErrors(error);
          this.fieldErrors.set(fieldErrors);
          this.formErrors.set(formErrors);
          this.busy.set(false);
        },
      });
  }
}
