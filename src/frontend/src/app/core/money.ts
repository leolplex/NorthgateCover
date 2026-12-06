const euros = new Intl.NumberFormat('en-IE', {
  style: 'currency',
  currency: 'EUR',
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

/** Formats an amount as en-IE euros with 2 decimals: 2244 → "€2,244.00". */
export function formatEuro(amount: number): string {
  return euros.format(amount);
}
