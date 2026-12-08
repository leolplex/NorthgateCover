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
import { Observable, Subscription, map } from 'rxjs';
import {
  PolicySearchPage,
  PolicyStatus,
  QuoteSearchItem,
  QuoteSearchPage,
} from '../core/api/api-models';
import { toFormErrors } from '../core/api/problem-details';
import { displayBusinessDate } from '../core/business-date';
import { formatEuro } from '../core/money';
import { PolicyApi } from '../policies/policy-api';
import { CaseApi } from './case-api';
import { NO_CASE_MATCHES } from './case-search-rule';

/** One row of the list: a case, found through its quote or its policy. */
interface CaseRow {
  /** The Q- or P- number its link opens. */
  readonly reference: string;
  readonly businessName: string;
  readonly refs: string;
  readonly stands: string;
  readonly tone: '' | 'ok' | 'attention' | 'stopped';
  /** A policy's term and premium in force; a quote row has neither. */
  readonly term?: string;
  readonly premium?: string;
}

interface CaseListing {
  /** Policy rows, with their term and premium columns, or quote rows. */
  readonly policies: boolean;
  readonly rows: CaseRow[];
  readonly page: number;
  readonly totalPages: number;
}

/** The status chips: every case, or the policies of one status (011:FR-015). */
const STATUS_CHOICES: readonly { value: PolicyStatus | ''; label: string }[] = [
  { value: '', label: 'All cases' },
  { value: 'ACTIVE', label: 'Active' },
  { value: 'CANCELLED', label: 'Cancelled' },
  { value: 'EXPIRED', label: 'Expired' },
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
  return {
    policies: false,
    rows: found.items.map(quoteRow),
    page: found.page,
    totalPages: found.totalPages,
  };
}

