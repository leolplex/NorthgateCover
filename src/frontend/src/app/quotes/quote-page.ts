import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CreateQuoteRequest, Quote, QuoteOptions } from '../core/api/api-models';
import { QuoteApi } from './quote-api';
import { QuoteForm } from './quote-form';
import { QuoteResult } from './quote-result';

/** Price a quote: load the options, submit the form, show the result (US1). */
@Component({
  selector: 'app-quote-page',
  imports: [QuoteForm, QuoteResult],
  template: `
    <h1>New quote</h1>
    @if (options(); as quoteOptions) {
      <app-quote-form [options]="quoteOptions" [busy]="busy()" (submitted)="create($event)" />
    } @else if (!formError()) {
      <p>Loading…</p>
    }
    @if (formError(); as message) {
      <div class="form-error" role="alert">{{ message }}</div>
    }
    @if (quote(); as created) {
      <app-quote-result [quote]="created" />
    }
  `,
  styles: `
    .form-error {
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
  protected readonly formError = signal<string | null>(null);
  protected readonly busy = signal(false);

  constructor() {
    this.api
      .getOptions()
      .pipe(takeUntilDestroyed())
      .subscribe({
        next: (options) => this.options.set(options),
        error: () => this.formError.set('The quote form could not be loaded. Try again later.'),
      });
  }

  protected create(request: CreateQuoteRequest): void {
    this.busy.set(true);
    this.formError.set(null);
    this.quote.set(null);
    this.api
      .createQuote(request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (quote) => {
          this.quote.set(quote);
          this.busy.set(false);
        },
        error: () => {
          this.formError.set('The quote could not be created. Check the values and try again.');
          this.busy.set(false);
        },
      });
  }
}
