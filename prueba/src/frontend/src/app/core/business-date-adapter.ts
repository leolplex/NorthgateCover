import { Injectable, Provider } from '@angular/core';
import {
  DateAdapter,
  MAT_DATE_FORMATS,
  MAT_DATE_LOCALE,
  MAT_NATIVE_DATE_FORMATS,
  MatDateFormats,
  NativeDateAdapter,
} from '@angular/material/core';

/** The text format of a date field, as the app writes dates: day, month, year. */
const FIELD_FORMAT = 'dd/mm/yyyy';

const DAY_MONTH_YEAR = /^(\d{1,2})\/(\d{1,2})\/(\d{4})$/;

/**
 * The native adapter, except that a date field reads and shows dd/mm/yyyy (011 research R-4):
 * NativeDateAdapter parses with Date.parse, which reads 01/03/2027 as 3 January. Calendar
 * labels (month names, weekdays) still come from the native adapter in the en-IE locale.
 */
@Injectable()
export class BusinessDateAdapter extends NativeDateAdapter {
  override parse(value: unknown, parseFormat?: unknown): Date | null {
    if (typeof value !== 'string') {
      return super.parse(value, parseFormat);
    }
    const text = value.trim();
    if (text === '') {
      return null;
    }
    const match = DAY_MONTH_YEAR.exec(text);
    if (!match) {
      return this.invalid();
    }
    const [day, month, year] = [Number(match[1]), Number(match[2]), Number(match[3])];
    const date = new Date(year, month - 1, day);
    const exists =
      date.getFullYear() === year && date.getMonth() === month - 1 && date.getDate() === day;
    return exists ? date : this.invalid();
  }

  override format(date: Date, displayFormat: object | string): string {
    if (displayFormat !== FIELD_FORMAT) {
      return super.format(date, displayFormat as object);
    }
    if (!this.isValid(date)) {
      throw Error('BusinessDateAdapter: cannot format an invalid date.');
    }
    return `${pad(date.getDate())}/${pad(date.getMonth() + 1)}/${date.getFullYear()}`;
  }
}

const BUSINESS_DATE_FORMATS: MatDateFormats = {
  parse: { dateInput: FIELD_FORMAT },
  display: { ...MAT_NATIVE_DATE_FORMATS.display, dateInput: FIELD_FORMAT },
};

/** The date adapter, formats and en-IE locale for any component with a date picker. */
export function provideBusinessDateAdapter(): Provider[] {
  return [
    { provide: DateAdapter, useClass: BusinessDateAdapter },
    { provide: MAT_DATE_FORMATS, useValue: BUSINESS_DATE_FORMATS },
    { provide: MAT_DATE_LOCALE, useValue: 'en-IE' },
  ];
}

function pad(n: number): string {
  return String(n).padStart(2, '0');
}
