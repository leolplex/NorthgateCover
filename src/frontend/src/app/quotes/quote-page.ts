import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CreateQuoteRequest, Quote, QuoteOptions } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { toFormErrors } from '../core/api/problem-details';
import { QuoteApi } from './quote-api';
import { QuoteForm } from './quote-form';
import { QuoteResult } from './quote-result';

/**
 * Price a quote: load the options, submit the form, show the result (US1). A rejected
 * request shows each problem on its field and form-level problems above it (US2).
 */
@Component({
  selector: 'app-quote-page',
  imports: [QuoteForm, QuoteResult],
  template: `
    <h1>New quote</h1>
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
      <app-quote-result [quote]="created" />
    }
  `,
  styles: `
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

  protected readonly options = signal<QuoteOptions | null>(null);
  protected readonly quote = signal<Quote | null>(null);
  protected readonly fieldErrors = signal<Record<string, string>>({});
  protected readonly formErrors = signal<string[]>([]);
  protected readonly busy = signal(false);

  constructor() {
    this.api
      .getOptions()
      .pipe(takeUntilDestroyed())
      .subscribe({
        next: (options) => this.options.set(options),
        error: () => this.formErrors.set([clientErrorMessage('QUOTE_OPTIONS_UNAVAILABLE')]),
      });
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
          this.quote.set(quote);
          this.busy.set(false);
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
