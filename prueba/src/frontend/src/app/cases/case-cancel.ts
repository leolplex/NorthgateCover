import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { BusinessDate, Policy } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { toFormErrors } from '../core/api/problem-details';
import { AgentName } from '../core/agent-name';
import { provideBusinessDateAdapter } from '../core/business-date-adapter';
import { displayBusinessDate, formatBusinessDate, parseBusinessDate } from '../core/business-date';
import { formatEuro } from '../core/money';
import { PolicyApi } from '../policies/policy-api';
import { changeDates } from './case-state';

/**
 * Cancel the case's policy (005, 009:FR-002), with what it is insured for now and the dates the
 * cancellation may take effect on in view (011:FR-005). Sends the 005 body unchanged: the reason
 * as typed, which only the server checks. Its messages show on their fields and above the form
 * (010), a name error on the header's field.
 */
@Component({
  selector: 'app-case-cancel',
  imports: [MatButtonModule, MatDatepickerModule, MatFormFieldModule, MatInputModule],
  providers: [provideBusinessDateAdapter()],
  template: `
    <section class="change" aria-labelledby="cancel-heading">
      <h2 id="cancel-heading">Cancel policy</h2>
      <p data-testid="now-insured">Now insured for {{ nowInsured() }}</p>
      <p data-testid="allowed-dates">
        Takes effect between {{ display(dates().earliest) }} and {{ display(dates().latest) }}
      </p>
      @if (errors().length > 0) {
        <div class="errors" role="alert" data-testid="cancel-errors">
          @for (message of errors(); track $index) {
            <p>{{ message }}</p>
          }
        </div>
      }
      <form (submit)="cancel($event)" novalidate>
        <mat-form-field appearance="outline">
          <mat-label>Effective date</mat-label>
          <input
            matInput
            name="effectiveDate"
            [matDatepicker]="picker"
            [min]="minDate()"
            [max]="maxDate()"
            (dateInput)="effectiveDate.set($event.value)"
          />
          <mat-datepicker-toggle matIconSuffix [for]="picker" />
          <mat-datepicker #picker />
        </mat-form-field>
        @if (fieldErrors()['effectiveDate']; as message) {
          <p class="field-error" role="alert" data-testid="effectiveDate-error">{{ message }}</p>
        }
        <mat-form-field appearance="outline">
          <mat-label>Reason</mat-label>
          <textarea
            matInput
            name="reason"
            rows="2"
            [value]="reason()"
            (input)="reason.set($any($event.target).value)"
          ></textarea>
        </mat-form-field>
        @if (fieldErrors()['reason']; as message) {
          <p class="field-error" role="alert" data-testid="reason-error">{{ message }}</p>
        }
        <div class="buttons">
          <button mat-stroked-button type="submit" class="danger" [disabled]="busy()">
            Cancel policy
          </button>
          <button
            mat-stroked-button
            type="button"
            data-testid="cancel-back"
            [disabled]="busy()"
            (click)="closed.emit()"
          >
            Back
          </button>
        </div>
      </form>
    </section>
  `,
  styles: `
    .change {
      display: flex;
      flex-direction: column;
      gap: 0.75rem;
      padding: 1rem 1.25rem;
      background: #ffffff;
      border: 1px solid var(--mat-sys-outline-variant);
      border-radius: 12px;
    }

    h2,
    p {
      margin: 0;
    }

    h2 {
      font: var(--mat-sys-title-medium);
      font-weight: 600;
    }

    form {
      display: flex;
      flex-direction: column;
      max-width: 22rem;
    }

    .buttons {
      display: flex;
      flex-wrap: wrap;
      gap: 0.75rem;
    }

    .errors,
    .field-error {
      color: var(--mat-sys-error);
    }

    .field-error {
      margin: -0.75rem 0 0.75rem;
      font: var(--mat-sys-body-small);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CaseCancel {
  readonly policy = input.required<Policy>();
  /** Today in the business calendar, from the quote options. */
  readonly today = input.required<BusinessDate>();
  /** The policy as cancelled, with its cancellation movement. */
  readonly cancelled = output<Policy>();
  /** Back: the agent left without cancelling. */
  readonly closed = output<void>();
  /**
   * Refused because of the policy itself (409, or 422 with no field to fix: not active, changed
   * by someone else): its messages, for the case to load again and show (011:EC-003).
   */
  readonly refused = output<string[]>();

  private readonly api = inject(PolicyApi);
  private readonly agentName = inject(AgentName);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly display = displayBusinessDate;
  protected readonly effectiveDate = signal<Date | null>(null);
  protected readonly reason = signal('');
  protected readonly busy = signal(false);
  /** Messages for the form as a whole, from the last attempt. */
  protected readonly errors = signal<string[]>([]);
  /** Messages for one field, by the server's field name. */
  protected readonly fieldErrors = signal<Record<string, string>>({});

  protected readonly nowInsured = computed(() => formatEuro(this.policy().insuredValue));
  protected readonly dates = computed(() => changeDates(this.policy(), this.today()));
  protected readonly minDate = computed(() => parseBusinessDate(this.dates().earliest));
  protected readonly maxDate = computed(() => parseBusinessDate(this.dates().latest));

  protected cancel(event: Event): void {
    event.preventDefault();
    if (this.busy()) {
      return;
    }
    this.fieldErrors.set({});
    const agentName = this.agentName.value();
    if (agentName === null) {
      // The header field is already asking for the name (it shows whenever none is saved).
      this.errors.set([clientErrorMessage('AGENT_NAME_REQUIRED')]);
      return;
    }

    const date = this.effectiveDate();
    this.errors.set([]);
    this.busy.set(true);
    this.api
      .cancelPolicy(this.policy().policyNumber, {
        effectiveDate: date === null ? null : formatBusinessDate(date),
        agentName,
        reason: this.reason(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (policy) => {
          this.busy.set(false);
          this.cancelled.emit(policy);
        },
        error: (error: unknown) => {
          const { fieldErrors, formErrors } = toFormErrors(error, 'CANCELLATION_FAILED');
          const { agentName: nameError, effectiveDate, reason, ...others } = fieldErrors;
          if (nameError !== undefined) {
            this.agentName.reportProblem(nameError);
          }
          const shown: Record<string, string> = {};
          if (effectiveDate !== undefined) {
            shown['effectiveDate'] = effectiveDate;
          }
          if (reason !== undefined) {
            shown['reason'] = reason;
          }
          const messages = [...Object.values(others), ...formErrors];
          this.busy.set(false);
          if (
            error instanceof HttpErrorResponse &&
            (error.status === 409 || error.status === 422) &&
            nameError === undefined &&
            Object.keys(shown).length === 0
          ) {
            this.refused.emit(messages);
            return;
          }
          this.fieldErrors.set(shown);
          this.errors.set(messages);
        },
      });
  }
}
