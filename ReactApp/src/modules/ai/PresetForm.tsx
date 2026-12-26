import React, { useState } from 'react';
import type { AiFunctionInfo } from './aiService';
import { toDateInput } from '../../utils/localDate';

interface Props {
  info: AiFunctionInfo;
  busy: boolean;
  onRun: (args: Record<string, string>, label: string) => void;
}

const periods = (): { label: string; from: string; to: string }[] => {
  const now = new Date();
  const y = now.getFullYear();
  const m = now.getMonth();
  const d = now.getDate();
  const on = (year: number, month: number, date: number) => toDateInput(new Date(year, month, date));
  const monday = d - ((now.getDay() + 6) % 7);
  const today = on(y, m, d);
  return [
    { label: 'Today', from: today, to: today },
    { label: 'Yesterday', from: on(y, m, d - 1), to: on(y, m, d - 1) },
    { label: 'This week', from: on(y, m, monday), to: today },
    { label: 'This month', from: on(y, m, 1), to: today },
    { label: 'Last month', from: on(y, m - 1, 1), to: on(y, m, 0) },
    { label: 'This year', from: on(y, 0, 1), to: today },
  ];
};

/** The first choice of each is what runs when nothing is picked. */
const views: Record<string, { value: string; label: string }[]> = {
  GetInventory: [
    { value: 'summary', label: 'Summary' },
    { value: 'out', label: 'Out of stock' },
    { value: 'reorder', label: 'Running out' },
    { value: 'notSelling', label: 'Not selling' },
  ],
  GetCustomerInsights: [
    { value: 'top', label: 'Top buyers' },
    { value: 'frequent', label: 'Most visits' },
    { value: 'inactive', label: 'Not buying lately' },
    { value: 'new', label: 'New customers' },
    { value: 'payments', label: 'Payments received' },
  ],
  GetRestaurantSales: [
    { value: 'table', label: 'By table' },
    { value: 'waiter', label: 'By waiter' },
    { value: 'kitchen', label: 'Kitchen items' },
  ],
  GetMedicineStock: [
    { value: 'expiry', label: 'Expiry' },
    { value: 'batches', label: 'Batches' },
    { value: 'fast', label: 'Fast moving' },
  ],
  GetPurchases: [
    { value: 'suppliers', label: 'By supplier' },
    { value: 'products', label: 'By product' },
    { value: 'priceChanges', label: 'Price changes' },
  ],
};

/** What the box asks for when a button needs a name. */
const nameHints: Record<string, string> = {
  GetProductInfo: 'Item name, code or category',
  GetAccountLedger: 'Account name, e.g. Cash',
  GetPartyLedger: 'Customer or supplier name',
};

const inputClass =
  'min-w-0 w-full rounded-full border border-gray-300 px-4 py-2 text-base focus:border-blue-500 focus:outline-none sm:text-sm';
const chipClass = 'min-h-[36px] rounded-full border border-gray-300 px-3 text-sm hover:bg-gray-50 disabled:opacity-50';

