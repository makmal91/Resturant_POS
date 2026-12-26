import React, { useState } from 'react';
import type { AiFunctionResult } from './aiService';
import BarList from './BarList';

interface Props {
  name: string;
  result: AiFunctionResult;
  onPickCustomer: (code: string) => void;
}

const amount = (value: unknown) => Number(value ?? 0).toLocaleString(undefined, { maximumFractionDigits: 2 });

interface LowStockRow {
  product: string;
  variant?: string | null;
  warehouse: string;
  quantity: number;
  alertLevel: number;
}

const Line: React.FC<{ label: string; value: unknown }> = ({ label, value }) => (
  <div className="flex justify-between gap-4">
    <dt className="min-w-0 break-words text-gray-600">{label}</dt>
    <dd className="shrink-0">{amount(value)}</dd>
  </div>
);

/** How a figure moved against the earlier period. For money spent, pass goodWhenUp false. */
const count = (value: unknown, one: string, many = `${one}s`) => `${amount(value)} ${Number(value) === 1 ? one : many}`;

const Change: React.FC<{ percent: unknown; from: unknown; to: unknown; value: unknown; badWhenUp?: boolean }> = ({ percent, from, to, value, badWhenUp }) =>
  // An earlier period without any figure says nothing.
  typeof percent !== 'number' && !Number(value) ? null : (
  <p className="mt-1 text-xs text-gray-500">
    {typeof percent === 'number' && (
      <span className={`font-medium ${(badWhenUp ? percent > 0 : percent < 0) ? 'text-red-600' : 'text-green-700'}`}>
        {percent < 0 ? '\u25BC' : '\u25B2'} {amount(Math.abs(percent))}%{' '}
      </span>
    )}
    vs {amount(value)} ({from === to ? String(from) : `${from} to ${to}`})
  </p>
);

/** The main figures of an answer, side by side. */
const Stats: React.FC<{ items: { label: string; value: unknown; tone?: 'good' | 'bad' }[] }> = ({ items }) => (
  <dl className="mt-1 grid grid-cols-2 gap-2">
    {items.map((item, index) => (
      // An odd last tile takes the whole row.
      <div key={item.label} className={`rounded-xl bg-gray-50 px-3 py-2 ${items.length % 2 && index === items.length - 1 ? 'col-span-2' : ''}`}>
        <dt className="text-xs text-gray-500">{item.label}</dt>
        <dd className={`break-words text-base font-semibold ${item.tone === 'bad' ? 'text-red-600' : item.tone === 'good' ? 'text-green-700' : 'text-gray-900'}`}>
          {amount(item.value)}
        </dd>
      </div>
    ))}
  </dl>
);

type Row = { name: string; note?: string; value?: number | null };
type Order = 'name' | 'high' | 'low' | null;

/** A list of names, each with a figure and an optional second line. Longer lists can be re-ordered. */
const Rows: React.FC<{ rows: Row[] }> = ({ rows }) => {
  const [order, setOrder] = useState<Order>(null);
  if (rows.length === 0) return <p className="text-gray-500">Nothing to show.</p>;

  const sorted = order
    ? [...rows].sort((a, b) =>
        order === 'name' ? a.name.localeCompare(b.name) : (order === 'high' ? -1 : 1) * ((a.value ?? 0) - (b.value ?? 0)))
    : rows;
  const header = 'min-h-[32px] px-1 text-xs font-medium hover:text-blue-700';

  return (
    <>
      {rows.length > 3 && rows.some((row) => typeof row.value === 'number') && (
        <div className="mt-1 flex justify-between gap-3 text-gray-500">
          <button type="button" className={`${header} ${order === 'name' ? 'text-blue-700' : ''}`} onClick={() => setOrder(order === 'name' ? null : 'name')}>
            Sort A-Z
          </button>
          <button type="button" className={`${header} ${order === 'high' || order === 'low' ? 'text-blue-700' : ''}`} onClick={() => setOrder(order === 'high' ? 'low' : 'high')}>
            Amount {order === 'high' ? '\u25BC' : order === 'low' ? '\u25B2' : '\u2195'}
          </button>
        </div>
      )}
      <ul className="mt-1 divide-y divide-gray-200 border-t border-gray-200">
        {sorted.map((row, index) => (
          <li key={index} className="flex justify-between gap-3 py-1">
            <span className="min-w-0 break-words">
              {row.name}
              {row.note && <span className="block text-xs text-gray-500">{row.note}</span>}
            </span>
            {typeof row.value === 'number' && <span className="shrink-0 tabular-nums">{amount(row.value)}</span>}
          </li>
        ))}
      </ul>
    </>
  );
};

