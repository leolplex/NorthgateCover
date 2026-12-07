import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { Policy, Quote, QuoteOptions } from '../core/api/api-models';
import { daysBetween, displayBusinessDate } from '../core/business-date';
import { formatAmount, formatEuro, formatRate, formatWorkingNumber } from '../core/money';
import { IssuePolicy } from '../policies/issue-policy';

interface BreakdownLine {
  testId: string;
  label: string;
  amount: string;
  /** How the line was worked out, or null when there is nothing to explain (a zero line). */
  working: string | null;
  muted: boolean;
}

/**
 * A priced quote laid out as a document (US1, research R-14): reference and issue date, what
 * was insured, a breakdown that adds up with each line's working, validity and term. Rates
 * and rating parameters come from the options, never from the browser (plan: Constraints).
 */
@Component({
  selector: 'app-quote-result',
  imports: [IssuePolicy],
  templateUrl: './quote-result.html',
  styleUrl: './quote-result.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class QuoteResult {
  readonly quote = input.required<Quote>();
  readonly options = input.required<QuoteOptions>();
  /** False hides the Issue policy action: the quote is issued, expired or blocked (003 US3). */
  readonly issuable = input(true);
  /** Passes on the policy issued from this quote. */
  readonly issued = output<Policy>();

  protected readonly display = displayBusinessDate;
  protected readonly euro = formatEuro;

  private readonly businessType = computed(() =>
    this.options().businessTypes.find((type) => type.code === this.quote().businessType),
  );

  /** "Restaurant · 3.40", or the code alone if the options no longer list the type. */
  protected readonly typeAndRate = computed(() => {
    const type = this.businessType();
    return type ? `${type.name} · ${formatRate(type.ratePerThousand)}` : this.quote().businessType;
  });

  /**
   * Whether the quote needs review and why, or the review's outcome (008:FR-002); null when it
   * does not need review.
   */
  protected readonly review = computed(() => {
    const { insuredValue, review } = this.quote();
    if (!review.needed) {
      return null;
    }
    if (review.decision === 'APPROVED') {
      return {
        state: 'approved',
        text: `Approved by ${review.reviewerName} on ${displayBusinessDate(review.reviewedOn ?? '')}`,
      };
    }
    if (review.decision === 'DECLINED') {
      return { state: 'declined', text: `Declined by ${review.reviewerName}: ${review.reason}` };
    }
    return {
      state: 'needed',
      text: `Needs review: the insured value ${formatAmount(insuredValue)} is ${formatAmount(review.threshold ?? 0)} or more.`,
    };
  });

  protected readonly validityDays = computed(() =>
    daysBetween(this.quote().createdOn, this.quote().validUntil),
  );

  protected readonly lines = computed<BreakdownLine[]>(() => {
    const quote = this.quote();
    const { breakdown } = quote;
    const { rating } = this.options();
    const type = this.businessType();
    return [
      {
        testId: 'base-premium',
        label: 'Base premium',
        amount: formatEuro(breakdown.basePremium),
        working: type
          ? `${formatWorkingNumber(quote.insuredValue)} ÷ 1,000 × ${formatRate(type.ratePerThousand)}`
          : null,
        muted: false,
      },
      {
        testId: 'large-value-loading',
        label: 'Large-value loading',
        amount: formatEuro(breakdown.largeValueLoading),
        working:
          breakdown.largeValueLoading !== 0
            ? `${rating.largeValueLoadingPercent}% of base, value above ${formatEuro(rating.largeValueThreshold)}`
            : null,
        muted: breakdown.largeValueLoading === 0,
      },
      {
        testId: 'minimum-adjustment',
        label: 'Minimum adjustment',
        amount: formatEuro(breakdown.minimumAdjustment),
        working:
          breakdown.minimumAdjustment !== 0
            ? `raised to the ${formatEuro(rating.minimumPremium)} minimum`
            : null,
        muted: breakdown.minimumAdjustment === 0,
      },
    ];
  });
}
