import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { CreateQuoteRequest, QuoteOptions } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { toFormErrors } from '../core/api/problem-details';
import { displayBusinessDate } from '../core/business-date';
import { QuoteApi } from './quote-api';
import { QuoteForm } from './quote-form';

/**
 * Price a quote: load the options and submit the form (US1); a priced quote opens its case
 * (011:US2-AS1, 011:FR-006). A rejected request shows each problem on its field and form-level
 * problems above it (US2).
 */
@Component({
  selector: 'app-quote-page',
  imports: [QuoteForm],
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

  protected readonly options = signal<QuoteOptions | null>(null);
  protected readonly fieldErrors = signal<Record<string, string>>({});
  protected readonly formErrors = signal<string[]>([]);
  protected readonly busy = signal(false);
  protected readonly display = displayBusinessDate;

  constructor() {
    this.api
      .getOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (options) => this.options.set(options),
        error: () => this.formErrors.set([clientErrorMessage('QUOTE_OPTIONS_UNAVAILABLE')]),
      });
  }

  protected create(request: CreateQuoteRequest): void {
    this.busy.set(true);
    this.fieldErrors.set({});
    this.formErrors.set([]);
    this.api
      .createQuote(request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (quote) => void this.router.navigate(['/cases', quote.reference]),
        error: (error: unknown) => {
          const { fieldErrors, formErrors } = toFormErrors(error);
          this.fieldErrors.set(fieldErrors);
          this.formErrors.set(formErrors);
          this.busy.set(false);
        },
      });
  }
}
