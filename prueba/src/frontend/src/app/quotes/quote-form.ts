import { ChangeDetectionStrategy, Component, computed, effect, input, output } from '@angular/core';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { BusinessTypeCode, CreateQuoteRequest, QuoteOptions } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { formatBusinessDate, parseBusinessDate } from '../core/business-date';
import { formatAmount, formatEuro } from '../core/money';

export type QuoteField = 'businessName' | 'businessType' | 'insuredValue' | 'startDate';

/** The fields the form shows a server message on; any other goes above the form (010 FR-005). */
export const QUOTE_FIELDS: readonly QuoteField[] = [
  'businessName',
  'businessType',
  'insuredValue',
  'startDate',
];

/** Required after trimming, so a name of spaces is missing (EC-010). */
const trimmedRequired: ValidatorFn = (control: AbstractControl<string | null>) =>
  (control.value ?? '').trim().length === 0 ? { required: true } : null;

/** At most 2 decimals (EC-003), checked on the text so 150000.005 is never rounded away. */
const atMostTwoDecimals: ValidatorFn = (control: AbstractControl<number | null>) => {
  if (control.value === null || control.value === undefined) {
    return null;
  }
  const [, decimals = ''] = String(control.value).split('.');
  return decimals.length > 2 ? { precision: true } : null;
};

/**
 * The quote form. Business types and limits come from the API (GET /api/quote-options).
 * The form checks what it can before submitting, with messages from error-messages.ts, and
 * shows the server's own message for each field the server rejects (FR-011).
 */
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

  protected readonly euro = formatEuro;
  readonly busy = input(false);
  /** Messages from a 400 response, by request field. */
  readonly serverErrors = input<Readonly<Partial<Record<string, string>>>>({});
  readonly submitted = output<CreateQuoteRequest>();

  /** Too long after trimming, against the limit from the options (FR-007, EC-010). */
  private readonly trimmedMaxLength: ValidatorFn = (control: AbstractControl<string | null>) => {
    const length = (control.value ?? '').trim().length;
    // An empty name is trimmedRequired's case; it also runs before the options input is set.
    if (length === 0) {
      return null;
    }
    return length > this.options().businessNameMaxLength ? { maxlength: true } : null;
  };

  private readonly insuredValueRange: ValidatorFn = (control: AbstractControl<number | null>) => {
    if (control.value === null || control.value === undefined) {
      return null;
    }
    const { insuredValueMin, insuredValueMax } = this.options();
    return control.value < insuredValueMin || control.value > insuredValueMax
      ? { range: true }
      : null;
  };

  readonly form = new FormGroup({
    businessName: new FormControl<string | null>(null, [trimmedRequired, this.trimmedMaxLength]),
    businessType: new FormControl<BusinessTypeCode | null>(null, Validators.required),
    insuredValue: new FormControl<number | null>(null, [
      Validators.required,
      this.insuredValueRange,
      atMostTwoDecimals,
    ]),
    startDate: new FormControl<Date | null>(null, Validators.required),
  });

  protected readonly minDate = computed(() => parseBusinessDate(this.options().startDateMin));
  protected readonly maxDate = computed(() => parseBusinessDate(this.options().startDateMax));

  constructor() {
    // Server errors invalidate their field until the agent edits it (validators then rerun).
    effect(() => {
      const errors = this.serverErrors();
      for (const [field, control] of Object.entries(this.form.controls)) {
        const message = errors[field];
        if (message) {
          control.setErrors({ ...(control.errors ?? {}), server: message });
          control.markAsTouched();
        }
      }
    });
  }

  /** The one message to show for a field: the first failing rule, in error-codes.md order. */
  protected errorFor(field: QuoteField): string {
    const errors: ValidationErrors | null = this.form.controls[field].errors;
    if (!errors) {
      return '';
    }
    const server = errors['server'] as string | undefined;
    if (server) {
      return server;
    }
    switch (field) {
      case 'businessName':
        return errors['required']
          ? clientErrorMessage('BUSINESS_NAME_REQUIRED')
          : clientErrorMessage('BUSINESS_NAME_TOO_LONG', {
              businessNameMaxLength: String(this.options().businessNameMaxLength),
            });
      case 'businessType':
        return clientErrorMessage('BUSINESS_TYPE_REQUIRED');
      case 'insuredValue':
        if (errors['required']) {
          return clientErrorMessage('INSURED_VALUE_REQUIRED');
        }
        return errors['range']
          ? clientErrorMessage('INSURED_VALUE_OUT_OF_RANGE', {
              insuredValueMin: formatAmount(this.options().insuredValueMin),
              insuredValueMax: formatAmount(this.options().insuredValueMax),
            })
          : clientErrorMessage('INSURED_VALUE_TOO_PRECISE');
      case 'startDate':
        if (errors['matDatepickerMin'] || errors['matDatepickerMax']) {
          return clientErrorMessage('START_DATE_OUT_OF_WINDOW', {
            startDateMin: this.options().startDateMin,
            startDateMax: this.options().startDateMax,
          });
        }
        return clientErrorMessage('START_DATE_REQUIRED');
    }
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    this.submitted.emit({
      businessName: value.businessName,
      businessType: value.businessType,
      insuredValue: value.insuredValue,
      startDate: value.startDate ? formatBusinessDate(value.startDate) : null,
    });
  }
}
