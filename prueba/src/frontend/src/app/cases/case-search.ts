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
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Router, RouterLink } from '@angular/router';
import { Observable, Subscription, map } from 'rxjs';
import {
  PolicySearchPage,
  PolicyStatus,
  QuoteSearchItem,
  QuoteSearchPage,
} from '../core/api/api-models';
import { PolicyApi } from '../policies/policy-api';
import { toFormErrors } from '../core/api/problem-details';
import { CaseApi } from './case-api';
import { CaseSearchBox } from './case-search-box';
import { NO_CASE_MATCHES } from './case-search-rule';

/** One row of the list: a case, found through its quote or its policy. */
interface CaseRow {
  /** The Q- or P- number its link opens. */
  readonly reference: string;
  readonly businessName: string;
  readonly refs: string;
  readonly stands: string;
  readonly tone: '' | 'attention' | 'stopped';
}

interface CaseListing {
  readonly rows: CaseRow[];
  readonly page: number;
  readonly totalPages: number;
}

/** The choices of the status filter: every case, or the policies of one status (011:FR-015). */
const STATUS_CHOICES: readonly { value: PolicyStatus | ''; label: string }[] = [
  { value: '', label: 'All cases' },
  { value: 'ACTIVE', label: 'Active policies' },
  { value: 'CANCELLED', label: 'Cancelled policies' },
  { value: 'EXPIRED', label: 'Expired policies' },
];

const POLICY_STANDING: Record<PolicyStatus, string> = {
  ACTIVE: 'Active',
  CANCELLED: 'Cancelled',
  EXPIRED: 'Expired',
};

function quoteRow(item: QuoteSearchItem): CaseRow {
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
}

function quoteListing(found: QuoteSearchPage): CaseListing {
  return { rows: found.items.map(quoteRow), page: found.page, totalPages: found.totalPages };
}

function policyListing(found: PolicySearchPage): CaseListing {
  return {
    rows: found.items.map((policy) => ({
      reference: policy.policyNumber,
      businessName: policy.businessName,
      refs: policy.policyNumber,
      stands: POLICY_STANDING[policy.status],
      tone: policy.status === 'ACTIVE' ? '' : 'stopped',
    })),
    page: found.page,
    totalPages: found.totalPages,
  };
}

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
 * is the Cases page of the header menu: every case (011:FR-008). A status narrows it to the
 * policies in that status, through the policy search (007, 011:FR-015).
 */
@Component({
  selector: 'app-case-search',
  imports: [CaseSearchBox, MatButtonModule, MatFormFieldModule, MatInputModule, RouterLink],
  template: `
    <h1>{{ text().trim() === '' ? 'Cases' : 'Find a case' }}</h1>
    <app-case-search-box [query]="text()" />
    <mat-form-field appearance="outline" class="status">
      <mat-label>Status</mat-label>
      <select matNativeControl name="status" (change)="chooseStatus($any($event.target).value)">
        @for (choice of statusChoices; track choice.value) {
          <option [value]="choice.value" [selected]="choice.value === statusFilter()">
            {{ choice.label }}
          </option>
        }
      </select>
    </mat-form-field>

    @if (errors().length > 0) {
      <div class="errors" role="alert">
        @for (message of errors(); track $index) {
          <p>{{ message }}</p>
        }
      </div>
    }

    @if (found(); as result) {
      @if (result.rows.length === 0) {
        <p data-testid="no-match">{{ noMatch }}</p>
      } @else {
        <ol class="results">
          @for (row of result.rows; track row.reference) {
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
                [queryParams]="{ q: text(), page: result.page - 1, status: statusParam() }"
                >Previous</a
              >
            }
            <span data-testid="page-of">Page {{ result.page }} of {{ result.totalPages }}</span>
            @if (result.page < result.totalPages) {
              <a
                mat-stroked-button
                data-testid="next"
                routerLink="/cases"
                [queryParams]="{ q: text(), page: result.page + 1, status: statusParam() }"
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

    .status {
      max-width: 16rem;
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
  /** The policy status to list, from `?status=`; anything else lists every case. */
  readonly status = input<string | undefined>(undefined);

  private readonly cases = inject(CaseApi);
  private readonly policies = inject(PolicyApi);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private searching?: Subscription;

  protected readonly noMatch = NO_CASE_MATCHES;
  protected readonly statusChoices = STATUS_CHOICES;
  protected readonly found = signal<CaseListing | null>(null);
  protected readonly errors = signal<string[]>([]);

  /** The search text; absent from the address means empty. */
  protected readonly text = computed(() => this.q() ?? '');

  /** The chosen status, or '' for every case. */
  protected readonly statusFilter = computed((): PolicyStatus | '' => {
    const status = this.status()?.trim().toUpperCase() ?? '';
    return STATUS_CHOICES.some((choice) => choice.value === status && status !== '')
      ? (status as PolicyStatus)
      : '';
  });

  /** The status as a query parameter; none for every case. */
  protected readonly statusParam = computed(() => this.statusFilter() || null);

  private readonly pageNumber = computed(() => {
    const text = this.page()?.trim() ?? '';
    return /^[1-9]\d*$/.test(text) ? Number(text) : 1;
  });

  constructor() {
    effect(() => {
      const q = this.text();
      const page = this.pageNumber();
      const status = this.statusFilter();
      untracked(() => this.search(q, page, status));
    });
  }

  /** A new status starts again from page 1 and keeps the text. */
  protected chooseStatus(status: string): void {
    void this.router.navigate(['/cases'], {
      queryParams: { q: this.text() === '' ? null : this.text(), status: status || null },
    });
  }

  private search(q: string, page: number, status: PolicyStatus | ''): void {
    this.searching?.unsubscribe();
    this.errors.set([]);
    this.found.set(null);
    const listing: Observable<CaseListing> =
      status === ''
        ? this.cases.searchQuotes(q, page).pipe(map(quoteListing))
        : this.policies.searchPolicies({ q, status, page }).pipe(map(policyListing));
    this.searching = listing.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (result) => this.found.set(result),
      error: (error: unknown) => {
        const { fieldErrors, formErrors } = toFormErrors(error, 'CASE_SEARCH_FAILED');
        this.errors.set([...Object.values(fieldErrors), ...formErrors]);
      },
    });
  }
}
