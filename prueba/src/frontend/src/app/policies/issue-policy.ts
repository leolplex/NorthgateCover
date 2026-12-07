import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Policy } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { toFormErrors } from '../core/api/problem-details';
import { AgentName } from '../core/agent-name';
import { IssuedPolicy } from './issued-policy';
import { PolicyApi } from './policy-api';

/**
 * The "Issue policy" action for a quote (003 US1-AS5): sends the quote's reference and the
 * agent's name, then shows the issued policy. Without a name it asks for one and sends
 * nothing; a refusal shows the server's messages above the action, and an error about the
 * name on the header's name field (US2-AS7).
 */
@Component({
  selector: 'app-issue-policy',
  imports: [IssuedPolicy],
  template: `
    @if (nameMissing() && agentNameValue() === null) {
      <p class="errors" role="alert">{{ nameRequiredMessage }}</p>
    }
    @if (errors().length > 0) {
      <ul class="errors" role="alert">
        @for (message of errors(); track $index) {
          <li>{{ message }}</li>
        }
      </ul>
    }
    @if (policy(); as issued) {
      <app-issued-policy [policy]="issued" />
    } @else {
      <button
        type="button"
        class="issue"
        data-testid="issue-policy"
        [disabled]="busy()"
        (click)="issue()"
      >
        Issue policy
      </button>
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 0.75rem;
    }

    .issue {
      align-self: flex-start;
      padding: 0.5rem 1.25rem;
      border: none;
      border-radius: 6px;
      background: #111827;
      color: #f9fafb;
      font: inherit;
      font-weight: 600;
      cursor: pointer;
    }

    .issue:disabled {
      opacity: 0.6;
      cursor: progress;
    }

    .errors {
      margin: 0;
      padding: 0;
      list-style: none;
      color: var(--mat-sys-error);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IssuePolicy {
  readonly quoteReference = input.required<string>();
  /** The policy just issued, for a page that shows the quote's status (US3). */
  readonly issued = output<Policy>();

  private readonly api = inject(PolicyApi);
  private readonly agentName = inject(AgentName);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly policy = signal<Policy | null>(null);
  protected readonly busy = signal(false);
  /** Server messages from the last attempt. */
  protected readonly errors = signal<string[]>([]);
  /** Set by a click without a name; the alert goes as soon as the header has one. */
  protected readonly nameMissing = signal(false);
  protected readonly agentNameValue = this.agentName.value;
  protected readonly nameRequiredMessage = clientErrorMessage('AGENT_NAME_REQUIRED');

  protected issue(): void {
    if (this.busy()) {
      return;
    }
    const agentName = this.agentName.value();
    if (agentName === null) {
      // The header field is already asking for the name (it shows whenever none is saved).
      this.errors.set([]);
      this.nameMissing.set(true);
      return;
    }
    this.nameMissing.set(false);

    this.busy.set(true);
    this.errors.set([]);
    this.api
      .issuePolicy({ quoteReference: this.quoteReference(), agentName })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (policy) => {
          this.policy.set(policy);
          this.issued.emit(policy);
          this.busy.set(false);
        },
        error: (error: unknown) => {
          // The name's error goes to the header's name field; the rest shows above the action.
          const { fieldErrors, formErrors } = toFormErrors(error, 'POLICY_ISSUE_FAILED');
          const { agentName: nameError, ...quoteErrors } = fieldErrors;
          if (nameError !== undefined) {
            this.agentName.reportProblem(nameError);
          }
          this.errors.set([...Object.values(quoteErrors), ...formErrors]);
          this.busy.set(false);
        },
      });
  }
}
