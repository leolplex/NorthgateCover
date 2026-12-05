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
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}
