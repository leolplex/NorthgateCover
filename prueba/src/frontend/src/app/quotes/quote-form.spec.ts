import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HarnessLoader } from '@angular/cdk/testing';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { MatButtonHarness } from '@angular/material/button/testing';
import { MatDatepickerInputHarness } from '@angular/material/datepicker/testing';
import { MatFormFieldHarness } from '@angular/material/form-field/testing';
import { MatInputHarness } from '@angular/material/input/testing';
import { MatSelectHarness } from '@angular/material/select/testing';
import { CreateQuoteRequest, QuoteOptions } from '../core/api/api-models';
import { QuoteForm } from './quote-form';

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

describe('QuoteForm', () => {
  let fixture: ComponentFixture<QuoteForm>;
  let loader: HarnessLoader;
  let emitted: CreateQuoteRequest[];

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [QuoteForm] }).compileComponents();
    fixture = TestBed.createComponent(QuoteForm);
    fixture.componentRef.setInput('options', options);
    emitted = [];
    fixture.componentInstance.submitted.subscribe((request) => emitted.push(request));
    loader = TestbedHarnessEnvironment.loader(fixture);
    await fixture.whenStable();
  });

  describe('form bar layout (R-14)', () => {
    function root(): HTMLElement {
      return fixture.nativeElement as HTMLElement;
    }

    it('SC-003 (supports; timed by hand in quickstart 9 and 12) the form is a landmark named "Quote details"', () => {
      const form = root().querySelector('form');

      expect(form?.getAttribute('aria-label')).toBe('Quote details');
    });

    it('SC-003 (supports; timed by hand in quickstart 9 and 12) fields come in the order name, type, value, date, then Get quote, also for the keyboard', () => {
      const order = Array.from(
        root().querySelectorAll<HTMLElement>('[formControlName], button[type="submit"]'),
      ).map((el) => el.getAttribute('formControlName') ?? el.textContent?.trim());

      expect(order).toEqual([
        'businessName',
        'businessType',
        'insuredValue',
        'startDate',
        'Get quote',
      ]);
      // DOM order is the tab order only while no element forces its own position.
      expect(
        root().querySelector('[tabindex]:not([tabindex="0"]):not([tabindex="-1"])'),
      ).toBeNull();
    });
  });

  it('008:FR-002 008:US1-AS1 shows the review threshold from the options before submitting', async () => {
    fixture.componentRef.setInput('options', { ...options, reviewThreshold: 500000 });
    await fixture.whenStable();

    const hint = (fixture.nativeElement as HTMLElement).querySelector(
      '[data-testid="review-hint"]',
    );
    expect(hint?.textContent?.replace(/\s+/g, ' ').trim()).toBe(
      'Quotes of €500,000.00 or more need review before a policy can be issued.',
    );
  });

  it('011:US4-AS4 011:FR-011 the review hint is a line of the form card, under the fields, and describes the value', async () => {
    const root = fixture.nativeElement as HTMLElement;
    const form = root.querySelector('form')!;
    const hint = root.querySelector('[data-testid="review-hint"]')!;

    expect(hint.parentElement).toBe(form);
    expect(hint.closest('mat-form-field')).toBeNull();
    expect(form.lastElementChild).toBe(hint);
    expect(
      root.querySelector('input[formControlName="insuredValue"]')?.getAttribute('aria-describedby'),
    ).toContain(hint.id);
  });

  it('011:FR-011 Get quote is the main button', () => {
    const submit = (fixture.nativeElement as HTMLElement).querySelector('button[type="submit"]');

    expect(submit?.hasAttribute('mat-flat-button')).toBe(true);
  });

  it('FR-004 lists the business types from the options', async () => {
    const select = await loader.getHarness(MatSelectHarness);
    await select.open();
    const labels = await Promise.all((await select.getOptions()).map((o) => o.getText()));

    expect(labels).toEqual(['Office', 'Retail shop', 'Restaurant', 'Workshop']);
  });

  it('FR-006 limits the date picker to the start-date window from the options', async () => {
    const date = await loader.getHarness(MatDatepickerInputHarness);

    expect(await date.getMin()).toBe('2026-12-05');
    expect(await date.getMax()).toBe('2027-02-03');
  });

  it('011:US4-AS2 011:FR-011 the start date is typed day/month/year: 15/01/2027 is 15 January', async () => {
    const date = await loader.getHarness(MatDatepickerInputHarness);
    await date.setValue('15/01/2027');
    await date.blur();

    expect(fixture.componentInstance.form.controls.startDate.value).toEqual(new Date(2027, 0, 15));
    expect(await date.getValue()).toBe('15/01/2027');
  });

  it('FR-001 a submit emits the typed request with an ISO start date', async () => {
    await (
      await loader.getHarness(
        MatInputHarness.with({ selector: '[formControlName="businessName"]' }),
      )
    ).setValue('Corner Books');
    const select = await loader.getHarness(MatSelectHarness);
    await select.open();
    await select.clickOptions({ text: 'Retail shop' });
    await (
      await loader.getHarness(
        MatInputHarness.with({ selector: '[formControlName="insuredValue"]' }),
      )
    ).setValue('200000');
    fixture.componentInstance.form.controls.startDate.setValue(new Date(2026, 11, 5));

    await (await loader.getHarness(MatButtonHarness.with({ text: 'Get quote' }))).click();

    expect(emitted).toEqual([
      {
        businessName: 'Corner Books',
        businessType: 'RETAIL_SHOP',
        insuredValue: 200000,
        startDate: '2026-12-05',
      },
    ]);
  });

  describe('field errors (US2)', () => {
    async function errorsOf(label: string): Promise<string[]> {
      const field = await loader.getHarness(MatFormFieldHarness.with({ floatingLabelText: label }));
      return field.getTextErrors();
    }

    async function setInput(control: string, value: string): Promise<void> {
      const input = await loader.getHarness(
        MatInputHarness.with({ selector: `[formControlName="${control}"]` }),
      );
      await input.setValue(value);
      await input.blur();
    }

    async function clickSubmit(): Promise<void> {
      await (await loader.getHarness(MatButtonHarness.with({ text: 'Get quote' }))).click();
    }

    it('EC-010 FR-011 an empty submit shows every required field error and emits nothing', async () => {
      await clickSubmit();

      expect(await errorsOf('Business name')).toEqual(['Enter the business name.']);
      expect(await errorsOf('Business type')).toEqual(['Choose a business type.']);
      expect(await errorsOf('Insured value (€)')).toEqual(['Enter the insured value.']);
      expect(await errorsOf('Start date')).toEqual(['Enter a valid start date.']);
      expect(emitted).toEqual([]);
    });

    it('EC-010 a whitespace name is required and a 201-character name is too long', async () => {
      await setInput('businessName', '   ');
      expect(await errorsOf('Business name')).toEqual(['Enter the business name.']);

      await setInput('businessName', 'a'.repeat(201));
      expect(await errorsOf('Business name')).toEqual([
        'The business name must be 200 characters or fewer.',
      ]);
    });

    it('FR-007 EC-010 the name length limit and its message come from the options', async () => {
      fixture.componentRef.setInput('options', { ...options, businessNameMaxLength: 10 });
      await fixture.whenStable();

      await setInput('businessName', 'a'.repeat(10));
      expect(await errorsOf('Business name')).toEqual([]);

      await setInput('businessName', 'a'.repeat(11));
      expect(await errorsOf('Business name')).toEqual([
        'The business name must be 10 characters or fewer.',
      ]);
    });

    it('FR-005 EC-001 EC-002 the insured value range and its message come from the options', async () => {
      fixture.componentRef.setInput('options', {
        ...options,
        insuredValueMin: 5000,
        insuredValueMax: 50000,
      });
      await fixture.whenStable();
      const range = 'The insured value must be between 5,000.00 and 50,000.00.';

      await setInput('insuredValue', '4999.99');
      expect(await errorsOf('Insured value (€)')).toEqual([range]);

      await setInput('insuredValue', '50000.01');
      expect(await errorsOf('Insured value (€)')).toEqual([range]);

      await setInput('insuredValue', '5000');
      expect(await errorsOf('Insured value (€)')).toEqual([]);
    });

    it('EC-001 EC-002 an insured value outside 10,000.00..2,000,000.00 shows the range', async () => {
      const range = 'The insured value must be between 10,000.00 and 2,000,000.00.';

      await setInput('insuredValue', '9999.99');
      expect(await errorsOf('Insured value (€)')).toEqual([range]);

      await setInput('insuredValue', '2000000.01');
      expect(await errorsOf('Insured value (€)')).toEqual([range]);

      await setInput('insuredValue', '10000');
      expect(await errorsOf('Insured value (€)')).toEqual([]);
    });

    it('EC-003 more than 2 decimals is too precise', async () => {
      await setInput('insuredValue', '150000.005');

      expect(await errorsOf('Insured value (€)')).toEqual([
        'The insured value can have at most 2 decimals.',
      ]);
    });

    it('EC-007 US2-AS2 a start date outside the window names the window', async () => {
      const startDate = fixture.componentInstance.form.controls.startDate;
      startDate.setValue(new Date(2026, 11, 4));
      startDate.markAsTouched();
      await fixture.whenStable();

      expect(await errorsOf('Start date')).toEqual([
        'The start date must be between 2026-12-05 and 2027-02-03.',
      ]);

      startDate.setValue(new Date(2027, 1, 4));
      await fixture.whenStable();
      expect(await errorsOf('Start date')).toEqual([
        'The start date must be between 2026-12-05 and 2027-02-03.',
      ]);
    });

    it('US2-AS1 US2-AS3 a server field error shows its server message on that field', async () => {
      fixture.componentRef.setInput('serverErrors', {
        businessName: 'Enter the business name.',
        insuredValue: 'Server says: out of range.',
      });
      await fixture.whenStable();

      expect(await errorsOf('Business name')).toEqual(['Enter the business name.']);
      expect(await errorsOf('Insured value (€)')).toEqual(['Server says: out of range.']);
    });

    it('US2-AS1 a server error clears once the agent edits the field', async () => {
      fixture.componentRef.setInput('serverErrors', { insuredValue: 'Server says: out of range.' });
      await fixture.whenStable();

      await setInput('insuredValue', '20000');

      expect(await errorsOf('Insured value (€)')).toEqual([]);
    });
  });
});
