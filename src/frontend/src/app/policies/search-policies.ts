import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { PolicySearchPage, PolicyStatus } from '../core/api/api-models';
import { toFormErrors } from '../core/api/problem-details';
import { displayBusinessDate } from '../core/business-date';
import { formatEuro } from '../core/money';
import { PolicyApi } from './policy-api';

const STATUS_NAMES: Readonly<Record<PolicyStatus, string>> = {
  ACTIVE: 'Active',
  CANCELLED: 'Cancelled',
  EXPIRED: 'Expired',
};

/**
 * Search policies by number or business name and status, 20 a page (007 US1, FR-007). Each
 * result opens the policy history (FR-004). Shows every policy on load.
 */
@Component({
  selector: 'app-search-policies',
  imports: [RouterLink],
  template: `
    <h1>Search policies</h1>
    <form class="search" (submit)="search($event)" novalidate>
      <div class="field">
        <label for="search-text">Policy number or business name</label>
        <input
          id="search-text"
          name="q"
          type="search"
          autocomplete="off"
          [value]="text()"
          (input)="text.set($any($event.target).value)"
        />
      </div>
      <div class="field">
        <label for="search-status">Status</label>
        <select
          id="search-status"
          name="status"
          [value]="status()"
          (change)="status.set($any($event.target).value)"
        >
          <option value="">Any</option>
          <option value="ACTIVE">Active</option>
          <option value="CANCELLED">Cancelled</option>
          <option value="EXPIRED">Expired</option>
        </select>
      </div>
      <button type="submit" [disabled]="busy()">Search</button>
    </form>
    @if (errors().length > 0) {
      <div class="errors" role="alert">
        @for (message of errors(); track $index) {
          <p>{{ message }}</p>
        }
      </div>
    }
    @if (result(); as found) {
      @if (found.totalItems === 0) {
        <p data-testid="no-results">No policies match your search.</p>
      } @else {
        <p class="summary" data-testid="search-summary">
          {{ found.totalItems }} {{ found.totalItems === 1 ? 'policy' : 'policies' }}, page
          {{ found.page }} of {{ found.totalPages }}
        </p>
        <div class="table">
          <table>
            <thead>
              <tr>
                <th scope="col">Policy</th>
                <th scope="col">Business</th>
                <th scope="col">Status</th>
                <th scope="col">Term</th>
                <th scope="col" class="num">Premium in force</th>
              </tr>
            </thead>
            <tbody>
              @for (item of found.items; track item.policyNumber) {
                <tr data-testid="search-row">
                  <td>
                    <a
                      class="mono"
                      routerLink="/policies/history"
                      [queryParams]="{ number: item.policyNumber }"
                      >{{ item.policyNumber }}</a
                    >
                  </td>
                  <td>{{ item.businessName }}</td>
                  <td>{{ statusName(item.status) }}</td>
                  <td>{{ display(item.startDate) }} – {{ display(item.termEndDate) }}</td>
                  <td class="num mono">{{ euro(item.premiumInForce) }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        <nav class="pages" aria-label="Result pages">
          <button
            type="button"
            data-testid="previous-page"
            [disabled]="busy() || found.page <= 1"
            (click)="go(found.page - 1)"
          >
            Previous
          </button>
          <button
            type="button"
            data-testid="next-page"
            [disabled]="busy() || found.page >= found.totalPages"
            (click)="go(found.page + 1)"
          >
            Next
          </button>
        </nav>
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

    .search {
      display: flex;
      flex-wrap: wrap;
      align-items: flex-end;
      gap: 0.75rem;
    }

    .field {
      display: flex;
      flex-direction: column;
      gap: 0.25rem;
    }

    input,
    select {
      min-height: 2.75rem;
      padding: 0 0.75rem;
      border: 1px solid var(--mat-sys-outline);
      border-radius: 6px;
      font: inherit;
    }

    input {
      width: 18rem;
    }

    button {
      min-height: 2.75rem;
      padding: 0 1.25rem;
      border: none;
      border-radius: 6px;
      background: #111827;
      color: #f9fafb;
      font: inherit;
      font-weight: 600;
      cursor: pointer;
    }

    button:disabled {
      opacity: 0.5;
      cursor: default;
    }

    .errors {
      color: var(--mat-sys-error);
    }

    .errors p,
    .summary {
      margin: 0;
    }

    .table {
      overflow-x: auto;
      border: 1px solid #e5e7eb;
      border-radius: 8px;
    }

    table {
      width: 100%;
      border-collapse: collapse;
    }

    th,
    td {
      padding: 0.625rem 1rem;
      border-bottom: 1px solid #e5e7eb;
      text-align: left;
      white-space: nowrap;
    }

    th {
      font-size: 0.8125rem;
      color: #4b5563;
      background: #f9fafb;
    }

    .num {
      text-align: right;
    }

    .mono {
      font-family: 'IBM Plex Mono', monospace;
    }

    .pages {
      display: flex;
      gap: 0.5rem;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SearchPolicies {
  private readonly api = inject(PolicyApi);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly text = signal('');
  protected readonly status = signal<PolicyStatus | ''>('');
  protected readonly result = signal<PolicySearchPage | null>(null);
  protected readonly errors = signal<string[]>([]);
  protected readonly busy = signal(false);

  protected readonly display = displayBusinessDate;
  protected readonly euro = formatEuro;

  constructor() {
    this.run(1);
  }

  protected statusName(status: PolicyStatus): string {
    return STATUS_NAMES[status];
  }

  protected search(event: Event): void {
    event.preventDefault();
    this.run(1);
  }

  protected go(page: number): void {
    this.run(page);
  }

  private run(page: number): void {
    if (this.busy()) {
      return;
    }
    this.errors.set([]);
    this.busy.set(true);
    this.api
      .searchPolicies({ q: this.text(), status: this.status(), page })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (found) => {
          this.result.set(found);
          this.busy.set(false);
        },
        error: (error: unknown) => {
          const { fieldErrors, formErrors } = toFormErrors(error, 'POLICY_SEARCH_FAILED');
          this.result.set(null);
          this.errors.set([...Object.values(fieldErrors), ...formErrors]);
          this.busy.set(false);
        },
      });
  }
}
