import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Quote, QuoteOptions } from '../core/api/api-models';
import { displayBusinessDate } from '../core/business-date';
import { formatEuro, formatRate } from '../core/money';

interface BreakdownLine {
  testId: string;
  label: string;
  amount: string;
  total: boolean;
}

/**
 * A priced quote laid out as a document (US1, research R-14): reference and issue date, what
 * was insured, a breakdown that adds up with each line's working, validity and term. Rates
 * and rating parameters come from the options, never from the browser (plan: Constraints).
 */
@Component({
  selector: 'app-quote-result',
  templateUrl: './quote-result.html',
  styleUrl: './quote-result.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class QuoteResult {
  readonly quote = input.required<Quote>();
  readonly options = input.required<QuoteOptions>();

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

  protected readonly lines = computed<BreakdownLine[]>(() => {
    const b = this.quote().breakdown;
    return [
      {
        testId: 'base-premium',
        label: 'Base premium',
        amount: formatEuro(b.basePremium),
        total: false,
      },
      {
        testId: 'large-value-loading',
        label: 'Large-value loading',
        amount: formatEuro(b.largeValueLoading),
        total: false,
      },
      {
        testId: 'minimum-adjustment',
        label: 'Minimum premium adjustment',
        amount: formatEuro(b.minimumAdjustment),
        total: false,
      },
      {
        testId: 'annual-premium',
        label: 'Annual premium',
        amount: formatEuro(b.annualPremium),
        total: true,
      },
    ];
  });
}
