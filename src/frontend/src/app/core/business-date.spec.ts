import { displayBusinessDate, formatBusinessDate, parseBusinessDate } from './business-date';

describe('business dates', () => {
  it.each([
    ['2026-12-05', '05 Dec 2026'],
    ['2027-01-04', '04 Jan 2027'],
    ['2027-09-30', '30 Sep 2027'],
    ['2028-02-29', '29 Feb 2028'],
  ])('FR-006 FR-009 FR-010 shows %s as %s, the same in every browser locale', (value, shown) => {
    expect(displayBusinessDate(value)).toBe(shown);
  });

  it('FR-006 EC-008 round-trips a business date without a time-zone shift', () => {
    expect(formatBusinessDate(parseBusinessDate('2026-12-31'))).toBe('2026-12-31');
  });
});
