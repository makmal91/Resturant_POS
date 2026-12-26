import { toDateInput } from '../../utils/localDate';

export const fmt = (n: number) =>
  new Intl.NumberFormat(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(n);

/** Whole-rupee amount (rounded), for totals where paisa are just noise. */
export const fmtRs = (n: number) =>
  new Intl.NumberFormat(undefined, { maximumFractionDigits: 0 }).format(Math.round(n));

export const fmtQty = (n: number) => {
  const abs = Math.abs(n);
  const s = abs % 1 === 0 ? abs.toFixed(0) : abs.toFixed(4).replace(/\.?0+$/, '');
  return n < 0 ? `−${s}` : s;
};

export const formatDate = (value: string) => {
  if (!value) return '—';
  // A time means a stored moment, shown on the user's clock. Midnight means a date that was picked.
  const time = value.split('T')[1];
  const datePart = time && !time.startsWith('00:00:00') ? toDateInput(new Date(value)) : value.slice(0, 10);
  const [year, month, day] = datePart.split('-').map(Number);
  if (!year || !month || !day) return '—';
  return new Date(year, month - 1, day).toLocaleDateString(undefined, {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
  });
};

export const monthStart = () => {
  const d = new Date();
  return toDateInput(new Date(d.getFullYear(), d.getMonth(), 1));
};

export const todayStr = () => toDateInput();
