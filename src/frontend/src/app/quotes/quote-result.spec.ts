import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Quote } from '../core/api/api-models';
import { QuoteResult } from './quote-result';

const restaurant: Quote = {
  reference: 'Q-000042',
  businessName: 'Bistro',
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

describe('QuoteResult', () => {
  let fixture: ComponentFixture<QuoteResult>;

  async function render(quote: Quote): Promise<HTMLElement> {
    fixture.componentRef.setInput('quote', quote);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  function text(root: HTMLElement, testId: string): string {
    return root.querySelector(`[data-testid="${testId}"]`)?.textContent?.trim() ?? '';
  }

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [QuoteResult] }).compileComponents();
    fixture = TestBed.createComponent(QuoteResult);
  });

  it('FR-008 shows the quote reference', async () => {
    expect(text(await render(restaurant), 'reference')).toBe('Q-000042');
  });

  it('FR-003 US1-AS2 shows the four breakdown lines in en-IE euros', async () => {
    const root = await render(restaurant);

    expect(text(root, 'base-premium')).toBe('€2,040.00');
    expect(text(root, 'large-value-loading')).toBe('€204.00');
    expect(text(root, 'minimum-adjustment')).toBe('€0.00');
    expect(text(root, 'annual-premium')).toBe('€2,244.00');
  });

  it('FR-003 US1-AS1 US1-AS3 shows the lines that add up to the annual premium', async () => {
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

  it('FR-010 US1-AS5 shows the term', async () => {
    expect(text(await render(restaurant), 'term')).toBe('2027-01-15 to 2028-01-14');
  });

  it('FR-009 US1-AS4 shows the date the quote is valid until', async () => {
    expect(text(await render(restaurant), 'valid-until')).toBe('2027-01-04');
  });
});
