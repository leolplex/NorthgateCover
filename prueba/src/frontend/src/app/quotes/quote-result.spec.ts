import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import referenceCases from '../../../../../tests/scenarios/rating-reference-cases.json';
import { BusinessTypeCode, Quote, QuoteOptions } from '../core/api/api-models';
import { formatEuro, formatRate, formatWorkingNumber } from '../core/money';
import { QuoteResult } from './quote-result';

const options: QuoteOptions = {
  today: '2026-12-05',
  startDateMin: '2026-12-05',
  startDateMax: '2027-02-03',
  insuredValueMin: 10000,
  insuredValueMax: 2000000,
  businessNameMaxLength: 200,
  businessTypes: [
    { code: 'OFFICE', name: 'Office', ratePerThousand: 1.2 },
    { code: 'RETAIL_SHOP', name: 'Retail shop', ratePerThousand: 2.1 },
    { code: 'RESTAURANT', name: 'Restaurant', ratePerThousand: 3.4 },
    { code: 'WORKSHOP', name: 'Workshop', ratePerThousand: 4.5 },
  ],
  rating: { largeValueThreshold: 500000, largeValueLoadingPercent: 10, minimumPremium: 150 },
  reviewThreshold: 1000000,
};

/** US1-AS2: Restaurant, 600,000.00 → 2,040.00 + 204.00 = 2,244.00; US1-AS5: from 2027-01-15. */
const restaurant: Quote = {
  reference: 'Q-000042',
  businessName: 'Casa Lucía',
  businessType: 'RESTAURANT',
  insuredValue: 600000,
  startDate: '2027-01-15',
  termEndDate: '2028-01-14',
  breakdown: {
    basePremium: 2040,
    largeValueLoading: 204,
    minimumAdjustment: 0,
    annualPremium: 2244,
  },
  createdOn: '2026-12-05',
  validUntil: '2027-01-04',
  review: {
    needed: false,
    threshold: null,
    decision: null,
    reviewerName: null,
    reviewedOn: null,
    reason: null,
  },
};

/** US1-AS3: Office, 100,000.00 → 120.00 raised by 30.00 to the 150.00 minimum. */
const smallOffice: Quote = {
  ...restaurant,
  reference: 'Q-000043',
  businessName: 'Small Office',
  businessType: 'OFFICE',
  insuredValue: 100000,
  breakdown: { basePremium: 120, largeValueLoading: 0, minimumAdjustment: 30, annualPremium: 150 },
};

