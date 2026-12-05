import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { BusinessTypeCode, CreateQuoteRequest, QuoteOptions } from '../core/api/api-models';
import { formatBusinessDate, parseBusinessDate } from '../core/business-date';

/** The quote form. Business types and limits come from the API (GET /api/quote-options). */
@Component({
  selector: 'app-quote-form',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
  ],
  providers: [provideNativeDateAdapter()],
  templateUrl: './quote-form.html',
  styleUrl: './quote-form.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class QuoteForm {
  readonly options = input.required<QuoteOptions>();
  readonly busy = input(false);
  readonly submitted = output<CreateQuoteRequest>();

  readonly form = new FormGroup({
    businessName: new FormControl<string | null>(null),
    businessType: new FormControl<BusinessTypeCode | null>(null),
    insuredValue: new FormControl<number | null>(null),
    startDate: new FormControl<Date | null>(null),
  });

  protected readonly minDate = computed(() => parseBusinessDate(this.options().startDateMin));
  protected readonly maxDate = computed(() => parseBusinessDate(this.options().startDateMax));

  protected submit(): void {
    const value = this.form.getRawValue();
    this.submitted.emit({
      businessName: value.businessName,
      businessType: value.businessType,
      insuredValue: value.insuredValue,
      startDate: value.startDate ? formatBusinessDate(value.startDate) : null,
    });
  }
}
