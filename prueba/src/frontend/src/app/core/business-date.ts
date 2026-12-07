import { BusinessDate } from './api/api-models';

/**
 * Business dates travel as yyyy-MM-dd text. They map to a local Date at midnight for the
 * date picker, and back without any time-zone shift: the browser never computes "today".
 */
export function parseBusinessDate(value: BusinessDate): Date {
  const [year, month, day] = value.split('-').map(Number);
  return new Date(year, month - 1, day);
}

export function formatBusinessDate(date: Date): BusinessDate {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

/**
 * Shows a business date as "05 Dec 2026". The month names are fixed here rather than taken
 * from Intl, whose short English month varies by locale and engine ("Sep" or "Sept").
 */
export function displayBusinessDate(value: BusinessDate): string {
  const [year, month, day] = value.split('-').map(Number);
  return `${pad(day)} ${MONTHS[month - 1]} ${year}`;
}

/** Whole days from one business date to another, free of daylight-saving shifts. */
export function daysBetween(from: BusinessDate, to: BusinessDate): number {
  const utc = (value: BusinessDate) => {
    const [year, month, day] = value.split('-').map(Number);
    return Date.UTC(year, month - 1, day);
  };
  return Math.round((utc(to) - utc(from)) / 86_400_000);
}

function pad(n: number): string {
  return String(n).padStart(2, '0');
}