/** What a quick button still needs before it can run: a period, or a name. */
const PresetForm: React.FC<Props> = ({ info, busy, onRun }) => {
  const [text, setText] = useState('');
  const [order, setOrder] = useState('top');
  const [groupBy, setGroupBy] = useState('');
  const [view, setView] = useState('');
  const [type, setType] = useState('customer');
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const has = (name: string) => info.parameters.some((p) => p.name === name);

  // Stock is as it is now, so there is no period to choose: each view runs at once.
  if (!has('from') && has('view')) {
    return (
      <div className="flex flex-wrap gap-2">
        {(views[info.name] ?? []).map((choice) => (
          <button key={choice.value} type="button" disabled={busy} className={chipClass} onClick={() => onRun({ view: choice.value }, `${info.label} · ${choice.label}`)}>
            {choice.label}
          </button>
        ))}
      </div>
    );
  }

  if (!has('from')) {
    const parameter = info.parameters[0];
    return (
      <form
        className="flex gap-2"
        onSubmit={(event) => {
          event.preventDefault();
          if (text.trim() && !busy) onRun({ [parameter.name]: text.trim() }, `${info.label}: ${text.trim()}`);
        }}
      >
        <input
          autoFocus
          dir="auto"
          value={text}
          onChange={(event) => setText(event.target.value)}
          maxLength={100}
          placeholder={nameHints[info.name] ?? 'Customer name, phone or code'}
          aria-label={nameHints[info.name] ?? 'Customer name, phone or code'}
          className={inputClass}
        />
        <button type="submit" disabled={busy || !text.trim()} className="min-h-[40px] rounded-full bg-blue-600 px-4 text-sm font-medium text-white disabled:opacity-50">
          Show
        </button>
      </form>
    );
  }

  const run = (start: string, end: string, label: string) => {
    const args: Record<string, string> = { from: start, to: end };
    const named = info.parameters.find((p) => p.required);
    if (named) {
      if (!text.trim()) return;
      args[named.name] = text.trim();
    }
    if (has('type')) args.type = type;
    if (has('product') && text.trim()) args.product = text.trim();
    if (has('order')) args.order = order;
    if (groupBy) args.groupBy = groupBy;
    if (view) args.view = view;
    const viewLabel = views[info.name]?.find((choice) => choice.value === view)?.label;
    onRun(args, [info.label, label, args.product, named && args[named.name], args.order === 'bottom' ? 'lowest' : '', args.groupBy && `by ${args.groupBy}`, viewLabel].filter(Boolean).join(' · '));
  };

  return (
    <div className="space-y-2">
      {info.parameters.some((p) => p.required) && (
        <div className="flex gap-2">
          <input
            autoFocus
            dir="auto"
            value={text}
            onChange={(event) => setText(event.target.value)}
            maxLength={100}
            placeholder={nameHints[info.name]}
            aria-label={nameHints[info.name]}
            className={inputClass}
          />
          {has('type') && (
            <select value={type} onChange={(event) => setType(event.target.value)} aria-label="Customer or supplier" className="shrink-0 rounded-full border border-gray-300 bg-white px-3 text-base sm:text-sm">
              <option value="customer">Customer</option>
              <option value="supplier">Supplier</option>
            </select>
          )}
        </div>
      )}
      {has('product') && (
        <div className="flex gap-2">
          <input
            dir="auto"
            value={text}
            onChange={(event) => setText(event.target.value)}
            maxLength={100}
            placeholder="Item name (optional)"
            aria-label="Item name"
            className={inputClass}
          />
          {has('order') && <select
            value={order}
            onChange={(event) => setOrder(event.target.value)}
            aria-label="Order"
            className="shrink-0 rounded-full border border-gray-300 bg-white px-3 text-base sm:text-sm"
          >
            <option value="top">Top selling</option>
            <option value="bottom">Least selling</option>
          </select>}
        </div>
      )}
      {info.name === 'GetSalesBreakdown' && (
        <select
          value={groupBy}
          onChange={(event) => setGroupBy(event.target.value)}
          aria-label="Split by"
          className={`${inputClass} bg-white`}
        >
          <option value="">By time (automatic)</option>
          <option value="payment">Cash, card and credit</option>
          <option value="category">By category</option>
          <option value="customer">Top customers</option>
          <option value="cashier">By cashier</option>
          <option value="weekday">By weekday</option>
        </select>
      )}
      {has('view') && (
        <select value={view} onChange={(event) => setView(event.target.value)} aria-label="Show" className={`${inputClass} bg-white`}>
          {(views[info.name] ?? []).map((choice) => (
            <option key={choice.value} value={choice.value}>{choice.label}</option>
          ))}
        </select>
      )}
      <div className="flex flex-wrap gap-2">
        {periods().map((period) => (
          <button key={period.label} type="button" disabled={busy} className={chipClass} onClick={() => run(period.from, period.to, period.label)}>
            {period.label}
          </button>
        ))}
      </div>
      <form
        className="flex items-center gap-1"
        onSubmit={(event) => {
          event.preventDefault();
          if (from && to && !busy) run(from, to, `${from} to ${to}`);
        }}
      >
        <input type="date" value={from} max={to || undefined} onChange={(e) => setFrom(e.target.value)} aria-label="From date" className="min-w-0 flex-1 rounded-lg border border-gray-300 px-2 py-1.5 text-base sm:text-sm" />
        <input type="date" value={to} min={from || undefined} onChange={(e) => setTo(e.target.value)} aria-label="To date" className="min-w-0 flex-1 rounded-lg border border-gray-300 px-2 py-1.5 text-base sm:text-sm" />
        <button type="submit" disabled={busy || !from || !to} className="min-h-[36px] shrink-0 rounded-full bg-blue-600 px-3 text-sm font-medium text-white disabled:opacity-50">
          Show
        </button>
      </form>
    </div>
  );
};

export default PresetForm;
