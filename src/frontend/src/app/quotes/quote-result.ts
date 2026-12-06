import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Quote } from '../core/api/api-models';
import { formatEuro } from '../core/money';

interface BreakdownLine {
  testId: string;
  label: string;
  amount: string;
  total: boolean;
}

/** A priced quote: reference, breakdown that adds up, term and validity (US1). */
@Component({
  selector: 'app-quote-result',
  templateUrl: './quote-result.html',
  styleUrl: './quote-result.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class QuoteResult {
  readonly quote = input.required<Quote>();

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
