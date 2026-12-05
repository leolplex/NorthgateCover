import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HarnessLoader } from '@angular/cdk/testing';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { MatButtonHarness } from '@angular/material/button/testing';
import { MatDatepickerInputHarness } from '@angular/material/datepicker/testing';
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
  businessTypes: [
    { code: 'OFFICE', name: 'Office', ratePerThousand: 1.2 },
    { code: 'RETAIL_SHOP', name: 'Retail shop', ratePerThousand: 2.1 },
    { code: 'RESTAURANT', name: 'Restaurant', ratePerThousand: 3.4 },
    { code: 'WORKSHOP', name: 'Workshop', ratePerThousand: 4.5 },
  ],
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
});
