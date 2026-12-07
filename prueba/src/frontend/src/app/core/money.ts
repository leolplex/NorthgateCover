const euros = new Intl.NumberFormat('en-IE', {
  style: 'currency',
  currency: 'EUR',
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

const plainWhole = new Intl.NumberFormat('en-IE', { maximumFractionDigits: 0 });
const plainCents = new Intl.NumberFormat('en-IE', {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

/** Formats an amount as en-IE euros with 2 decimals: 2244 → "€2,244.00". */
export function formatEuro(amount: number): string {
  return euros.format(amount);
}

/**
 * Formats a number inside a calculation's working, without the euro sign: whole numbers as
 * "600,000", anything with cents as "150,000.50".
 */
export function formatWorkingNumber(value: number): string {
  return Number.isInteger(value) ? plainWhole.format(value) : plainCents.format(value);
}

/** Formats an amount without the euro sign, with 2 decimals: 10000 → "10,000.00". */
export function formatAmount(amount: number): string {
  return plainCents.format(amount);
}

/** Formats a rate per 1,000 with 2 decimals: 3.4 → "3.40". */
export function formatRate(rate: number): string {
  return plainCents.format(rate);
}
