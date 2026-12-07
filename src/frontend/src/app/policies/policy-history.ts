import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Policy } from '../core/api/api-models';
import { toFormErrors } from '../core/api/problem-details';
import { IssuedPolicy } from './issued-policy';
import { PolicyApi } from './policy-api';

/**
 * Open a policy by its number and see its history (006 US1): status, premium in force,
 * every version and every premium movement. Read-only.
 */
@Component({
  selector: 'app-policy-history',
  imports: [IssuedPolicy],
  template: `
    <h1>Policy history</h1>
    <form class="lookup" (submit)="open($event)" novalidate>
      <label for="policy-number">Policy number</label>
      <input
        id="policy-number"
        name="policyNumber"
        type="text"
        autocomplete="off"
        placeholder="P-000001"
        [value]="policyNumber()"
        (input)="policyNumber.set($any($event.target).value)"
      />
      <button type="submit" [disabled]="busy()">Open</button>
    </form>
    @if (errors().length > 0) {
      <div class="errors" role="alert">
        @for (message of errors(); track $index) {
          <p>{{ message }}</p>
        }
      </div>
    }
    @if (policy(); as found) {
      <app-issued-policy [policy]="found" action="history" />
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

    .errors {
      color: var(--mat-sys-error);
    }

    .errors p {
      margin: 0;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PolicyHistory {
  private readonly api = inject(PolicyApi);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly policyNumber = signal('');
  protected readonly policy = signal<Policy | null>(null);
  protected readonly errors = signal<string[]>([]);
  protected readonly busy = signal(false);

  protected open(event: Event): void {
    event.preventDefault();
    const policyNumber = this.policyNumber().trim();
    if (policyNumber.length === 0 || this.busy()) {
      return;
    }
    this.policy.set(null);
    this.errors.set([]);
    this.busy.set(true);
    this.api
      .getPolicy(policyNumber)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (policy) => {
          this.policy.set(policy);
          this.busy.set(false);
        },
        error: (error: unknown) => {
          const { fieldErrors, formErrors } = toFormErrors(error, 'POLICY_LOAD_FAILED');
          this.errors.set([...Object.values(fieldErrors), ...formErrors]);
          this.busy.set(false);
        },
      });
  }
}
