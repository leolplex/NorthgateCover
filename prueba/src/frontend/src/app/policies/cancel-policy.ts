import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Policy } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { toFormErrors } from '../core/api/problem-details';
import { AgentName } from '../core/agent-name';
import { IssuedPolicy } from './issued-policy';
import { PolicyApi } from './policy-api';

/**
 * Cancel a policy (005 US1, FR-007): policy number, effective date and the reason (009:FR-002),
 * sent with the agent's name from the header. Shows the cancelled policy with its refund, or the
 * server's messages; a name error goes to the header's name field, a reason error under the
 * reason. The server alone checks the reason's length (after trimming), as for 008's decline.
 */
@Component({
  selector: 'app-cancel-policy',
  imports: [IssuedPolicy],
  template: `
    <h1>Cancel policy</h1>
    <form class="cancel" (submit)="cancel($event)" novalidate>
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
      <label for="effective-date">Effective date</label>
      <input
        id="effective-date"
        name="effectiveDate"
        type="date"
        [value]="effectiveDate()"
        (input)="effectiveDate.set($any($event.target).value)"
      />
      <label for="cancel-reason">Reason</label>
      <textarea
        id="cancel-reason"
        name="reason"
        rows="2"
        required
        [value]="reason()"
        [attr.aria-invalid]="reasonError() ? 'true' : null"
        (input)="reason.set($any($event.target).value)"
      ></textarea>
      @if (reasonError(); as message) {
        <p class="field-error" role="alert" data-testid="reason-error">{{ message }}</p>
      }
      <button type="submit" [disabled]="busy()">Cancel policy</button>
    </form>
    @if (errors().length > 0) {
      <div class="errors" role="alert">
        @for (message of errors(); track $index) {
          <p>{{ message }}</p>
        }
      </div>
    }
    @if (policy(); as endorsed) {
      <app-issued-policy [policy]="endorsed" action="cancelled" />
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

    .cancel {
      display: grid;
      grid-template-columns: max-content 14rem;
      align-items: center;
      gap: 0.5rem 0.75rem;
    }

    input,
    textarea {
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

    .errors,
    .field-error {
      color: var(--mat-sys-error);
    }

    .field-error {
      grid-column: 2;
      margin: 0;
    }

    .errors p {
      margin: 0;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CancelPolicy {
  private readonly api = inject(PolicyApi);
  private readonly agentName = inject(AgentName);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly policyNumber = signal('');
  protected readonly effectiveDate = signal('');
  /** Why the policy is cancelled; the server checks it (009:FR-002). */
  protected readonly reason = signal('');
  /** The server's message for the reason, shown under its field. */
  protected readonly reasonError = signal<string | null>(null);
  protected readonly policy = signal<Policy | null>(null);
  /** Messages from the last attempt; cleared by the next one. */
  protected readonly errors = signal<string[]>([]);
  protected readonly busy = signal(false);

  protected cancel(event: Event): void {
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

    this.errors.set([]);
    this.reasonError.set(null);
    this.policy.set(null);
    this.busy.set(true);
    this.api
      .cancelPolicy(this.policyNumber().trim(), {
        effectiveDate: this.effectiveDate() === '' ? null : this.effectiveDate(),
        agentName,
        reason: this.reason(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (policy) => {
          this.policy.set(policy);
          this.busy.set(false);
        },
        error: (error: unknown) => {
          const { fieldErrors, formErrors } = toFormErrors(error, 'CANCELLATION_FAILED', [
            'agentName',
            'reason',
          ]);
          const { agentName: nameError, reason: reasonError } = fieldErrors;
          if (nameError !== undefined) {
            this.agentName.reportProblem(nameError);
          }
          this.reasonError.set(reasonError ?? null);
          this.errors.set(formErrors);
          this.busy.set(false);
        },
      });
  }
}
