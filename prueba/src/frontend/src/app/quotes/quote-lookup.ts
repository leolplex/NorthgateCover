import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Policy, Quote, QuoteOptions, QuoteToIssue } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { toFormErrors } from '../core/api/problem-details';
import { PolicyApi } from '../policies/policy-api';
import { QuoteApi } from './quote-api';
import { QuoteResult } from './quote-result';
import { ReviewQuote } from './review-quote';

/**
 * Find a quote by its reference (003 US3, FR-015): the quote as priced, its status, why it
 * cannot be issued if it cannot, and the Issue policy action when it can. The server decides
 * the status and blockedBy; the page only shows them.
 */
@Component({
  selector: 'app-quote-lookup',
  imports: [QuoteResult, ReviewQuote],
  template: `
    <h1>Find quote</h1>
    <form class="lookup" (submit)="find($event)" novalidate>
      <label for="quote-reference">Quote reference</label>
      <input
        id="quote-reference"
        name="reference"
        type="text"
        autocomplete="off"
        placeholder="Q-000001"
        [value]="reference()"
        (input)="reference.set($any($event.target).value)"
        [attr.aria-invalid]="errors().length > 0 ? 'true' : null"
      />
      <button type="submit" [disabled]="busy()">Find</button>
    </form>
    @if (optionsError(); as message) {
      <p class="errors" role="alert">{{ message }}</p>
    }
    @if (errors().length > 0) {
      <div class="errors" role="alert">
        @for (message of errors(); track $index) {
          <p>{{ message }}</p>
        }
      </div>
    }
    @if (found(); as lookup) {
      <p class="status" data-testid="quote-status">{{ statusText() }}</p>
      @if (lookup.blockedBy && lookup.status !== 'ISSUED') {
        <p class="blocked" data-testid="blocked-by">{{ lookup.blockedBy.message }}</p>
      }
      @if (options(); as quoteOptions) {
        <app-quote-result
          [quote]="lookup.quote"
          [options]="quoteOptions"
          [issuable]="lookup.status === 'VALID' && lookup.blockedBy === null"
          (issued)="markIssued($event)"
        />
      }
      <!-- The decision comes after the quote being decided (011:FR-004). -->
      @if (reviewable()) {
        <app-review-quote
          [quoteReference]="lookup.quote.reference"
          (reviewed)="applyReview($event)"
          (refused)="refresh(lookup.quote.reference, $event)"
        />
      }
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 1rem;
    }

    h1 {
      margin: 0;
      font: var(--mat-sys-title-large);
      font-weight: 600;
    }

    .lookup {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 0.5rem 0.75rem;
    }

    input {
      width: 12rem;
      padding: 0.5rem 0.75rem;
      border: 1px solid var(--mat-sys-outline);
      border-radius: 6px;
      font: inherit;
      font-family: 'IBM Plex Mono', monospace;
    }

    button {
      padding: 0.5rem 1.25rem;
      border: none;
      border-radius: 6px;
      background: #111827;
      color: #f9fafb;
      font: inherit;
      font-weight: 600;
      cursor: pointer;
    }

    .errors,
    .blocked {
      color: var(--mat-sys-error);
    }

    .errors p,
    .status,
    .blocked {
      margin: 0;
    }

    .status {
      font-weight: 600;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class QuoteLookup {
  private readonly policies = inject(PolicyApi);
  private readonly quotes = inject(QuoteApi);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly reference = signal('');
  protected readonly found = signal<QuoteToIssue | null>(null);
  protected readonly options = signal<QuoteOptions | null>(null);
  /** Lookup errors; cleared by each new search. */
  protected readonly errors = signal<string[]>([]);
  /** The options could not be loaded: the quote document cannot be shown until a reload. */
  protected readonly optionsError = signal<string | null>(null);
  protected readonly busy = signal(false);

  protected readonly statusText = computed(() => {
    const lookup = this.found();
    switch (lookup?.status) {
      case 'ISSUED':
        return `Issued as policy ${lookup.policyNumber}`;
      case 'EXPIRED':
        return 'Expired';
      case 'VALID':
        return 'Valid';
      default:
        return '';
    }
  });

  /** A valid quote that needs review and has none can be approved or declined here (008). */
  protected readonly reviewable = computed(() => {
    const lookup = this.found();
    return (
      lookup?.status === 'VALID' &&
      lookup.quote.review.needed &&
      lookup.quote.review.decision === null
    );
  });

  constructor() {
    // The quote document shows type names and rates from the options, as on the New quote page.
    this.quotes
      .getOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (options) => this.options.set(options),
        error: () => this.optionsError.set(clientErrorMessage('QUOTE_OPTIONS_UNAVAILABLE')),
      });
  }

  /** The quote was just issued here: show it as Issued without another lookup. */
  protected markIssued(policy: Policy): void {
    const lookup = this.found();
    if (lookup !== null) {
      this.found.set({
        ...lookup,
        status: 'ISSUED',
        policyNumber: policy.policyNumber,
        blockedBy: null,
      });
    }
  }

  protected find(event: Event): void {
    event.preventDefault();
    const reference = this.reference().trim();
    this.found.set(null);
    if (reference.length === 0) {
      this.errors.set([clientErrorMessage('QUOTE_REFERENCE_REQUIRED')]);
      return;
    }
    this.refresh(reference);
  }

  /**
   * The review was saved: show the returned quote at once, so the actions go even if the
   * lookup that follows fails, then look it up again for the server's status and blockedBy.
   */
  protected applyReview(quote: Quote): void {
    const lookup = this.found();
    if (lookup !== null) {
      this.found.set({ ...lookup, quote });
    }
    this.refresh(quote.reference);
  }

  /**
   * Looks the quote up again, after a review or a refused one, so its status, review and
   * blockedBy are the server's; `notice` is the refusal to keep showing (008 T007).
   */
  protected refresh(reference: string, notice: string[] = []): void {
    this.errors.set([]);
    this.busy.set(true);
    this.policies
      .getQuoteToIssue(reference)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (lookup) => {
          this.found.set(lookup);
          this.errors.set(notice);
          this.busy.set(false);
        },
        error: (error: unknown) => {
          const { fieldErrors, formErrors } = toFormErrors(error, 'QUOTE_LOOKUP_FAILED');
          this.errors.set([...notice, ...Object.values(fieldErrors), ...formErrors]);
          this.busy.set(false);
        },
      });
  }
}
