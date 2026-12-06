import { formatAmount, formatEuro, formatRate, formatWorkingNumber } from './money';

describe('money formats', () => {
  it.each([
    [2244, '€2,244.00'],
    [150, '€150.00'],
    [500000, '€500,000.00'],
  ])('FR-003 shows %d as %s in en-IE euros', (amount, shown) => {
    expect(formatEuro(amount)).toBe(shown);
  });

  it.each([
    [600000, '600,000'],
    [100000, '100,000'],
    [150000.5, '150,000.50'],
    [10000.01, '10,000.01'],
  ])('FR-003 FR-005 writes %d inside a working as %s', (value, shown) => {
    expect(formatWorkingNumber(value)).toBe(shown);
  });

  it.each([
    [10000, '10,000.00'],
    [2000000, '2,000,000.00'],
    [5000.5, '5,000.50'],
  ])('FR-005 writes the limit %d in a message as %s', (amount, shown) => {
    expect(formatAmount(amount)).toBe(shown);
  });

  it.each([
    [3.4, '3.40'],
    [1.2, '1.20'],
    [4.5, '4.50'],
  ])('FR-004 shows the rate per 1,000 %d as %s', (rate, shown) => {
    expect(formatRate(rate)).toBe(shown);
  });
});
