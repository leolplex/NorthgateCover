import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Quote, ReviewQuoteRequest } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { toFormErrors } from '../core/api/problem-details';
import { AgentName } from '../core/agent-name';
import { QuoteApi } from './quote-api';

/**
 * Approve, or decline with a reason, a quote that needs review (008:FR-003). Decline… first
 * asks for the reason (011:FR-004). The reviewer is the name in the header, as for issuing;
 * without one nothing is sent. The server checks the reason and the quote; its messages show
 * here, a name error on the header's field.
 */
@Component({
  selector: 'app-review-quote',
  imports: [MatButtonModule, MatFormFieldModule, MatInputModule],
  template: `
    <section class="review-actions" aria-labelledby="review-heading">
      <h2 id="review-heading">Review decision</h2>
      @if (declining()) {
        <mat-form-field appearance="outline">
          <mat-label>Reason for declining</mat-label>
          <textarea
            matInput
            name="reason"
            rows="2"
            [value]="reason()"
            (input)="reason.set($any($event.target).value)"
          ></textarea>
        </mat-form-field>
        <div class="buttons">
          <button
            mat-stroked-button
            type="button"
            class="danger"
            data-testid="confirm-decline"
            [disabled]="busy()"
            (click)="send('DECLINE')"
          >
            Decline
          </button>
          <button
            mat-stroked-button
            type="button"
            [disabled]="busy()"
            (click)="declining.set(false)"
          >
            Back
          </button>
        </div>
      } @else {
        <div class="buttons">
          <button
            mat-flat-button
            type="button"
            data-testid="approve"
            [disabled]="busy()"
            (click)="send('APPROVE')"
          >
            Approve
          </button>
          <button
            mat-stroked-button
            type="button"
            class="danger"
            data-testid="decline"
            [disabled]="busy()"
            (click)="declining.set(true)"
          >
            Decline…
          </button>
        </div>
      }
      @if (nameMissing() && agentNameValue() === null) {
        <p class="errors" role="alert">{{ nameRequiredMessage }}</p>
      }
      @if (errors().length > 0) {
        <div class="errors" role="alert" data-testid="review-errors">
          @for (message of errors(); track $index) {
            <p>{{ message }}</p>
          }
        </div>
      }
    </section>
  `,
  styles: `
    .review-actions {
      display: flex;
      flex-direction: column;
      gap: 0.5rem;
      max-width: 32rem;
    }

    h2 {
      margin: 0;
      font: var(--mat-sys-title-medium);
      font-weight: 600;
    }

    .buttons {
      display: flex;
      flex-wrap: wrap;
      gap: 0.75rem;
    }

    .errors,
    .errors p {
      margin: 0;
      color: var(--mat-sys-error);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ReviewQuote {
  readonly quoteReference = input.required<string>();
  /** The quote with its new review. */
  readonly reviewed = output<Quote>();
  /**
   * The server refused the review because of the quote (409 already reviewed, 422 expired or
   * not needed): its messages, so the page can look the quote up again and still show them.
   */
  readonly refused = output<string[]>();

  private readonly api = inject(QuoteApi);
  private readonly agentName = inject(AgentName);
  private readonly destroyRef = inject(DestroyRef);

  /** Decline… was chosen: the reason field and the Decline that sends it are shown (011:FR-004). */
  protected readonly declining = signal(false);
  protected readonly reason = signal('');
  protected readonly busy = signal(false);
  protected readonly errors = signal<string[]>([]);
  protected readonly nameMissing = signal(false);
  protected readonly agentNameValue = this.agentName.value;
  protected readonly nameRequiredMessage = clientErrorMessage('AGENT_NAME_REQUIRED');

  protected send(decision: ReviewQuoteRequest['decision']): void {
    if (this.busy()) {
      return;
    }
    const reviewerName = this.agentName.value();
    if (reviewerName === null) {
      this.errors.set([]);
      this.nameMissing.set(true);
      return;
    }
    this.nameMissing.set(false);
    this.busy.set(true);
    this.errors.set([]);
    const reason = decision === 'DECLINE' ? this.reason() : null;
    this.api
      .reviewQuote(this.quoteReference(), { decision, reviewerName, reason })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (quote) => {
          this.busy.set(false);
          this.reviewed.emit(quote);
        },
        error: (error: unknown) => {
          const { fieldErrors, formErrors } = toFormErrors(error, 'QUOTE_REVIEW_FAILED');
          const { reviewerName: nameError, ...otherErrors } = fieldErrors;
          if (nameError !== undefined) {
            this.agentName.reportProblem(nameError);
          }
          const messages = [...Object.values(otherErrors), ...formErrors];
          this.busy.set(false);
          if (
            error instanceof HttpErrorResponse &&
            (error.status === 409 || error.status === 422)
          ) {
            this.refused.emit(messages);
            return;
          }
          this.errors.set(messages);
        },
      });
  }
}
