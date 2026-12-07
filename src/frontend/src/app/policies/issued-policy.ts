import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Policy, PolicyStatus, PremiumMovementType } from '../core/api/api-models';
import { displayBusinessDate } from '../core/business-date';
import { formatEuro } from '../core/money';

const STATUS_NAMES: Readonly<Record<PolicyStatus, string>> = {
  ACTIVE: 'Active',
  CANCELLED: 'Cancelled',
};
const MOVEMENT_NAMES: Readonly<Record<PremiumMovementType, string>> = {
  ISSUE: 'Issue',
  ENDORSEMENT: 'Endorsement',
  CANCELLATION: 'Cancellation',
};

/**
 * The confirmation after issuing (003 US1-AS1, US1-AS2, research P-14): policy number,
 * status, term, premium in force, and each premium movement with who, when and why.
 */
@Component({
  selector: 'app-issued-policy',
  template: `
    <section class="issued-policy" role="status" aria-labelledby="issued-policy-heading">
      <h3 id="issued-policy-heading">
        Policy <span class="mono" data-testid="policy-number">{{ policy().policyNumber }}</span>
        @if (action() !== 'history') {
          {{ action() }}
        }
      </h3>
      <dl>
        <div>
          <dt>Status</dt>
          <dd data-testid="policy-status">{{ status() }}</dd>
        </div>
        <div>
          <dt>Term</dt>
          <dd data-testid="policy-term">
            <time [attr.datetime]="policy().startDate">{{ display(policy().startDate) }}</time>
            to
            <time [attr.datetime]="policy().termEndDate">{{ display(policy().termEndDate) }}</time>
          </dd>
        </div>
        <div>
          <dt>Premium in force</dt>
          <dd class="amount" data-testid="premium-in-force">{{ euro(policy().premiumInForce) }}</dd>
        </div>
      </dl>
      @if (action() === 'history') {
        <h4>Versions</h4>
        <ul class="movements">
          @for (version of policy().versions; track version.number) {
            <li data-testid="version">
              Version {{ version.number }} · from
              <time [attr.datetime]="version.effectiveDate">{{
                display(version.effectiveDate)
              }}</time>
              · insured value <span class="amount">{{ euro(version.insuredValue) }}</span> · annual
              premium <span class="amount">{{ euro(version.breakdown.annualPremium) }}</span>
            </li>
          }
        </ul>
      }
      <h4>Premium movements</h4>
      <ul class="movements">
        @for (movement of policy().movements; track $index) {
          <li>
            <span data-testid="movement-type">{{ movementName(movement.type) }}</span>
            ·
            <time data-testid="movement-effective" [attr.datetime]="movement.effectiveDate">{{
              display(movement.effectiveDate)
            }}</time>
            ·
            <span class="amount" data-testid="movement-amount">{{ euro(movement.amount) }}</span>
            <!-- Only the ISSUE movement's business day is known (issuedOn). R03 adds a business date
                 of its own to later movements; recordedAt is never formatted in the browser. -->
            @if (movement.type === 'ISSUE') {
              <span class="recorded" data-testid="movement-recorded"
                >Recorded by {{ movement.recordedBy }} on
                <time [attr.datetime]="movement.recordedAt">{{
                  display(policy().issuedOn)
                }}</time></span
              >
            } @else {
              <span class="recorded" data-testid="movement-recorded"
                >Recorded by {{ movement.recordedBy }}</span
              >
            }
            <span class="reason" data-testid="movement-reason">{{ movement.reason }}</span>
          </li>
        }
      </ul>
    </section>
  `,
  styles: `
    .issued-policy {
      display: flex;
      flex-direction: column;
      gap: 0.75rem;
      padding: 1rem;
      border: 1px solid #86efac;
      border-radius: 8px;
      background: #f0fdf4;
    }

    h3,
    h4 {
      margin: 0;
    }

    h4 {
      font-size: 0.875rem;
    }

    dl {
      display: flex;
      flex-direction: column;
      gap: 0.25rem;
      margin: 0;
    }

    dl div {
      display: flex;
      justify-content: space-between;
      gap: 1rem;
    }

    dt {
      color: var(--mat-sys-on-surface-variant);
    }

    dd {
      margin: 0;
      font-weight: 500;
    }

    .movements {
      margin: 0;
      padding: 0;
      list-style: none;
    }

    .recorded,
    .reason {
      display: block;
      font-size: 0.8125rem;
      color: var(--mat-sys-on-surface-variant);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IssuedPolicy {
  readonly policy = input.required<Policy>();
  /**
   * What just happened to the policy, for the heading: issued (003), endorsed (004) or
   * cancelled (005); 'history' (006) shows the versions too and no action.
   */
  readonly action = input<'issued' | 'endorsed' | 'cancelled' | 'history'>('issued');

  protected readonly display = displayBusinessDate;
  protected readonly euro = formatEuro;
  protected readonly status = computed(() => STATUS_NAMES[this.policy().status]);

  protected movementName(type: PremiumMovementType): string {
    return MOVEMENT_NAMES[type];
  }
}
