import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Policy } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { toFormErrors } from '../core/api/problem-details';
import { AgentName } from '../core/agent-name';
import { IssuedPolicy } from './issued-policy';
import { PolicyApi } from './policy-api';

/**
 * Endorse a policy (004 US1, FR-007): policy number, new insured value and effective date,
 * sent with the agent's name from the header. Shows the policy with its new version and
 * movement, or the server's messages; a name error goes to the header's name field.
 */
@Component({
  selector: 'app-endorse-policy',
  imports: [IssuedPolicy],
  template: `
    <h1>Endorse policy</h1>
    <form class="endorse" (submit)="endorse($event)" novalidate>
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
      <label for="insured-value">New insured value (EUR)</label>
      <input
        id="insured-value"
        name="insuredValue"
        type="number"
        step="0.01"
        [value]="insuredValue()"
        (input)="insuredValue.set($any($event.target).value)"
      />
      <label for="effective-date">Effective date</label>
      <input
        id="effective-date"
        name="effectiveDate"
        type="date"
        [value]="effectiveDate()"
        (input)="effectiveDate.set($any($event.target).value)"
      />
      <button type="submit" [disabled]="busy()">Endorse</button>
    </form>
    @if (errors().length > 0) {
      <div class="errors" role="alert">
        @for (message of errors(); track $index) {
          <p>{{ message }}</p>
        }
      </div>
    }
    @if (policy(); as endorsed) {
      <app-issued-policy [policy]="endorsed" action="endorsed" />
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

    .endorse {
      display: grid;
      grid-template-columns: max-content 14rem;
      align-items: center;
      gap: 0.5rem 0.75rem;
    }

    input {
      padding: 0.5rem 0.75rem;
      border: 1px solid var(--mat-sys-outline);
      border-radius: 6px;
      font: inherit;
    }

    button {
      grid-column: 2;
      justify-self: start;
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
export class EndorsePolicy {
  private readonly api = inject(PolicyApi);
  private readonly agentName = inject(AgentName);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly policyNumber = signal('');
  protected readonly insuredValue = signal('');
  protected readonly effectiveDate = signal('');
  protected readonly policy = signal<Policy | null>(null);
  /** Messages from the last attempt; cleared by the next one. */
  protected readonly errors = signal<string[]>([]);
  protected readonly busy = signal(false);

  protected endorse(event: Event): void {
    event.preventDefault();
    if (this.busy()) {
      return;
    }
    const agentName = this.agentName.value();
    if (agentName === null) {
      // The header field is already asking for the name (it shows whenever none is saved).
      this.errors.set([clientErrorMessage('AGENT_NAME_REQUIRED')]);
      return;
    }

    const value = this.insuredValue().trim();
    this.errors.set([]);
    this.policy.set(null);
    this.busy.set(true);
    this.api
      .endorsePolicy(this.policyNumber().trim(), {
        insuredValue: value === '' ? null : Number(value),
        effectiveDate: this.effectiveDate() === '' ? null : this.effectiveDate(),
        agentName,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (policy) => {
          this.policy.set(policy);
          this.busy.set(false);
        },
        error: (error: unknown) => {
          const { fieldErrors, formErrors } = toFormErrors(error, 'ENDORSEMENT_FAILED');
          const { agentName: nameError, ...otherErrors } = fieldErrors;
          if (nameError !== undefined) {
            this.agentName.reportProblem(nameError);
          }
          this.errors.set([...Object.values(otherErrors), ...formErrors]);
          this.busy.set(false);
        },
      });
  }
}
