import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Quote, QuoteOptions } from '../core/api/api-models';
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
    await TestBed.configureTestingModule({ imports: [QuoteResult] }).compileComponents();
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

  it('FR-003 US1-AS2 shows the four breakdown lines in en-IE euros', async () => {
    const root = await render(restaurant);

    expect(text(root, 'base-premium')).toBe('€2,040.00');
    expect(text(root, 'large-value-loading')).toBe('€204.00');
    expect(text(root, 'minimum-adjustment')).toBe('€0.00');
    expect(text(root, 'annual-premium')).toBe('€2,244.00');
  });

  it('FR-003 US1-AS3 shows the lines that add up to the annual premium', async () => {
    const root = await render({
      ...restaurant,
      businessType: 'OFFICE',
      insuredValue: 100000,
      breakdown: {
        basePremium: 120,
        largeValueLoading: 0,
        minimumAdjustment: 30,
        annualPremium: 150,
      },
    });

    expect(text(root, 'base-premium')).toBe('€120.00');
    expect(text(root, 'minimum-adjustment')).toBe('€30.00');
    expect(text(root, 'annual-premium')).toBe('€150.00');
  });
  it('FR-009 US1-AS4 shows the date the quote is valid until', async () => {
    expect(text(await render(restaurant), 'valid-until')).toBe('2027-01-04');
  });

  it('FR-010 US1-AS5 shows the term', async () => {
    expect(text(await render(restaurant), 'term')).toBe('2027-01-15 to 2028-01-14');
  });
});
