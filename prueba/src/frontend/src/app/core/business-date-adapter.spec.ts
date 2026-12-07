import { TestBed } from '@angular/core/testing';
import { DateAdapter, MAT_DATE_FORMATS, MatDateFormats } from '@angular/material/core';
import { BusinessDateAdapter, provideBusinessDateAdapter } from './business-date-adapter';

describe('011:US4-AS2 BusinessDateAdapter, dates typed and shown day/month/year (research R-4)', () => {
  let adapter: DateAdapter<Date>;
  let formats: MatDateFormats;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideBusinessDateAdapter()] });
    adapter = TestBed.inject(DateAdapter);
    formats = TestBed.inject(MAT_DATE_FORMATS);
  });

  function parse(text: string): Date | null {
    return adapter.parse(text, formats.parse.dateInput);
  }

  it('011:FR-011 is the adapter the app provides', () => {
    expect(adapter).toBeInstanceOf(BusinessDateAdapter);
  });

  it('011:US4-AS2 reads 01/03/2027 as 1 March, not 3 January', () => {
    expect(parse('01/03/2027')).toEqual(new Date(2027, 2, 1));
  });

  it('011:US4-AS2 accepts single-digit day and month and surrounding spaces', () => {
    expect(parse(' 1/3/2027 ')).toEqual(new Date(2027, 2, 1));
  });

  it('011:US4-AS2 a day that does not exist, or text that is not a date, is invalid', () => {
    for (const text of ['31/02/2027', '00/01/2027', '15/13/2027', '2027-03-01', 'soon']) {
      const date = parse(text);
      expect(date === null || !adapter.isValid(date)).toBe(true);
    }
  });

  it('011:US4-AS2 an empty field is no date, so "required" applies', () => {
    expect(parse('')).toBeNull();
    expect(parse('   ')).toBeNull();
  });

  it('011:FR-011 shows a date in the field as dd/mm/yyyy', () => {
    expect(adapter.format(new Date(2027, 2, 1), formats.display.dateInput)).toBe('01/03/2027');
  });

  it('011:FR-011 the start-date window bounds round-trip through the field', () => {
    for (const date of [new Date(2026, 11, 5), new Date(2027, 1, 3)]) {
      expect(parse(adapter.format(date, formats.display.dateInput))).toEqual(date);
    }
  });

  it('011:FR-011 the calendar header keeps its month name', () => {
    expect(adapter.format(new Date(2027, 2, 1), formats.display.monthYearLabel)).toBe('Mar 2027');
  });
});