const FunctionResultView: React.FC<Props> = ({ name, result, onPickCustomer }) => {
  const [showAll, setShowAll] = useState(false);
  const data = result.data ?? {};

  if (result.status !== 'Ok') {
    const matches = (data.matches ?? []) as { name: string; code: string }[];
    return (
      <div>
        <p>{result.message}</p>
        <p className="mt-1 text-gray-600">{result.messageRomanUrdu}</p>
        {matches.length > 0 && (
          <div className="mt-2 flex flex-wrap gap-2">
            {matches.map((match) => (
              <button
                key={match.code}
                type="button"
                onClick={() => onPickCustomer(match.code)}
                className="min-h-[36px] rounded-lg border border-gray-300 bg-white px-3 text-sm hover:bg-gray-50"
              >
                {match.name} ({match.code})
              </button>
            ))}
          </div>
        )}
      </div>
    );
  }

  const range = data.from ? (data.from === data.to ? String(data.from) : `${data.from} to ${data.to}`) : '';

  const previous = data.previous as Record<string, unknown> | undefined;

  if (name === 'GetSales') {
    return (
      <div>
        <p className="text-gray-600">
          {data.scope === 'mine' ? 'Your sales' : data.scope === 'all branches' ? 'Sales (all branches)' : 'Sales'}
        </p>
        <p className="text-xs text-gray-500">{range}</p>
        <Stats
          items={[
            { label: 'Total sales', value: data.totalSales },
            { label: Number(data.invoiceCount) === 1 ? 'Invoice' : 'Invoices', value: data.invoiceCount },
            { label: 'Average invoice', value: data.averageInvoice },
          ]}
        />
        {previous && (
          <Change percent={data.changePercent} from={previous.from} to={previous.to} value={previous.totalSales} />
        )}
      </div>
    );
  }

  if (name === 'GetSalesBreakdown') {
    const rows = (data.rows ?? []) as { label: string; amount: number }[];
    return (
      <div className="min-w-[13rem]">
        <p className="text-gray-600">Sales by {String(data.groupBy)}</p>
        <p className="text-xs text-gray-500">{range}</p>
        <p className="text-lg font-semibold text-gray-900">{amount(data.total)}</p>
        <p className="mb-2 text-xs text-gray-500">
          {count(data.invoiceCount, 'invoice')} · discount {amount(data.discount)} · tax {amount(data.tax)}
        </p>
        <BarList bars={rows.map((row) => ({ label: row.label, value: row.amount }))} />
      </div>
    );
  }

  if (name === 'GetProfitTrend') {
    const rows = (data.rows ?? []) as { label: string; netProfit: number }[];
    const total = Number(data.totalNetProfit ?? 0);
    return (
      <div className="min-w-[13rem]">
        <p className="text-gray-600">Net profit by {String(data.groupBy)}</p>
        <p className="text-xs text-gray-500">{range}</p>
        <p className={`text-lg font-semibold ${total < 0 ? 'text-red-600' : 'text-green-700'}`}>{amount(total)}</p>
        <p className="mb-2 text-xs text-gray-500">
          Sales {amount(data.totalSales)} · gross {amount(data.totalGrossProfit)} · expenses {amount(data.totalExpenses)}
        </p>
        <BarList bars={rows.map((row) => ({ label: row.label, value: row.netProfit }))} />
      </div>
    );
  }

  if (name === 'GetProfitLoss') {
    const net = Number(data.netProfit ?? 0);
    return (
      <div className="min-w-[13rem]">
        <p className="text-gray-600">Profit / Loss · {String(data.branch)}</p>
        <p className="text-xs text-gray-500">{range}</p>
        <Stats
          items={[
            { label: 'Sales', value: data.revenue },
            { label: 'Cost of goods', value: data.costOfGoodsSold },
            { label: 'Gross profit', value: data.grossProfit },
            { label: 'Expenses', value: data.expenses },
            { label: net < 0 ? 'Net loss' : 'Net profit', value: Math.abs(net), tone: net < 0 ? 'bad' : 'good' },
          ]}
        />
        {((data.expenseBreakdown ?? []) as { name: string; amount: number }[]).length > 0 && (
          <div className="mt-2">
            <p className="mb-1 text-xs text-gray-500">Where expenses went</p>
            <BarList bars={(data.expenseBreakdown as { name: string; amount: number }[]).map((row) => ({ label: row.name, value: row.amount }))} />
          </div>
        )}
        {typeof data.netMarginPercent === 'number' && (
          <p className="mt-1 text-xs text-gray-500">
            Margin: gross {amount(data.grossMarginPercent)}% · net {amount(data.netMarginPercent)}%
          </p>
        )}
        {previous && (
          <Change percent={data.netProfitChangePercent} from={previous.from} to={previous.to} value={previous.netProfit} />
        )}
      </div>
    );
  }

  if (name === 'GetExpenses') {
    const categories = (data.categories ?? []) as { category: string; amount: number; amountBefore?: number }[];
    const largest = (data.largest ?? []) as { date: string; category: string; description: string; amount: number }[];
    return (
      <div className="min-w-[13rem]">
        <p className="text-gray-600">Expenses</p>
        <p className="text-xs text-gray-500">{range}</p>
        <p className="text-lg font-semibold text-gray-900">{amount(data.total)}</p>
        {previous && <Change percent={data.changePercent} from={previous.from} to={previous.to} value={previous.total} badWhenUp />}
        <dl className="space-y-0.5">
          {categories.map((row) => (
            <Line key={row.category} label={row.amountBefore ? `${row.category} (was ${amount(row.amountBefore)})` : row.category} value={row.amount} />
          ))}
        </dl>
        {largest.length > 0 && (
          <>
            <p className="mt-2 font-medium">Largest</p>
            <dl className="space-y-0.5">
              {largest.map((row, index) => (
                <Line key={index} label={`${row.description || row.category} (${row.date})`} value={row.amount} />
              ))}
            </dl>
          </>
        )}
      </div>
    );
  }

  if (name === 'GetProductSales') {
    const items = (data.items ?? []) as { product: string; quantity: number; soldAs?: string | null; amount: number; grossProfit: number; marginPercent?: number | null }[];
    return (
      <div className="min-w-[14rem]">
        <p className="text-gray-600">{data.order === 'bottom' ? 'Least selling items' : 'Item wise sales'}</p>
        <p className="text-xs text-gray-500">{range}</p>
        {items.length === 0 ? (
          <p>No item was sold.</p>
        ) : (
          <ul className="mt-1 divide-y divide-gray-200">
            {items.map((item) => (
              <li key={item.product} className="flex justify-between gap-3 py-1">
                <span className="min-w-0 break-words">
                  {item.product}
                  <span className="block text-xs text-gray-500">Qty {amount(item.quantity)}{item.soldAs ? ` · sold as ${item.soldAs}` : ''}</span>
                </span>
                <span className="shrink-0 text-right">
                  {amount(item.amount)}
                  <span className={`block text-xs ${item.grossProfit < 0 ? 'text-red-600' : 'text-gray-500'}`}>
                    profit {amount(item.grossProfit)}
                    {typeof item.marginPercent === 'number' && ` (${amount(item.marginPercent)}%)`}
                  </span>
                </span>
              </li>
            ))}
          </ul>
        )}
        <p className="mt-1 border-t border-gray-200 pt-1 text-xs text-gray-600">
          Items: {amount(data.matchingProducts)} · total {amount(data.totalAmount)} · profit {amount(data.totalGrossProfit)}
        </p>
      </div>
    );
  }

  if (name === 'GetCustomerCount') {
    return (
      <div>
        <p className="text-gray-600">Total customers</p>
        <p className="text-lg font-semibold text-gray-900">{amount(data.total)}</p>
        <p className="text-gray-600">{amount(data.active)} active</p>
      </div>
    );
  }

  if (name === 'GetAccountBalances') {
    const rows = (data.rows ?? []) as { name: string; debit: number; credit: number; balance: number }[];
    return (
      <div className="min-w-[14rem]">
        <p className="text-gray-600">Trial balance up to {String(data.asOf)}</p>
        <p className="text-xs text-gray-500">
          Debit {amount(data.totalDebit)} · Credit {amount(data.totalCredit)} · {data.isBalanced ? 'balanced' : 'NOT balanced'}
        </p>
        <Rows rows={rows.map((r) => ({ name: r.name, value: r.balance, note: `Dr ${amount(r.debit)} · Cr ${amount(r.credit)}` }))} />
        {Number(data.matching) > rows.length && <p className="text-xs text-gray-500">{rows.length} of {amount(data.matching)} accounts shown.</p>}
      </div>
    );
  }

  if (name === 'GetAccountLedger' || name === 'GetPartyLedger') {
    const entries = (data.entries ?? []) as { date: string; description: string; debit: number; credit: number }[];
    return (
      <div className="min-w-[14rem]">
        <p className="text-gray-600">{String(data.account ?? data.party)}</p>
        <p className="text-xs text-gray-500">{range}</p>
        <dl className="space-y-0.5">
          {name === 'GetAccountLedger' && <Line label="Opening" value={data.opening} />}
          <Line label="Debit" value={data.totalDebit} />
          <Line label="Credit" value={data.totalCredit} />
        </dl>
        <p className="mt-1 flex justify-between gap-4 border-t border-gray-200 pt-1 font-semibold">
          <span>{name === 'GetAccountLedger' ? 'Closing' : 'Balance now'}</span>
          <span>{amount(data.closing ?? data.balance)}</span>
        </p>
        {entries.length > 0 && <p className="mt-2 text-xs text-gray-500">Latest {entries.length} of {amount(data.count)} entries</p>}
        <Rows rows={entries.map((e) => ({ name: e.description, note: `${e.date} · ${e.debit ? 'Dr' : 'Cr'}`, value: e.debit || e.credit }))} />
      </div>
    );
  }

  if (name === 'GetBusinessHealth') {
    const sections = (data.sections ?? []) as { name: string; result: AiFunctionResult }[];
    return (
      <div className="min-w-[14rem] divide-y-2 divide-gray-200">
        {sections.map((section) => (
          <div key={section.name} className="py-2">
            <FunctionResultView name={section.name} result={section.result} onPickCustomer={onPickCustomer} />
          </div>
        ))}
      </div>
    );
  }

  if (name === 'GetSalesForecast') {
    return (
      <div className="min-w-[14rem]">
        <p className="text-gray-600">Estimate for this month</p>
        <p className="text-xs text-gray-500">From {amount(data.daysPassed)} of {amount(data.daysInMonth)} days; an estimate, not a promise.</p>
        <dl className="mt-1 space-y-0.5">
          <Line label="Sales so far" value={data.sales} />
          <Line label="Average per day" value={data.averagePerDay} />
          <Line label="Expected month sales" value={data.projectedSales} />
          <Line label="Expected net profit" value={data.projectedNetProfit} />
          <Line label="Last month sales" value={data.lastMonthSales} />
          <Line label="Last month net profit" value={data.lastMonthNetProfit} />
          {data.breakEvenSales != null && <Line label={`Break-even sales (margin ${amount(data.grossMarginPercent)}%)`} value={data.breakEvenSales} />}
          {data.salesStillNeeded != null && <Line label="Sales still needed this month" value={data.salesStillNeeded} />}
        </dl>
        {data.breakEvenSales == null && <p className="text-xs text-amber-700">Break-even needs sales with a profit margin.</p>}
      </div>
    );
  }

  if (name === 'GetWarnings') {
    const warnings = (data.warnings ?? []) as { title: string; count: number; amount: number; detail: string }[];
    return (
      <div className="min-w-[14rem]">
        <p className="text-gray-600">Things to check</p>
        <p className="text-xs text-gray-500">{range}</p>
        <Rows rows={warnings.map((w) => ({ name: `${w.title}: ${amount(w.count)}`, note: w.detail || undefined, value: w.amount }))} />
      </div>
    );
  }

  if (name === 'GetProductInfo') {
    const rows = (data.rows ?? []) as { name: string; code: string; salePrice: number; wholesalePrice: number; costPrice: number | null; active: boolean }[];
    return (
      <div className="min-w-[14rem]">
        <p className="text-gray-600">{count(data.matching, 'product')} for "{String(data.search)}"</p>
        <Rows rows={rows.map((r) => ({
          name: r.active ? r.name : `${r.name} (inactive)`,
          note: [r.code, r.wholesalePrice ? `wholesale ${amount(r.wholesalePrice)}` : '', r.costPrice != null ? `cost ${amount(r.costPrice)}` : ''].filter(Boolean).join(' · '),
          value: r.salePrice,
        }))} />
      </div>
    );
  }

  if (name === 'GetRestaurantSales') {
    const rows = (data.rows ?? []) as { name: string; count: number; amount: number }[];
    const view = String(data.view);
    return (
      <div className="min-w-[14rem]">
        <p className="text-gray-600">{view === 'waiter' ? 'Sales by waiter' : view === 'kitchen' ? 'Kitchen item sales' : 'Sales by table'}</p>
        <p className="text-xs text-gray-500">{range}</p>
        <Rows rows={rows.map((r) => ({ name: r.name, note: view === 'kitchen' ? `qty ${amount(r.count)}` : count(r.count, 'invoice'), value: r.amount }))} />
      </div>
    );
  }

  if (name === 'GetRestaurantNow') {
    const tables = (data.tables ?? []) as { table: string; waiter: string | null; amount: number }[];
    return (
      <div className="min-w-[14rem]">
        {Boolean(data.showKitchen) && <p>{count(data.kitchenPending, 'kitchen ticket')} not ready today</p>}
        {Boolean(data.showTables) && (
          <>
            <p className="text-gray-600">{count(tables.length, 'open table')}</p>
            <Rows rows={tables.map((t) => ({ name: t.table, note: t.waiter ?? undefined, value: t.amount }))} />
          </>
        )}
      </div>
    );
  }

  if (name === 'GetMedicineStock') {
    const rows = (data.rows ?? []) as { name: string; batch: string | null; expiry: string | null; quantity: number; amount: number }[];
    const view = String(data.view);
    return (
      <div className="min-w-[14rem]">
        <p className="text-gray-600">{view === 'fast' ? 'Fast moving medicines' : view === 'batches' ? 'Batch stock' : 'Expiry'}</p>
        {view === 'fast' && <p className="text-xs text-gray-500">{range}</p>}
        {view === 'expiry' && (
          <dl>
            <Line label={`Expired (${amount(data.expiredBatches)} batches)`} value={data.expiredValue} />
            <Line label={`Expiring soon (${amount(data.nearExpiryBatches)})`} value={data.nearExpiryValue} />
          </dl>
        )}
        <Rows rows={rows.map((r) => ({
          name: r.name,
          note: [r.batch && `batch ${r.batch}`, r.expiry && `expiry ${r.expiry}`, `qty ${amount(r.quantity)}`].filter(Boolean).join(' · '),
          value: r.amount,
        }))} />
      </div>
    );
  }

  if (name === 'GetCashAndBank') {
    const registers = (data.registers ?? []) as {
      name: string; status: string; openedOn: string | null; expectedCash: number | null;
      lastCountedCash: number | null; lastDifference: number | null; lastClosedOn: string | null;
    }[];
    return (
      <div className="min-w-[13rem]">
        <p className="text-gray-600">Cash and bank</p>
        <Stats
          items={[
            { label: 'Cash in hand', value: data.cash, tone: Number(data.cash) < 0 ? 'bad' : undefined },
            { label: 'Bank', value: data.bank, tone: Number(data.bank) < 0 ? 'bad' : undefined },
            { label: 'Total', value: data.total, tone: Number(data.total) < 0 ? 'bad' : undefined },
          ]}
        />
        {registers.map((register) => (
          <div key={register.name} className="mt-2 border-t border-gray-200 pt-1">
            <p className="font-medium">{register.name} · {register.status}</p>
            {register.status === 'Open' ? (
              <dl>
                <Line label={`Expected in drawer (opened ${register.openedOn})`} value={register.expectedCash} />
              </dl>
            ) : register.lastClosedOn ? (
              <dl>
                <Line label={`Counted on ${register.lastClosedOn}`} value={register.lastCountedCash} />
                <Line label="Short (-) or extra" value={register.lastDifference} />
              </dl>
            ) : (
              <p className="text-xs text-gray-500">Not used yet.</p>
            )}
          </div>
        ))}
      </div>
    );
  }

  if (name === 'GetCashFlow') {
    const received = (data.received ?? []) as { kind: string; amount: number }[];
    const paid = (data.paid ?? []) as { kind: string; amount: number }[];
    const days = (data.days ?? []) as { label: string; net: number }[];
    return (
      <div className="min-w-[13rem]">
        <p className="text-gray-600">Cash flow (cash and bank)</p>
        <p className="text-xs text-gray-500">{range}</p>
        <dl className="mt-1 space-y-0.5">
          <Line label="Opening" value={data.opening} />
          <Line label="Money in" value={data.moneyIn} />
          {received.map((row) => (
            <div key={row.kind} className="pl-3 text-xs"><Line label={row.kind} value={row.amount} /></div>
          ))}
          <Line label="Money out" value={data.moneyOut} />
          {paid.map((row) => (
            <div key={row.kind} className="pl-3 text-xs"><Line label={row.kind} value={row.amount} /></div>
          ))}
        </dl>
        <p className="mt-1 flex justify-between gap-4 border-t border-gray-200 pt-1 font-semibold">
          <span>Closing</span>
          <span>{amount(data.closing)}</span>
        </p>
        {(Number(data.registerShortage) > 0 || Number(data.registerExcess) > 0) && (
          <p className="mt-1 text-xs text-amber-700">
            Registers: short {amount(data.registerShortage)} · extra {amount(data.registerExcess)}
          </p>
        )}
        {days.length > 1 && (
          <div className="mt-2">
            <p className="text-xs text-gray-500">Net by day</p>
            <BarList bars={days.map((day) => ({ label: day.label, value: day.net }))} />
          </div>
        )}
      </div>
    );
  }

  if (name === 'GetCustomerInsights') {
    const rows = (data.rows ?? []) as { name: string; amount: number | null; times: number; lastDate: string | null }[];
    const view = String(data.view);
    const title = {
      frequent: 'Customers who came most', inactive: `No purchase in ${amount(data.days)} days`,
      new: 'New customers', payments: 'Payments from customers',
    }[view] ?? 'Top customers';
    return (
      <div className="min-w-[13rem]">
        <p className="text-gray-600">{title}</p>
        {view !== 'inactive' && <p className="text-xs text-gray-500">{range}</p>}
        <p className="text-lg font-semibold text-gray-900">
          {typeof data.total === 'number' ? amount(data.total) : count(data.matching, 'customer')}
        </p>
        {rows.length === 0 ? (
          <p className="text-gray-500">No customer to show.</p>
        ) : (
          <ul className="mt-1 divide-y divide-gray-200 border-t border-gray-200">
            {rows.map((row, index) => (
              <li key={index} className="flex justify-between gap-3 py-1">
                <span className="min-w-0 break-words">
                  {row.name}
                  <span className="block text-xs text-gray-500">
                    {view === 'inactive'
                      ? row.lastDate ? `last bought ${row.lastDate}` : 'never bought'
                      : view === 'new' ? `added ${row.lastDate}` : `${count(row.times, 'time')} · last ${row.lastDate}`}
                  </span>
                </span>
                {row.amount !== null && <span className="shrink-0">{amount(row.amount)}</span>}
              </li>
            ))}
          </ul>
        )}
      </div>
    );
  }

  if (name === 'GetInventory') {
    const items = (data.items ?? []) as { product: string; quantity: number; inUnits?: string[] | null; value: number; sold: number; daysLeft: number | null }[];
    const view = String(data.view);
    const title = { out: 'Out of stock', reorder: 'Running out soon', notSelling: `Not sold in ${amount(data.days)} days` }[view] ?? 'Stock';
    return (
      <div className="min-w-[14rem]">
        <p className="text-gray-600">{title}{data.search ? ` · ${String(data.search)}` : ''}</p>
        {view === 'summary' ? (
          <>
            <p className="text-lg font-semibold text-gray-900">{amount(data.stockValue)}</p>
            <p className="text-xs text-gray-500">
              {amount(data.productsInStock)} in stock · {amount(data.lowStockCount)} low · {amount(data.outOfStockCount)} out
            </p>
            {typeof data.stockValueInBooks === 'number' && (
              <p className="text-xs text-gray-500">In the accounts: {amount(data.stockValueInBooks)}</p>
            )}
          </>
        ) : (
          <p className="text-lg font-semibold text-gray-900">
            {amount(data.matching)} items
            {view === 'notSelling' && <span className="text-sm font-normal text-gray-600"> · worth {amount(data.matchingValue)}</span>}
          </p>
        )}
        {items.length > 0 && (
          <ul className="mt-1 divide-y divide-gray-200 border-t border-gray-200">
            {(showAll ? items : items.slice(0, 10)).map((item, index) => (
              <li key={index} className="flex justify-between gap-3 py-1">
                <span className="min-w-0 break-words">
                  {item.product}
                  <span className="block text-xs text-gray-500">
                    {view === 'reorder' ? `about ${amount(item.daysLeft)} days left` : `sold ${amount(item.sold)} in ${amount(data.days)} days`}
                  </span>
                  {item.inUnits?.map((text) => (
                    <span key={text} className="block text-xs font-medium text-gray-700">= {text}</span>
                  ))}
                </span>
                <span className="shrink-0 text-right">
                  Qty {amount(item.quantity)}
                  <span className="block text-xs text-gray-500">{amount(item.value)}</span>
                </span>
              </li>
            ))}
          </ul>
        )}
        {items.length > 10 && (
          <button type="button" onClick={() => setShowAll((value) => !value)} className="mt-1 min-h-[36px] w-full rounded-full border border-blue-200 text-sm text-blue-700 hover:bg-blue-50">
            {showAll ? 'Show less' : `Show all ${items.length}`}
          </button>
        )}
        {Number(data.matching) > items.length && (
          <p className="mt-1 text-xs text-gray-500">{items.length} of {amount(data.matching)} listed. Search an item by name for the rest.</p>
        )}
        {view === 'reorder' && <p className="mt-1 text-xs text-amber-700">An estimate from recent sales.</p>}
      </div>
    );
  }

  if (name === 'GetStockAdjustments') {
    const types = (data.byType ?? []) as { type: string; loss: number; gain: number }[];
    const losses = (data.topLosses ?? []) as { product: string; quantity: number; loss: number }[];
    return (
      <div className="min-w-[13rem]">
        <p className="text-gray-600">Stock adjustments</p>
        <p className="text-xs text-gray-500">{range} · {count(data.adjustmentCount, 'voucher')}</p>
        <dl className="mt-1 space-y-0.5">
          <Line label="Loss" value={data.totalLoss} />
          <Line label="Gain" value={data.totalGain} />
        </dl>
        {types.length > 0 && (
          <dl className="mt-1 space-y-0.5 border-t border-gray-200 pt-1 text-xs">
            {types.map((row) => (
              <Line key={row.type} label={row.type} value={Number(row.gain) - Number(row.loss)} />
            ))}
          </dl>
        )}
        {losses.length > 0 && (
          <>
            <p className="mt-2 font-medium">Losing most</p>
            <dl className="space-y-0.5">
              {losses.map((row) => (
                <Line key={row.product} label={`${row.product} · qty ${amount(row.quantity)}`} value={row.loss} />
              ))}
            </dl>
          </>
        )}
      </div>
    );
  }

  if (name === 'GetPurchases') {
    const rows = (data.rows ?? []) as {
      name: string; amount: number; purchases?: number; quantity?: number;
      unitCost?: number | null; costBefore?: number | null; costChangePercent?: number | null;
    }[];
    const view = String(data.view);
    return (
      <div className="min-w-[13rem]">
        <p className="text-gray-600">
          {view === 'priceChanges' ? 'Purchase price changes' : view === 'products' ? 'Purchases by product' : 'Purchases by supplier'}
        </p>
        <p className="text-xs text-gray-500">{range}</p>
        <p className="text-lg font-semibold text-gray-900">{amount(data.total)}</p>
        <p className="text-xs text-gray-500">{count(data.purchaseCount, 'purchase')} · on credit {amount(data.creditTotal)}</p>
        {previous && <Change percent={data.changePercent} from={previous.from} to={previous.to} value={previous.total} badWhenUp />}
        <div className="mt-2">
          {view === 'suppliers' ? (
            <BarList bars={rows.map((row) => ({ label: `${row.name} (${row.purchases})`, value: row.amount }))} />
          ) : rows.length === 0 ? (
            <p className="text-gray-500">{view === 'priceChanges' ? 'No price changed.' : 'Nothing was bought.'}</p>
          ) : (
            <ul className="divide-y divide-gray-200">
              {rows.map((row, index) => (
                <li key={index} className="flex justify-between gap-3 py-1">
                  <span className="min-w-0 break-words">
                    {row.name}
                    <span className="block text-xs text-gray-500">
                      {view === 'priceChanges' ? `${amount(row.costBefore)} → ${amount(row.unitCost)}` : `Qty ${amount(row.quantity)} · cost ${amount(row.unitCost)}`}
                    </span>
                  </span>
                  {view === 'priceChanges' ? (
                    <span className={`shrink-0 ${Number(row.costChangePercent) > 0 ? 'text-red-600' : 'text-green-700'}`}>
                      {Number(row.costChangePercent) > 0 ? '\u25B2' : '\u25BC'} {amount(Math.abs(Number(row.costChangePercent)))}%
                    </span>
                  ) : (
                    <span className="shrink-0">{amount(row.amount)}</span>
                  )}
                </li>
              ))}
            </ul>
          )}
        </div>
      </div>
    );
  }

  if (name === 'GetCustomerCredit' || name === 'GetSupplierPayable') {
    const customers = name === 'GetCustomerCredit';
    const top = (data.top ?? []) as { name: string; code: string; balance: number }[];
    const notIncluded = Number(data.openingBalanceNotIncluded ?? 0);
    return (
      <div className="min-w-[13rem]">
        <p className="text-gray-600">
          {customers ? "Customers' credit" : `Payable to suppliers${data.search ? ` · ${String(data.search)}` : ''}`}
        </p>
        <p className="text-lg font-semibold text-gray-900">{amount(customers ? data.totalCredit : data.totalPayable)}</p>
        <p className="text-gray-600">
          {customers
            ? `${count(data.customersOwing, 'customer')} ${Number(data.customersOwing) === 1 ? 'owes' : 'owe'} you`
            : `${amount(data.suppliersOwed)} of ${amount(data.supplierCount)} suppliers to pay`}
        </p>
        {top.length > 0 && (
          <dl className="mt-1 space-y-0.5 border-t border-gray-200 pt-1">
            {top.map((row) => (
              <Line key={row.code} label={row.name} value={row.balance} />
            ))}
          </dl>
        )}
        {Number(data.totalAdvance) > 0 && (
          <p className="mt-1 text-xs text-gray-500">
            {customers ? 'Paid ahead by customers' : 'Paid ahead to suppliers'}: {amount(data.totalAdvance)}
          </p>
        )}
        {((data.unpaidBills ?? []) as unknown[]).length > 0 && (
          <>
            <p className="mt-2 font-medium">Oldest of {count(data.unpaidBillCount, 'unpaid bill')}</p>
            <dl className="space-y-0.5">
              {(data.unpaidBills as { billNo: string; supplier: string; date: string; due: number }[]).map((bill) => (
                <Line key={bill.billNo} label={`${bill.supplier} · ${bill.billNo} · ${bill.date}`} value={bill.due} />
              ))}
            </dl>
          </>
        )}
        {((data.latestPayments ?? []) as unknown[]).length > 0 && (
          <>
            <p className="mt-2 font-medium">Latest payments</p>
            <dl className="space-y-0.5">
              {(data.latestPayments as { supplier: string; date: string; amount: number; method: string }[]).map((payment, index) => (
                <Line key={index} label={`${payment.supplier} · ${payment.date} · ${payment.method}`} value={payment.amount} />
              ))}
            </dl>
          </>
        )}
        {notIncluded !== 0 && (
          <p className="mt-1 text-xs text-amber-700">
            Opening balances of {amount(notIncluded)} are not in the ledger, so they are not counted.
          </p>
        )}
      </div>
    );
  }

  if (name === 'GetCreditAging') {
    const oldest = (data.oldest ?? []) as { name: string; invoiceNo: string; outstanding: number; days: number }[];
    return (
      <div className="min-w-[14rem]">
        <p className="text-gray-600">{data.of === 'suppliers' ? 'Unpaid to suppliers, by age' : "Customers' unpaid invoices, by age"}</p>
        <p className="text-lg font-semibold text-gray-900">{amount(data.total)}</p>
        <dl className="space-y-0.5">
          <Line label="0 to 30 days" value={data.days0To30} />
          <Line label="31 to 60 days" value={data.days31To60} />
          <Line label="61 to 90 days" value={data.days61To90} />
          <Line label="Over 90 days" value={data.daysOver90} />
        </dl>
        {oldest.length > 0 && (
          <>
            <p className="mt-2 font-medium">Oldest of {amount(data.unpaidInvoices)} invoices</p>
            <dl className="space-y-0.5">
              {oldest.map((row) => (
                <Line key={row.invoiceNo} label={`${row.name} · ${row.days} days`} value={row.outstanding} />
              ))}
            </dl>
          </>
        )}
      </div>
    );
  }

  if (name === 'GetLowStock') {
    const items = (data.items ?? []) as LowStockRow[];
    return (
      <div>
        <p className="font-medium">
          {amount(data.lowStockCount)} low stock, {amount(data.outOfStockCount)} out of stock
        </p>
        <ul className="mt-1 divide-y divide-gray-200">
          {items.map((item, index) => (
            <li key={index} className="flex justify-between gap-3 py-1">
              <span className="min-w-0 break-words">
                {item.product}
                {item.variant ? ` (${item.variant})` : ''}
                <span className="block text-xs text-gray-500">{item.warehouse}</span>
              </span>
              <span className="shrink-0 text-right">
                {amount(item.quantity)}
                <span className="block text-xs text-gray-500">alert at {amount(item.alertLevel)}</span>
              </span>
            </li>
          ))}
        </ul>
        {Number(data.lowStockCount) > items.length && (
          <p className="mt-1 text-xs text-gray-500">Showing the lowest {items.length}.</p>
        )}
      </div>
    );
  }

  if (name === 'GetCustomerBalance') {
    return (
      <div>
        <p className="text-gray-600">
          {String(data.customer)} ({String(data.code)})
        </p>
        <p className="text-lg font-semibold text-gray-900">{amount(data.balance)}</p>
        <p className="text-xs text-gray-500">A positive balance is owed to you.</p>
      </div>
    );
  }

  return <pre className="whitespace-pre-wrap break-words text-xs">{JSON.stringify(data, null, 2)}</pre>;
};

export default FunctionResultView;
