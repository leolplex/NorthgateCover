import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Policy, PolicyVersion, PremiumMovement } from '../core/api/api-models';
import { displayBusinessDate } from '../core/business-date';
import { formatEuro } from '../core/money';

interface TimelineEvent {
  date: string;
  title: string;
  detail: string;
  recorded: string;
  amount: string;
  refund: boolean;
}

/**
 * A policy's history (006 FR-004, design option A): a summary card and a timeline of its
 * premium movements, oldest first. The issue is version 1 and the n-th endorsement version n+1.
 */
@Component({
  selector: 'app-policy-timeline',
  template: `
    <section class="card summary" aria-labelledby="policy-heading">
      <div class="title">
        <h2 id="policy-heading" class="mono" data-testid="policy-number">
          {{ policy().policyNumber }}
        </h2>
        <span
          class="badge"
          [class.cancelled]="policy().status !== 'ACTIVE'"
          data-testid="policy-status"
          >{{ statusText() }}</span
        >
        <span class="muted"
          >{{ policy().businessName }} · from quote {{ policy().quoteReference }}</span
        >
      </div>
      <dl>
        <div>
          <dt>Premium in force</dt>
          <dd class="big" data-testid="premium-in-force">{{ euro(policy().premiumInForce) }}</dd>
        </div>
        <div>
          <dt>Insured value (version {{ current().number }})</dt>
          <dd class="big" data-testid="current-insured-value">
            {{ euro(current().insuredValue) }}
          </dd>
        </div>
        <div>
          <dt>Term</dt>
          <dd data-testid="policy-term">
            {{ display(policy().startDate) }} – {{ display(policy().termEndDate) }}
          </dd>
        </div>
        <div>
          <dt>Net premium charged</dt>
          <dd data-testid="net-premium">{{ euro(netPremium()) }}</dd>
        </div>
      </dl>
    </section>

    <section class="history" aria-labelledby="timeline-heading">
      <h2 id="timeline-heading">What happened, oldest first</h2>
      <ol>
        @for (event of events(); track $index; let last = $last) {
          <li data-testid="event">
            <span class="date" data-testid="event-date">{{ event.date }}</span>
            <span class="rail" aria-hidden="true">
              <span class="dot" [class.refund]="event.refund"></span>
              @if (!last) {
                <span class="line"></span>
              }
            </span>
            <div class="card event">
              <div class="text">
                <span class="event-title" data-testid="event-title">{{ event.title }}</span>
                <span class="detail" data-testid="event-detail">{{ event.detail }}</span>
                <span class="recorded" data-testid="event-recorded">{{ event.recorded }}</span>
              </div>
              <span class="amount mono" [class.refund]="event.refund" data-testid="event-amount">{{
                event.amount
              }}</span>
            </div>
          </li>
        }
      </ol>
    </section>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 1.5rem;
    }

    .card {
      background: #fff;
      border: 1px solid #e5e7eb;
      border-radius: 10px;
    }

    .summary {
      display: flex;
      flex-direction: column;
      gap: 1.25rem;
      padding: 1.5rem;
    }

    .title {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 0.75rem;
    }

    h2 {
      margin: 0;
      font-size: 1.125rem;
      font-weight: 600;
    }

    .title h2 {
      font-size: 1.375rem;
    }

    .mono {
      font-family: 'IBM Plex Mono', monospace;
    }

    .muted,
    dt,
    .date,
    .detail,
    .recorded {
      color: #4b5563;
    }

    .badge {
      padding: 0.25rem 0.625rem;
      border-radius: 999px;
      background: #ecfdf5;
      color: #065f46;
      font-size: 0.8125rem;
      font-weight: 600;
    }

    .badge.cancelled {
      background: #fef2f2;
      color: #991b1b;
    }

    dl {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(12rem, 1fr));
      gap: 1rem;
      margin: 0;
    }

    dl div {
      display: flex;
      flex-direction: column;
      gap: 0.25rem;
    }

    dt {
      font-size: 0.8125rem;
    }

    dd {
      margin: 0;
      font-size: 1.0625rem;
      font-weight: 500;
    }

    dd.big {
      font-size: 1.5rem;
      font-weight: 600;
    }

    .history {
      display: flex;
      flex-direction: column;
      gap: 1rem;
    }

    ol {
      margin: 0;
      padding: 0;
      list-style: none;
    }

    li {
      display: grid;
      grid-template-columns: 7rem 1.75rem minmax(0, 1fr);
      column-gap: 0.75rem;
    }

    .date {
      padding-top: 1.125rem;
      font-size: 0.875rem;
    }

    .rail {
      display: flex;
      flex-direction: column;
      align-items: center;
    }

    .dot {
      margin-top: 1.25rem;
      width: 0.875rem;
      height: 0.875rem;
      border-radius: 50%;
      background: #1d4ed8;
    }

    .line {
      flex: 1;
      width: 2px;
      background: #d1d5db;
    }

    .event {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      gap: 0.5rem 1.5rem;
      margin-bottom: 0.875rem;
      padding: 1rem 1.25rem;
    }

    .text {
      display: flex;
      flex-direction: column;
      gap: 0.25rem;
    }

    .event-title {
      font-weight: 600;
    }

    .detail {
      font-size: 0.875rem;
    }

    .recorded {
      font-size: 0.8125rem;
    }

    .amount {
      font-size: 1.125rem;
      font-weight: 600;
    }

    .dot.refund {
      background: #b91c1c;
    }

    .amount.refund {
      color: #b91c1c;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PolicyTimeline {
  readonly policy = input.required<Policy>();

  protected readonly display = displayBusinessDate;
  protected readonly euro = formatEuro;

  protected readonly current = computed(() => this.policy().versions.at(-1)!);

  /** The effective date of the cancellation, or null while the policy is active. */
  protected readonly cancelledOn = computed(
    () => this.policy().movements.find((m) => m.type === 'CANCELLATION')?.effectiveDate ?? null,
  );

  protected readonly statusText = computed(() => {
    const cancelledOn = this.cancelledOn();
    if (cancelledOn !== null) {
      return `Cancelled from ${displayBusinessDate(cancelledOn)}`;
    }
    return this.policy().status === 'EXPIRED'
      ? `Expired after ${displayBusinessDate(this.policy().termEndDate)}`
      : 'Active';
  });

  /** Summed in cents, so the total is exact. */
  protected readonly netPremium = computed(
    () => this.policy().movements.reduce((cents, m) => cents + Math.round(m.amount * 100), 0) / 100,
  );

  protected readonly events = computed(() => {
    const { versions, movements, issuedOn } = this.policy();
    let version = 0;
    return movements.map((movement): TimelineEvent => {
      if (movement.type !== 'CANCELLATION') {
        version++;
      }
      return {
        date: displayBusinessDate(movement.effectiveDate),
        title: this.title(movement, version),
        detail: this.detail(movement, versions[version - 2], versions[version - 1]),
        recorded:
          movement.type === 'ISSUE'
            ? `${movement.recordedBy} on ${displayBusinessDate(issuedOn)} · ${movement.reason}`
            : `${movement.recordedBy} · ${movement.reason}`,
        amount:
          movement.amount > 0 ? `+${formatEuro(movement.amount)}` : formatEuro(movement.amount),
        refund: movement.amount < 0,
      };
    });
  });

  private title(movement: PremiumMovement, version: number): string {
    switch (movement.type) {
      case 'ISSUE':
        return `Issued · version ${version}`;
      case 'ENDORSEMENT':
        return `Endorsed · version ${version}`;
      default:
        return 'Cancelled';
    }
  }

  private detail(
    movement: PremiumMovement,
    before: PolicyVersion | undefined,
    after: PolicyVersion | undefined,
  ): string {
    if (movement.type === 'CANCELLATION' || after === undefined) {
      return 'Refund of the premium for the rest of the term';
    }
    if (movement.type === 'ENDORSEMENT' && before !== undefined) {
      return (
        `Insured value ${formatEuro(before.insuredValue)} → ${formatEuro(after.insuredValue)}` +
        ` · annual premium ${formatEuro(before.breakdown.annualPremium)} → ` +
        formatEuro(after.breakdown.annualPremium)
      );
    }
    return (
      `Insured value ${formatEuro(after.insuredValue)}` +
      ` · annual premium ${formatEuro(after.breakdown.annualPremium)}`
    );
  }
}
