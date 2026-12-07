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
import { QuoteOptions } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { toFormErrors } from '../core/api/problem-details';
import { displayBusinessDate } from '../core/business-date';
import { PolicyTimeline } from '../policies/policy-timeline';
import { QuoteApi } from '../quotes/quote-api';
import { QuoteResult } from '../quotes/quote-result';
import { CaseApi, CaseData } from './case-api';
import { CaseActivity } from './case-activity';
import { CaseProgress } from './case-progress';
import { caseActivity, caseSteps } from './case-state';

/**
 * One case: a quote and, once issued, its policy (011:FR-001). It shows where the case stands,
 * the policy and its history, the quote as priced, and what happened. The server's data decides
 * every state; the page only shows it (research R-1).
 */
@Component({
  selector: 'app-case-page',
  imports: [CaseActivity, CaseProgress, MatButtonModule, PolicyTimeline, QuoteResult, RouterLink],
  template: `
    @if (errors().length > 0) {
      <div class="errors" role="alert" data-testid="case-errors">
        @for (message of errors(); track $index) {
          <p>{{ message }}</p>
        }
      </div>
      <a mat-stroked-button routerLink="/">New quote</a>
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

      <div class="body">
        <div class="main">
          @if (found.policy; as policy) {
            <app-policy-timeline [policy]="policy" />
          }
          @if (options(); as quoteOptions) {
            <app-quote-result
              [quote]="found.quoteToIssue.quote"
              [options]="quoteOptions"
              [issuable]="false"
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
  /** The case's quote reference, from the route `cases/:reference`. */
  readonly reference = input.required<string>();

  private readonly cases = inject(CaseApi);
  private readonly quotes = inject(QuoteApi);
  private readonly destroyRef = inject(DestroyRef);
  private loading?: Subscription;

  protected readonly data = signal<CaseData | null>(null);
  protected readonly options = signal<QuoteOptions | null>(null);
  protected readonly errors = signal<string[]>([]);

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

  /** Loads the case; a refusal (not found) shows the server's message, never a blank page. */
  protected load(reference: string): void {
    this.loading?.unsubscribe();
    this.errors.set([]);
    this.loading = this.cases
      .loadCase(reference)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (found) => this.data.set(found),
        error: (error: unknown) => {
          const { fieldErrors, formErrors } = toFormErrors(error, 'CASE_LOAD_FAILED');
          this.data.set(null);
          this.errors.set([...Object.values(fieldErrors), ...formErrors]);
        },
      });
  }
}