function policyListing(found: PolicySearchPage): CaseListing {
  return {
    policies: true,
    rows: found.items.map((policy) => ({
      reference: policy.policyNumber,
      businessName: policy.businessName,
      refs: policy.policyNumber,
      stands: POLICY_STANDING[policy.status],
      tone: policy.status === 'ACTIVE' ? 'ok' : 'stopped',
      term: `${displayBusinessDate(policy.startDate)} – ${displayBusinessDate(policy.termEndDate)}`,
      premium: formatEuro(policy.premiumInForce),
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
 * in pages, each opening its case. The header's search box keeps the text, and a line here says
 * what it matches, with a way to clear it (US3-AS3). With no text it
 * is the Cases page of the header menu: every case (011:FR-008). A status chip narrows it to
 * the policies in that status, through the policy search (007, 011:FR-015), each row with its
 * term and premium in force.
 */
@Component({
  selector: 'app-case-search',
  imports: [MatButtonModule, RouterLink],
  template: `
    <div class="heading">
      <h1>Cases</h1>
      @if (textParam(); as searched) {
        <p class="matching" data-testid="matching">
          Matching “{{ searched }}” ·
          <a
            data-testid="clear-search"
            routerLink="/cases"
            [queryParams]="{ status: statusParam() }"
            >clear search</a
          >
        </p>
      }
    </div>
    <nav class="chips" aria-label="Status">
      @for (choice of statusChoices; track choice.value) {
        @if (choice.value === statusFilter()) {
          <a
            mat-flat-button
            class="chip"
            aria-current="true"
            routerLink="/cases"
            [queryParams]="{ q: textParam(), status: choice.value || null }"
            ><svg
              width="16"
              height="16"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              stroke-width="3"
              aria-hidden="true"
            >
              <path d="M5 12l5 5 9-10"></path></svg
            >{{ choice.label }}</a
          >
        } @else {
          <a
            mat-stroked-button
            class="chip"
            routerLink="/cases"
            [queryParams]="{ q: textParam(), status: choice.value || null }"
            >{{ choice.label }}</a
          >
        }
      }
    </nav>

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
        @if (result.policies) {
          <div class="columns" aria-hidden="true">
            <span>Business · policy</span><span>Term</span><span>Premium in force</span
            ><span>Status</span>
          </div>
        }
        <ol class="results">
          @for (row of result.rows; track row.reference) {
            <li>
              <a [routerLink]="['/cases', row.reference]" [class.policy]="result.policies">
                <span class="business">{{ row.businessName }}</span>
                <span class="refs mono">{{ row.refs }}</span>
                @if (row.term) {
                  <span class="term">{{ row.term }}</span>
                  <span class="premium">{{ row.premium }}</span>
                }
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

    .heading {
      display: flex;
      flex-wrap: wrap;
      align-items: baseline;
      justify-content: space-between;
      gap: 0.25rem 1rem;
    }

    .matching {
      color: var(--mat-sys-on-surface-variant);
      overflow-wrap: anywhere;
    }

    .matching a {
      color: var(--mat-sys-primary);
    }

    h1 {
      margin: 0;
      font: var(--mat-sys-title-large);
      font-weight: 600;
    }

    p {
      margin: 0;
    }

    /* The status chips: Material buttons drawn as pills (research R-5 kinds, main = chosen). */
    .chips {
      display: flex;
      flex-wrap: wrap;
      gap: 0.5rem;
      --mat-button-filled-container-shape: 999px;
      --mat-button-outlined-container-shape: 999px;
    }

    .chip svg {
      margin-right: 0.375rem;
      vertical-align: -3px;
    }

    .columns,
    .results a.policy {
      /* A fixed Status column, so the rows line up under their headings whatever the pill. */
      grid-template-columns: minmax(0, 1.4fr) minmax(0, 1fr) minmax(0, 1fr) 6.5rem;
    }

    .columns {
      display: grid;
      gap: 0 1rem;
      /* The rows have a 1px border. */
      padding: 0 calc(1rem + 1px);
      color: var(--mat-sys-on-surface-variant);
      font: var(--mat-sys-label-medium);
    }

    .results a.policy .term,
    .results a.policy .premium {
      grid-row: 1 / span 2;
      align-self: center;
    }

    .results a.policy .term {
      grid-column: 2;
    }

    .results a.policy .premium {
      grid-column: 3;
      font-weight: 600;
      font-variant-numeric: tabular-nums;
    }

    .results a.policy .stands {
      grid-column: 4;
      justify-self: end;
    }

    .columns span:last-child {
      text-align: right;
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

    .stands.ok {
      background: #e3f1e6;
      color: #1e5b2c;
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

    /* On a phone the chips scroll sideways and a policy row stacks: name and status, number,
       then term and premium. */
    @media (max-width: 600px) {
      .chips {
        flex-wrap: nowrap;
        overflow-x: auto;
        padding-bottom: 0.25rem;
      }

      .chip {
        flex: none;
      }

      .columns {
        display: none;
      }

      .results a.policy {
        grid-template-columns: minmax(0, 1fr) auto;
      }

      .results a.policy .stands {
        grid-column: 2;
        grid-row: 1;
      }

      .results a.policy .refs {
        grid-column: 1 / span 2;
      }

      .results a.policy .term {
        grid-column: 1;
        grid-row: 3;
        color: var(--mat-sys-on-surface-variant);
      }

      .results a.policy .premium {
        grid-column: 2;
        grid-row: 3;
        justify-self: end;
      }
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
  private readonly destroyRef = inject(DestroyRef);
  private searching?: Subscription;

  protected readonly noMatch = NO_CASE_MATCHES;
  protected readonly statusChoices = STATUS_CHOICES;
  protected readonly found = signal<CaseListing | null>(null);
  protected readonly errors = signal<string[]>([]);

  /** The search text; absent from the address means empty. */
  protected readonly text = computed(() => this.q() ?? '');

  /** The text as a chip's query parameter; none when empty. */
  protected readonly textParam = computed(() => (this.text().trim() === '' ? null : this.text()));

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
