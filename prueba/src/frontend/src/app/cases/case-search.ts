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
import { QuoteSearchItem, QuoteSearchPage } from '../core/api/api-models';
import { toFormErrors } from '../core/api/problem-details';
import { CaseApi } from './case-api';
import { CaseSearchBox } from './case-search-box';
import { NO_CASE_MATCHES } from './case-search-rule';

/** Where a case stands, in a word or two, from its quote's issue status and review. */
function standing(item: QuoteSearchItem): string {
  switch (item.issueStatus) {
    case 'ISSUED':
      return 'Issued';
    case 'EXPIRED':
      return 'Expired';
    default:
      if (item.reviewDecision === 'DECLINED') {
        return 'Declined';
      }
      return item.reviewNeeded && item.reviewDecision === null ? 'Needs review' : 'Ready to issue';
  }
}

/**
 * The cases matching a search (011:US3-AS2), at `cases?q=&page=`: one row per case, newest first,
 * in pages, each opening its case. The search box above keeps the text (US3-AS3). With no text it
 * is the Cases page of the header menu: every case (011:FR-008).
 */
@Component({
  selector: 'app-case-search',
  imports: [CaseSearchBox, MatButtonModule, RouterLink],
  template: `
    <h1>{{ text().trim() === '' ? 'Cases' : 'Find a case' }}</h1>
    <app-case-search-box [query]="text()" />

    @if (errors().length > 0) {
      <div class="errors" role="alert">
        @for (message of errors(); track $index) {
          <p>{{ message }}</p>
        }
      </div>
    }

    @if (found(); as result) {
      @if (result.items.length === 0) {
        <p data-testid="no-match">{{ noMatch }}</p>
      } @else {
        <ol class="results">
          @for (row of rows(); track row.reference) {
            <li>
              <a [routerLink]="['/cases', row.reference]">
                <span class="business">{{ row.businessName }}</span>
                <span class="refs mono">{{ row.refs }}</span>
                <span [class]="'stands ' + row.tone">{{ row.stands }}</span>
              </a>
            </li>
          }
        </ol>
        @if (result.totalPages > 1) {
          <nav class="pages" aria-label="Result pages">
            @if (result.page > 1) {
              <a
                mat-stroked-button
                data-testid="previous"
                routerLink="/cases"
                [queryParams]="{ q: text(), page: result.page - 1 }"
                >Previous</a
              >
            }
            <span data-testid="page-of">Page {{ result.page }} of {{ result.totalPages }}</span>
            @if (result.page < result.totalPages) {
              <a
                mat-stroked-button
                data-testid="next"
                routerLink="/cases"
                [queryParams]="{ q: text(), page: result.page + 1 }"
                >Next</a
              >
            }
          </nav>
        }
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

    p {
      margin: 0;
    }

    .errors {
      color: var(--mat-sys-error);
    }

    .results {
      margin: 0;
      padding: 0;
      list-style: none;
      display: flex;
      flex-direction: column;
      gap: 0.5rem;
    }

    .results a {
      display: grid;
      grid-template-columns: minmax(0, 1fr) auto;
      gap: 0.25rem 1rem;
      padding: 0.75rem 1rem;
      background: #ffffff;
      border: 1px solid var(--mat-sys-outline-variant);
      border-radius: 12px;
      color: inherit;
      text-decoration: none;
    }

    .results a:hover,
    .results a:focus-visible {
      border-color: var(--mat-sys-primary);
    }

    .business {
      font-weight: 600;
      overflow-wrap: anywhere;
    }

    .refs {
      grid-column: 1;
      color: var(--mat-sys-on-surface-variant);
    }

    .stands {
      grid-column: 2;
      grid-row: 1 / span 2;
      align-self: center;
      padding: 0.125rem 0.625rem;
      border-radius: 999px;
      font: var(--mat-sys-label-medium);
      background: var(--mat-sys-surface-container-high);
    }

    .stands.attention {
      background: #fdf0dc;
      color: #b45309;
    }

    .stands.stopped {
      background: var(--mat-sys-error-container);
      color: var(--mat-sys-on-error-container);
    }

    .mono {
      font-family: 'IBM Plex Mono', monospace;
    }

    .pages {
      display: flex;
      align-items: center;
      gap: 0.75rem;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CaseSearch {
  /** The search text, from `?q=`. */
  readonly q = input<string | undefined>('');
  /** The page, from `?page=`; anything but a whole number from 1 is page 1. */
  readonly page = input<string | undefined>(undefined);

  private readonly cases = inject(CaseApi);
  private readonly destroyRef = inject(DestroyRef);
  private searching?: Subscription;

  protected readonly noMatch = NO_CASE_MATCHES;
  protected readonly found = signal<QuoteSearchPage | null>(null);
  protected readonly errors = signal<string[]>([]);

  protected readonly rows = computed(() =>
    (this.found()?.items ?? []).map((item) => {
      const stands = standing(item);
      return {
        reference: item.reference,
        businessName: item.businessName,
        refs: item.policyNumber ? `${item.reference} · ${item.policyNumber}` : item.reference,
        stands,
        tone:
          stands === 'Needs review'
            ? 'attention'
            : stands === 'Declined' || stands === 'Expired'
              ? 'stopped'
              : '',
      };
    }),
  );

  /** The search text; absent from the address means empty. */
  protected readonly text = computed(() => this.q() ?? '');

  private readonly pageNumber = computed(() => {
    const text = this.page()?.trim() ?? '';
    return /^[1-9]\d*$/.test(text) ? Number(text) : 1;
  });

  constructor() {
    effect(() => {
      const q = this.text();
      const page = this.pageNumber();
      untracked(() => this.search(q, page));
    });
  }

  private search(q: string, page: number): void {
    this.searching?.unsubscribe();
    this.errors.set([]);
    this.found.set(null);
    this.searching = this.cases
      .searchQuotes(q, page)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (result) => this.found.set(result),
        error: (error: unknown) => {
          const { fieldErrors, formErrors } = toFormErrors(error, 'CASE_SEARCH_FAILED');
          this.errors.set([...Object.values(fieldErrors), ...formErrors]);
        },
      });
  }
}