describe('QuoteResult, the quote document (R-14)', () => {
  let fixture: ComponentFixture<QuoteResult>;

  async function render(quote: Quote): Promise<HTMLElement> {
    fixture.componentRef.setInput('quote', quote);
    fixture.componentRef.setInput('options', options);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  /** Text of an element, with runs of whitespace collapsed as a reader sees them. */
  function text(root: HTMLElement, testId: string): string {
    const element = root.querySelector(`[data-testid="${testId}"]`);
    return element?.textContent?.replace(/\s+/g, ' ').trim() ?? '';
  }

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [QuoteResult],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    fixture = TestBed.createComponent(QuoteResult);
  });

  it('FR-008 US1-AS1 shows the reference in the monospaced style and the issue date', async () => {
    const root = await render(restaurant);

    const reference = root.querySelector('[data-testid="reference"]');
    expect(reference?.textContent?.trim()).toBe('Q-000042');
    expect(reference?.classList).toContain('mono');
    expect(text(root, 'issued')).toBe('05 Dec 2026');
    // The quote is a heading, so screen-reader users find it among the page's headings.
    const heading = root.querySelector('h2');
    expect(heading?.textContent?.replace(/\s+/g, ' ').trim()).toBe('Quote Q-000042');
    expect(root.querySelector('article')?.getAttribute('aria-labelledby')).toBe(heading?.id);
  });

  it('FR-004 FR-005 shows the business, its type with the rate per 1,000 from the options, and the insured value', async () => {
    const root = await render(restaurant);

    expect(text(root, 'business-name')).toBe('Casa Lucía');
    expect(text(root, 'business-type')).toBe('Restaurant · 3.40');
    expect(text(root, 'insured-value')).toBe('€600,000.00');
  });

  it('FR-003 US1-AS2 RC-02 the table shows each line with its working, adding up to the premium', async () => {
    const root = await render(restaurant);

    expect(root.querySelector('table caption')?.textContent?.trim()).toBe(
      'How the premium is built',
    );
    expect(text(root, 'base-premium')).toBe('€2,040.00');
    expect(text(root, 'base-premium-working')).toBe('600,000 ÷ 1,000 × 3.40');
    expect(text(root, 'large-value-loading')).toBe('€204.00');
    expect(text(root, 'large-value-loading-working')).toBe('10% of base, value above €500,000.00');
    expect(text(root, 'minimum-adjustment')).toBe('€0.00');
    expect(root.querySelector('[data-testid="minimum-adjustment-working"]')).toBeNull();
    expect(text(root, 'annual-premium')).toBe('€2,244.00');
    expect(text(root, 'annual-premium-headline')).toBe('€2,244.00');
  });

  it('FR-003 US1-AS3 RC-03 a premium raised to the minimum says so, and shows no loading working', async () => {
    const root = await render(smallOffice);

    expect(text(root, 'base-premium-working')).toBe('100,000 ÷ 1,000 × 1.20');
    expect(root.querySelector('[data-testid="large-value-loading-working"]')).toBeNull();
    expect(text(root, 'minimum-adjustment')).toBe('€30.00');
    expect(text(root, 'minimum-adjustment-working')).toBe('raised to the €150.00 minimum');
    expect(text(root, 'annual-premium')).toBe('€150.00');
  });

  it('FR-005 the working keeps the cents of an insured value that has them', async () => {
    const root = await render({ ...smallOffice, insuredValue: 150000.5 });

    expect(text(root, 'base-premium-working')).toBe('150,000.50 ÷ 1,000 × 1.20');
  });

  it('FR-002 FR-004 RC-02 RC-03 the working follows the options, so no rate or rating parameter is hard-coded', async () => {
    fixture.componentRef.setInput('options', {
      ...options,
      businessTypes: options.businessTypes.map((type) =>
        type.code === 'OFFICE' ? { ...type, ratePerThousand: 3.75 } : type,
      ),
      rating: { largeValueThreshold: 750000, largeValueLoadingPercent: 15, minimumPremium: 200 },
    });
    // Made-up parameters: the amounts are only shown, the working must follow the options.
    fixture.componentRef.setInput('quote', {
      ...smallOffice,
      breakdown: {
        basePremium: 375,
        largeValueLoading: 56.25,
        minimumAdjustment: 10,
        annualPremium: 441.25,
      },
    });
    await fixture.whenStable();
    const root = fixture.nativeElement as HTMLElement;

    expect(text(root, 'business-type')).toBe('Office · 3.75');
    expect(text(root, 'base-premium-working')).toBe('100,000 ÷ 1,000 × 3.75');
    expect(text(root, 'large-value-loading-working')).toBe('15% of base, value above €750,000.00');
    expect(text(root, 'minimum-adjustment-working')).toBe('raised to the €200.00 minimum');
  });

  it('FR-009 US1-AS4 shows the date the quote is valid until and how many days that is', async () => {
    expect(text(await render(restaurant), 'valid-until')).toBe('Valid until 04 Jan 2027 · 30 days');
  });

  it('FR-010 US1-AS5 shows the term as a timeline from the start date to the end date', async () => {
    const root = await render(restaurant);

    expect(text(root, 'term-start')).toBe('15 Jan 2027');
    expect(text(root, 'term-end')).toBe('14 Jan 2028');
    // Read aloud or copied, the two dates are joined by a hidden "to".
    expect(text(root, 'term')).toBe('15 Jan 2027 to 14 Jan 2028');
  });

  it('003:US1-AS5 offers Issue policy for the quote just created, without typing its reference', async () => {
    const root = await render(restaurant);

    const action = root.querySelector('app-issue-policy');
    expect(action).not.toBeNull();
    expect(action?.querySelector('button')?.textContent?.trim()).toBe('Issue policy');
  });

  it('003:US3-AS2 003:US3-AS3 shows no issue action for a quote that cannot be issued', async () => {
    fixture.componentRef.setInput('issuable', false);
    const root = await render(restaurant);

    expect(root.querySelector('app-issue-policy')).toBeNull();
  });

  describe('reference cases from tests/scenarios/rating-reference-cases.json', () => {
    it.each(referenceCases.cases.map((rc) => [rc.id, rc] as const))(
      'FR-003 %s shows each line, a working only on lines that are not zero, and the total',
      async (_id, rc) => {
        const type = options.businessTypes.find((t) => t.code === rc.businessType)!;
        const root = await render({
          ...restaurant,
          businessType: rc.businessType as BusinessTypeCode,
          insuredValue: rc.insuredValue,
          breakdown: {
            basePremium: rc.basePremium,
            largeValueLoading: rc.largeValueLoading,
            minimumAdjustment: rc.minimumAdjustment,
            annualPremium: rc.annualPremium,
          },
        });

        expect(text(root, 'base-premium')).toBe(formatEuro(rc.basePremium));
        expect(text(root, 'base-premium-working')).toBe(
          `${formatWorkingNumber(rc.insuredValue)} ÷ 1,000 × ${formatRate(type.ratePerThousand)}`,
        );
        expect(text(root, 'large-value-loading')).toBe(formatEuro(rc.largeValueLoading));
        expect(root.querySelector('[data-testid="large-value-loading-working"]') !== null).toBe(
          rc.largeValueLoading !== 0,
        );
        expect(text(root, 'minimum-adjustment')).toBe(formatEuro(rc.minimumAdjustment));
        expect(root.querySelector('[data-testid="minimum-adjustment-working"]') !== null).toBe(
          rc.minimumAdjustment !== 0,
        );
        expect(text(root, 'annual-premium')).toBe(formatEuro(rc.annualPremium));
      },
    );
  });

  describe('008:FR-002 review', () => {
    const large: Quote = {
      ...restaurant,
      insuredValue: 1200000,
      review: {
        needed: true,
        threshold: 1000000,
        decision: null,
        reviewerName: null,
        reviewedOn: null,
        reason: null,
      },
    };

    it('008:US1-AS1 a quote that needs review says why', async () => {
      const root = await render(large);

      expect(text(root, 'review')).toBe(
        'Needs review: the insured value 1,200,000.00 is 1,000,000.00 or more.',
      );
    });

    it('008:US1-AS2 a quote that does not need review says nothing about it', async () => {
      const root = await render(restaurant);

      expect(root.querySelector('[data-testid="review"]')).toBeNull();
    });

    it('008:US2-AS2 an approval shows who and when', async () => {
      const root = await render({
        ...large,
        review: {
          ...large.review,
          decision: 'APPROVED',
          reviewerName: 'Ana Garcia',
          reviewedOn: '2026-12-05',
        },
      });

      expect(text(root, 'review')).toBe('Approved by Ana Garcia on 05 Dec 2026');
    });

    it('008:US2-AS3 a decline shows who and why', async () => {
      const root = await render({
        ...large,
        review: {
          ...large.review,
          decision: 'DECLINED',
          reviewerName: 'Ana Garcia',
          reviewedOn: '2026-12-05',
          reason: 'Value not supported',
        },
      });

      expect(text(root, 'review')).toBe('Declined by Ana Garcia: Value not supported');
    });
  });
});
