import React, { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import Badge from '../../components/Badge';
import MenuIcon, { type MenuIconKey } from '../../components/MenuIcon';
import { useBranchWriteAccess } from '../../hooks/useBranchWriteAccess';
import { usePermission } from '../../hooks/usePermission';
import { useStockTrackingSettings } from '../../hooks/useUnitVariantSettings';
import { getApiErrorMessage } from '../../services/api';
import { hasBranchContext } from '../../types/permissions';
import {
  dashboardService,
  type DashboardOverviewDto,
  type DashboardPeriodKey,
  type SalesTrendPointDto,
  type ProfitTrendPointDto,
} from './dashboardService';

// ─── Helpers ──────────────────────────────────────────────────────────────────

// Money is shown in whole rupees (rounded); quantities keep up to 2 decimals.
const fmt = (n: number) =>
  new Intl.NumberFormat(undefined, { maximumFractionDigits: 0 }).format(Math.round(n));

const fmtQty = (n: number) =>
  new Intl.NumberFormat(undefined, { maximumFractionDigits: 2 }).format(n);

const fmtInt = (n: number) => new Intl.NumberFormat(undefined).format(n);

const formatDate = (value: string) => {
  if (!value) return '—';
  const d = new Date(value);
  return Number.isNaN(d.getTime())
    ? '—'
    : d.toLocaleDateString(undefined, { month: 'short', day: 'numeric' });
};

const formatDateTime = (value: string) => {
  if (!value) return '—';
  const d = new Date(value);
  return Number.isNaN(d.getTime())
    ? '—'
    : d.toLocaleString(undefined, { month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit' });
};

const REFRESH_MS = 60_000;

/** Under a sales card: when something came back, show what was sold and what was returned. */
const salesBreakdown = (net: number, returns: number, invoices: number) => (
  <>
    {returns > 0 && (
      <span className="mb-1 block text-sm">
        <span className="flex justify-between gap-2 text-gray-600">
          Sales <b className="font-semibold">{fmt(net + returns)}</b>
        </span>
        <span className="flex justify-between gap-2 text-red-600">
          Returns <b className="font-semibold">−{fmt(returns)}</b>
        </span>
      </span>
    )}
    {invoices} invoices
  </>
);

// ─── Sub-components ─────────────────────────────────────────────────────────────

function KpiCard({
  label,
  value,
  sub,
  iconKey,
  accent = 'text-gray-800',
}: {
  label: string;
  value: string;
  sub?: React.ReactNode;
  iconKey: MenuIconKey;
  accent?: string;
}) {
  return (
    <div className="bg-white rounded-xl shadow-sm border border-gray-100 p-5 flex items-start gap-4 hover:shadow-md transition-shadow">
      <div className="flex-shrink-0 w-11 h-11 rounded-xl bg-gradient-to-br from-blue-50 to-indigo-50 flex items-center justify-center text-indigo-600">
        <MenuIcon iconKey={iconKey} className="w-5 h-5" />
      </div>
      <div className="min-w-0 flex-1">
        <p className="text-xs text-gray-500 font-medium uppercase tracking-wide truncate">{label}</p>
        <p className={`text-xl font-bold mt-1 truncate ${accent}`}>{value}</p>
        {sub && <p className="text-xs text-gray-400 mt-1">{sub}</p>}
      </div>
    </div>
  );
}

function SectionCard({
  title,
  children,
  action,
}: {
  title: string;
  children: React.ReactNode;
  action?: React.ReactNode;
}) {
  return (
    <div className="bg-white rounded-xl shadow-sm border border-gray-100 overflow-hidden">
      <div className="px-5 py-4 border-b border-gray-50 flex items-center justify-between">
        <h2 className="text-sm font-semibold text-gray-800">{title}</h2>
        {action}
      </div>
      <div className="p-5">{children}</div>
    </div>
  );
}

function BarChart({
  data,
  valueKey,
  labelKey,
  color = 'bg-blue-500',
  formatValue = fmt,
}: {
  data: Array<Record<string, unknown>>;
  valueKey: string;
  labelKey: string;
  color?: string;
  formatValue?: (n: number) => string;
}) {
  if (data.length === 0) {
    return <p className="text-sm text-gray-400 text-center py-6">No data available</p>;
  }

  const max = Math.max(...data.map((d) => Number(d[valueKey] ?? 0)), 1);
  // With many bars, label only every few so the axis stays readable on small screens.
  const labelEvery = data.length > 10 ? Math.ceil(data.length / 7) : 1;

  return (
    <div className="flex items-end gap-0.5 sm:gap-1 h-40">
      {data.map((point, i) => {
        const val = Number(point[valueKey] ?? 0);
        const pct = (val / max) * 100;
        const label = String(point[labelKey] ?? '');
        return (
          <div key={i} className="flex-1 flex flex-col items-center gap-1 min-w-0 group">
            <span className="text-[10px] text-gray-400 opacity-0 group-hover:opacity-100 transition-opacity truncate w-full text-center">
              {formatValue(val)}
            </span>
            <div className="w-full flex items-end justify-center" style={{ height: '120px' }}>
              <div
                className={`w-full max-w-[28px] rounded-t ${color} opacity-80 hover:opacity-100 transition-opacity`}
                style={{ height: `${Math.max(pct, 2)}%` }}
                title={`${label}: ${formatValue(val)}`}
              />
            </div>
            <span className="text-[9px] text-gray-400 w-full text-center whitespace-nowrap overflow-visible h-3">
              {i % labelEvery === 0 ? label : ''}
            </span>
          </div>
        );
      })}
    </div>
  );
}

function HorizontalBarList({
  items,
  labelKey,
  valueKey,
  color = 'bg-indigo-500',
}: {
  items: Array<Record<string, unknown>>;
  labelKey: string;
  valueKey: string;
  color?: string;
}) {
  if (items.length === 0) {
    return <p className="text-sm text-gray-400 text-center py-4">No data available</p>;
  }

  const max = Math.max(...items.map((d) => Number(d[valueKey] ?? 0)), 1);

  return (
    <div className="space-y-3 max-h-96 overflow-y-auto pr-1">
      {items.map((item, i) => {
        const val = Number(item[valueKey] ?? 0);
        const pct = (val / max) * 100;
        return (
          <div key={i}>
            <div className="flex justify-between text-xs mb-1">
              <span className="text-gray-700 font-medium truncate mr-2">{String(item[labelKey] ?? '')}</span>
              <span className="text-gray-500 flex-shrink-0">{fmt(val)}</span>
            </div>
            <div className="h-2 bg-gray-100 rounded-full overflow-hidden">
              <div className={`h-full rounded-full ${color}`} style={{ width: `${pct}%` }} />
            </div>
          </div>
        );
      })}
    </div>
  );
}

function QuickAction({
  label,
  iconKey,
  onClick,
  disabled,
}: {
  label: string;
  iconKey: MenuIconKey;
  onClick: () => void;
  disabled?: boolean;
}) {
  return (
    <button
      type="button"
      onClick={onClick}
      disabled={disabled}
      className="flex flex-col items-center gap-2 p-4 rounded-xl border border-gray-100 bg-gray-50 hover:bg-white hover:border-blue-200 hover:shadow-sm transition-all disabled:opacity-40 disabled:cursor-not-allowed"
    >
      <MenuIcon iconKey={iconKey} className="w-6 h-6 text-gray-600" />
      <span className="text-xs font-medium text-gray-700 text-center">{label}</span>
    </button>
  );
}

// ─── Main Page ──────────────────────────────────────────────────────────────────

export default function AdminDashboardPage() {
  const navigate = useNavigate();
  const { selectedBranchId, isGlobalMode } = useBranchWriteAccess();
  const hasBranch = hasBranchContext(selectedBranchId);
  const branchId = hasBranch && selectedBranchId !== null ? selectedBranchId : 0;

  const permBranches  = usePermission('Branches');
  const permUsers     = usePermission('Users');
  const permProducts  = usePermission('Products');
  const permRoles     = usePermission('Roles');
  const permPurchase  = usePermission('Purchase');
  const permExpenses  = usePermission('Expenses');
  const { stockFeatureEnabled } = useStockTrackingSettings(branchId > 0 ? branchId : undefined);

  const [data, setData] = useState<DashboardOverviewDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [lastUpdated, setLastUpdated] = useState<Date | null>(null);
  const [period, setPeriod] = useState<DashboardPeriodKey>('month');
  const [customFrom, setCustomFrom] = useState('');
  const [customTo, setCustomTo] = useState('');
  const [topN, setTopN] = useState(10);
  const [topCats, setTopCats] = useState(10);

  const load = useCallback(async (silent = false) => {
    if (!hasBranch) return;
    if (!silent) setLoading(true);
    setError(null);
    try {
      const customReady = period !== 'custom' || (customFrom !== '' && customTo !== '' && customFrom <= customTo);
      if (!customReady) {
        if (!silent) setLoading(false);
        return;
      }
      const res = await dashboardService.getOverview(
        branchId,
        period === 'custom' ? { period, from: customFrom, to: customTo } : { period },
        topN,
        topCats,
      );
      setData(res.data);
      setLastUpdated(new Date());
    } catch (e) {
      setError(getApiErrorMessage(e, 'Failed to load dashboard.'));
    } finally {
      if (!silent) setLoading(false);
    }
  }, [branchId, hasBranch, period, customFrom, customTo, topN, topCats]);

  useEffect(() => { void load(); }, [load]);

  useEffect(() => {
    if (!hasBranch) return;
    const timer = setInterval(() => void load(true), REFRESH_MS);
    return () => clearInterval(timer);
  }, [hasBranch, load]);

  if (!hasBranch) {
    return (
      <div className="flex items-center justify-center h-64 text-gray-500">
        Please select a branch from the header to view the control panel.
      </div>
    );
  }

  const kpis = data?.kpis;
  const periodLabel = data?.period.label ?? 'This month';
  const trendLabel = data?.period.key === 'today' ? 'Last 7 days' : periodLabel;
  const cash = data?.cash;
  const expiry = data?.expiry;
  const salesTrend: SalesTrendPointDto[] = data?.charts.salesTrend ?? [];
  const profitTrend: ProfitTrendPointDto[] = data?.charts.profitTrend ?? [];

  const salesTrendChart = salesTrend.map((p) => ({
    date: formatDate(p.date),
    totalSales: p.totalSales,
  }));

  const profitTrendChart = profitTrend.map((p) => ({
    date: formatDate(p.date),
    grossProfit: p.grossProfit,
  }));

  return (
    <div className="space-y-6 p-4 md:p-6">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
        <div>
          <h1 className="text-2xl font-bold text-gray-900">Control Panel</h1>
          <p className="text-sm text-gray-500 mt-0.5">
            {data?.branchName ?? (isGlobalMode ? 'All Branches' : 'Loading…')}
            {lastUpdated && (
              <span className="ml-2 text-gray-400">
                · Updated {lastUpdated.toLocaleTimeString(undefined, { hour: '2-digit', minute: '2-digit' })}
              </span>
            )}
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <label className="sr-only" htmlFor="dash-period">Period</label>
          <select
            id="dash-period"
            value={period}
            onChange={(e) => setPeriod(e.target.value as DashboardPeriodKey)}
            className="px-3 py-2 text-sm border border-gray-200 rounded-lg bg-white text-gray-700 focus:outline-none focus:ring-2 focus:ring-blue-400"
          >
            <option value="today">Today</option>
            <option value="week">This week</option>
            <option value="month">This month</option>
            <option value="last_month">Last month</option>
            <option value="custom">Custom range</option>
          </select>
          {period === 'custom' && (
            <>
              <input
                type="date"
                aria-label="From date"
                value={customFrom}
                onChange={(e) => setCustomFrom(e.target.value)}
                className="px-3 py-2 text-sm border border-gray-200 rounded-lg bg-white focus:outline-none focus:ring-2 focus:ring-blue-400"
              />
              <input
                type="date"
                aria-label="To date"
                value={customTo}
                onChange={(e) => setCustomTo(e.target.value)}
                className="px-3 py-2 text-sm border border-gray-200 rounded-lg bg-white focus:outline-none focus:ring-2 focus:ring-blue-400"
              />
            </>
          )}
        <button
          type="button"
          onClick={() => void load()}
          disabled={loading}
          className="inline-flex items-center gap-2 px-4 py-2 text-sm font-medium text-blue-700 bg-blue-50 rounded-lg hover:bg-blue-100 disabled:opacity-50 transition-colors"
        >
          {loading ? 'Refreshing…' : '↻ Refresh'}
        </button>
        </div>
      </div>

      {cash?.longOpen && (
        <div className="bg-amber-50 border border-amber-200 text-amber-800 px-4 py-3 rounded-lg text-sm flex flex-col sm:flex-row sm:items-center sm:justify-between gap-2">
          <span>
            The cash register has been open for {Math.floor(cash.openHours)} hours (limit {cash.longOpenLimitHours}).
            If the shift is over, count the drawer and close it so the next day starts clean.
          </span>
          <button
            type="button"
            onClick={() => navigate('/cashflow')}
            className="self-start sm:self-auto px-3 py-1.5 text-xs font-semibold text-amber-900 bg-amber-100 hover:bg-amber-200 rounded-lg transition-colors"
          >
            Go to Cash Flow
          </button>
        </div>
      )}

      {error && (
        <div className="bg-red-50 border border-red-200 text-red-700 px-4 py-3 rounded-lg text-sm">
          {error}
        </div>
      )}

      {/* 1. KPI Overview — grouped: selected period vs. live "right now" figures */}
      <div className="space-y-6">
        {loading && !data ? (
          <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
            {[...Array(8)].map((_, i) => (
              <div key={i} className="bg-white rounded-xl border border-gray-100 p-5 h-24 animate-pulse" />
            ))}
          </div>
        ) : kpis ? (
          <>
            <div>
              <h2 className="text-xs font-semibold text-gray-400 uppercase tracking-wider mb-3">
                Performance · {periodLabel}
                <span className="ml-2 normal-case font-normal text-gray-400">(changes with the period filter)</span>
              </h2>
              <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
                <KpiCard
                  label="Sales"
                  value={fmt(kpis.monthlySales)}
                  sub={salesBreakdown(kpis.monthlySales, kpis.monthlyReturns, kpis.monthlyInvoices)}
                  iconKey="reports"
                  accent="text-blue-700"
                />
                <KpiCard label="Gross Profit" value={fmt(kpis.grossProfit)} iconKey="cashflow" accent="text-emerald-600" />
                <KpiCard
                  label="Expenses"
                  value={fmt(data?.financial.totalExpenses ?? 0)}
                  iconKey="expenses"
                  accent="text-red-600"
                />
                <KpiCard label="Net Profit" value={fmt(kpis.netProfit)} iconKey="expenses" accent="text-indigo-700" />
              </div>
            </div>

            <div>
              <h2 className="text-xs font-semibold text-gray-400 uppercase tracking-wider mb-3">
                Right now
                <span className="ml-2 normal-case font-normal text-gray-400">(live, not affected by the period filter)</span>
              </h2>
              <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
                <KpiCard
                  label="Today's Sales"
                  value={fmt(kpis.todaySales)}
                  sub={salesBreakdown(kpis.todaySales, kpis.todayReturns, kpis.todayInvoices)}
                  iconKey="sales"
                  accent="text-emerald-700"
                />
                {cash && (
                  <KpiCard
                    label="Cash in Hand"
                    value={
                      cash.status === 'Open'
                        ? fmt(cash.expectedCash)
                        : cash.lastClosingCash != null
                          ? fmt(cash.lastClosingCash)
                          : '—'
                    }
                    sub={
                      cash.status === 'Open'
                        ? `Register open · ${Math.floor(cash.openHours)}h`
                        : cash.status === 'Closed'
                          ? 'Register closed · last count'
                          : 'No register opened yet'
                    }
                    iconKey="cashflow"
                    accent={cash.status === 'Open' ? 'text-teal-700' : 'text-gray-500'}
                  />
                )}
                {stockFeatureEnabled && (
                  <>
                    <KpiCard label="Stock Value" value={fmt(kpis.stockValue)} sub="Current balance" iconKey="stock" />
                    <KpiCard
                      label="Stock Alerts"
                      value={`${kpis.lowStockCount} low / ${kpis.outOfStockCount} out`}
                      iconKey="alert"
                      accent={kpis.outOfStockCount > 0 ? 'text-red-600' : 'text-amber-600'}
                    />
                  </>
                )}
              </div>
            </div>

            <div>
              <h2 className="text-xs font-semibold text-gray-400 uppercase tracking-wider mb-3">Business</h2>
              <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
                <KpiCard label="Total Branches" value={fmtInt(kpis.totalBranches)} iconKey="branches" />
                <KpiCard label="Total Users" value={fmtInt(kpis.totalUsers)} iconKey="users" />
              </div>
            </div>
          </>
        ) : null}
      </div>

      {/* Charts row */}
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <SectionCard title={`Sales Trend (${trendLabel})`}>
          <BarChart data={salesTrendChart} valueKey="totalSales" labelKey="date" color="bg-emerald-500" />
        </SectionCard>
        <SectionCard title={`Profit Trend (${trendLabel})`}>
          <BarChart data={profitTrendChart} valueKey="grossProfit" labelKey="date" color="bg-indigo-500" />
        </SectionCard>
      </div>

      {/* Branch Analytics + Financial */}
      <div className="grid grid-cols-1 xl:grid-cols-2 gap-6">
        <SectionCard title={`Branch Analytics (${periodLabel})`}>
          {data?.branchAnalytics.length ? (
            <div className="overflow-x-auto">
              <table className="w-full text-sm">
                <thead>
                  <tr className="text-left text-xs text-gray-400 border-b border-gray-50">
                    <th className="pb-2 font-medium">Branch</th>
                    <th className="pb-2 font-medium text-right">Sales</th>
                    <th className="pb-2 font-medium text-right">Gross</th>
                    <th className="pb-2 font-medium text-right">Net</th>
                  </tr>
                </thead>
                <tbody>
                  {data.branchAnalytics.map((b) => (
                    <tr key={b.branchId} className="border-b border-gray-50 last:border-0">
                      <td className="py-2.5 font-medium text-gray-800">{b.branchName}</td>
                      <td className="py-2.5 text-right text-gray-600">{fmt(b.totalSales)}</td>
                      <td className="py-2.5 text-right text-emerald-600">{fmt(b.grossProfit)}</td>
                      <td className="py-2.5 text-right text-indigo-600">{fmt(b.netProfit)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ) : (
            <p className="text-sm text-gray-400 text-center py-4">No branch data for this period</p>
          )}
        </SectionCard>

        <SectionCard title={`Financial Summary (${periodLabel})`}>
          {data?.financial ? (
            <div className="space-y-3">
              {[
                { label: 'Total Sales', value: data.financial.totalSales, color: 'text-emerald-700' },
                { label: 'Total Purchases', value: data.financial.totalPurchases, color: 'text-orange-600' },
                { label: 'Gross Profit', value: data.financial.grossProfit, color: 'text-blue-700' },
                { label: 'Expenses', value: data.financial.totalExpenses, color: 'text-red-600' },
                { label: 'Net Profit', value: data.financial.netProfit, color: 'text-indigo-700' },
                { label: 'Receivables', value: data.financial.totalReceivables, color: 'text-sky-700' },
                { label: 'Payables', value: data.financial.totalPayables, color: 'text-amber-700' },
              ].map((row) => (
                <div key={row.label} className="flex justify-between items-center py-2 border-b border-gray-50 last:border-0">
                  <span className="text-sm text-gray-600">{row.label}</span>
                  <span className={`text-sm font-semibold ${row.color}`}>{fmt(row.value)}</span>
                </div>
              ))}
              {data.financial.dailyCashFlow.length > 0 && (
                <div className="pt-2">
                  <p className="text-xs text-gray-400 mb-2">Daily Cash Flow (last 30 days)</p>
                  <BarChart
                    data={data.financial.dailyCashFlow.slice(-7).map((d) => ({
                      date: formatDate(d.date),
                      netFlow: d.netFlow,
                    }))}
                    valueKey="netFlow"
                    labelKey="date"
                    color="bg-teal-500"
                  />
                </div>
              )}
            </div>
          ) : null}
        </SectionCard>
      </div>

      {/* Medical: expiry alerts (hidden unless Medical + expiry tracking are on) */}
      {expiry?.enabled && (
        <SectionCard
          title="Expiry Alerts"
          action={
            <button
              type="button"
              onClick={() => navigate('/reports/expiry')}
              className="text-xs font-medium text-blue-600 hover:text-blue-800"
            >
              View report →
            </button>
          }
        >
          <div className="grid grid-cols-2 lg:grid-cols-4 gap-3 mb-4">
            {[
              { label: 'Expired', count: expiry.expiredCount, value: expiry.expiredValue, tone: 'bg-red-50 text-red-700' },
              { label: 'Within 30 days', count: expiry.within30Count, value: expiry.within30Value, tone: 'bg-orange-50 text-orange-700' },
              { label: 'Within 60 days', count: expiry.within60Count, value: expiry.within60Value, tone: 'bg-amber-50 text-amber-700' },
              { label: 'Within 90 days', count: expiry.within90Count, value: expiry.within90Value, tone: 'bg-yellow-50 text-yellow-700' },
            ].map((b) => (
              <div key={b.label} className={`rounded-lg p-3 ${b.tone}`}>
                <p className="text-xs font-medium">{b.label}</p>
                <p className="text-xl font-bold mt-1">{fmtInt(b.count)} <span className="text-xs font-medium">batches</span></p>
                <p className="text-xs mt-0.5 opacity-80">Value {fmt(b.value)}</p>
              </div>
            ))}
          </div>
          {expiry.items.length > 0 ? (
            <div className="overflow-x-auto">
              <table className="w-full text-sm min-w-[520px]">
                <thead>
                  <tr className="text-left text-xs text-gray-400 border-b border-gray-50">
                    <th className="pb-2 font-medium">Medicine</th>
                    <th className="pb-2 font-medium">Batch</th>
                    <th className="pb-2 font-medium">Expiry</th>
                    <th className="pb-2 font-medium text-right">Qty</th>
                    <th className="pb-2 font-medium text-right">Expiry status</th>
                  </tr>
                </thead>
                <tbody>
                  {expiry.items.map((it) => (
                    <tr key={it.batchId} className="border-b border-gray-50 last:border-0">
                      <td className="py-2 font-medium text-gray-800">{it.productName}</td>
                      <td className="py-2 text-gray-600">{it.batchNo}</td>
                      <td className="py-2 text-gray-600">{new Date(it.expiryDate).toLocaleDateString()}</td>
                      <td className="py-2 text-right text-gray-600">{fmtInt(it.quantity)}</td>
                      <td className={`py-2 text-right font-semibold ${it.daysLeft < 0 ? 'text-red-600' : it.daysLeft <= 30 ? 'text-orange-600' : 'text-amber-600'}`}>
                        {it.daysLeft < 0 ? `Expired ${Math.abs(it.daysLeft)}d ago` : `${it.daysLeft} days left`}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ) : (
            <p className="text-sm text-gray-400 text-center py-2">No batches expiring in the next 90 days.</p>
          )}
        </SectionCard>
      )}

      {/* Stock + Charts products/categories */}
      <div className="grid grid-cols-1 xl:grid-cols-3 gap-6">
        {stockFeatureEnabled && (
        <SectionCard title="Stock Overview">
          {data?.stock ? (
            <div className="space-y-4">
              <div className="grid grid-cols-2 gap-3">
                <div className="bg-gray-50 rounded-lg p-3 text-center">
                  <p className="text-xs text-gray-400">Products</p>
                  <p className="text-lg font-bold text-gray-800">{fmtInt(data.stock.totalProducts)}</p>
                </div>
                <div className="bg-gray-50 rounded-lg p-3 text-center">
                  <p className="text-xs text-gray-400">Variants</p>
                  <p className="text-lg font-bold text-gray-800">{fmtInt(data.stock.totalVariants)}</p>
                </div>
                <div className="bg-gray-50 rounded-lg p-3 text-center">
                  <p className="text-xs text-gray-400">Total Qty</p>
                  <p className="text-lg font-bold text-gray-800">{fmtQty(data.stock.totalQuantity)}</p>
                </div>
                <div className="bg-gray-50 rounded-lg p-3 text-center">
                  <p className="text-xs text-gray-400">Stock Value</p>
                  <p className="text-lg font-bold text-emerald-700">{fmt(data.stock.totalStockValue)}</p>
                </div>
              </div>

              {data.stock.lowStockItems.length > 0 && (
                <div>
                  <p className="text-xs font-medium text-amber-600 mb-2">Low Stock ({data.stock.lowStockCount})</p>
                  <div className="space-y-1.5">
                    {data.stock.lowStockItems.slice(0, 5).map((item, i) => (
                      <div key={i} className="flex justify-between text-xs">
                        <span className="text-gray-700 truncate mr-2">
                          {item.productName}{item.variantName ? ` (${item.variantName})` : ''}
                        </span>
                        <span className="text-amber-600 font-medium flex-shrink-0">{fmtQty(item.quantity)}</span>
                      </div>
                    ))}
                  </div>
                </div>
              )}

              {data.stock.warehouseDistribution.length > 0 && (
                <div>
                  <p className="text-xs font-medium text-gray-500 mb-2">By Warehouse</p>
                  <HorizontalBarList
                    items={data.stock.warehouseDistribution.map((w) => ({
                      warehouseName: w.warehouseName,
                      totalValue: w.totalValue,
                    }))}
                    labelKey="warehouseName"
                    valueKey="totalValue"
                    color="bg-blue-400"
                  />
                </div>
              )}
            </div>
          ) : null}
        </SectionCard>
        )}

        <SectionCard
          title={`Top Products by Sales (${periodLabel})`}
          action={
            <select
              aria-label="Number of top products"
              value={topN}
              onChange={(e) => setTopN(Number(e.target.value))}
              className="px-2 py-1 text-xs border border-gray-200 rounded-md bg-white text-gray-700 focus:outline-none focus:ring-2 focus:ring-blue-400"
            >
              <option value={5}>Top 5</option>
              <option value={10}>Top 10</option>
              <option value={20}>Top 20</option>
              <option value={50}>Top 50</option>
              <option value={100}>Top 100</option>
            </select>
          }
        >
          <HorizontalBarList
            items={(data?.charts.topProducts ?? []).map((p) => ({
              productName: p.productName,
              totalAmount: p.totalAmount,
            }))}
            labelKey="productName"
            valueKey="totalAmount"
            color="bg-emerald-500"
          />
        </SectionCard>

        <SectionCard
          title={`Category Performance by Sales (${periodLabel})`}
          action={
            <select
              aria-label="Number of top categories"
              value={topCats}
              onChange={(e) => setTopCats(Number(e.target.value))}
              className="px-2 py-1 text-xs border border-gray-200 rounded-md bg-white text-gray-700 focus:outline-none focus:ring-2 focus:ring-blue-400"
            >
              <option value={5}>Top 5</option>
              <option value={10}>Top 10</option>
              <option value={20}>Top 20</option>
              <option value={50}>Top 50</option>
              <option value={100}>Top 100</option>
            </select>
          }
        >
          <HorizontalBarList
            items={(data?.charts.categoryPerformance ?? []).map((c) => ({
              categoryName: c.categoryName,
              totalSales: c.totalSales,
            }))}
            labelKey="categoryName"
            valueKey="totalSales"
            color="bg-violet-500"
          />
        </SectionCard>
      </div>

      {/* User Activity + Recent Transactions */}
      <div className="grid grid-cols-1 xl:grid-cols-2 gap-6">
        <SectionCard title="User Activity">
          {data?.userActivity ? (
            <div className="space-y-5">
              <div>
                <p className="text-xs font-medium text-gray-400 mb-2">Recent Users</p>
                <div className="space-y-2">
                  {data.userActivity.recentUsers.map((u) => (
                    <div key={u.userId} className="flex items-center justify-between text-sm">
                      <div>
                        <span className="font-medium text-gray-800">{u.fullName}</span>
                        <span className="text-gray-400 ml-2 text-xs">{u.roleName}</span>
                      </div>
                      <Badge variant={u.isActive ? 'success' : 'danger'}>{u.isActive ? 'Active' : 'Inactive'}</Badge>
                    </div>
                  ))}
                  {data.userActivity.recentUsers.length === 0 && (
                    <p className="text-sm text-gray-400">No users found</p>
                  )}
                </div>
              </div>

              <div>
                <p className="text-xs font-medium text-gray-400 mb-2">Sales by User (This Month)</p>
                <HorizontalBarList
                  items={data.userActivity.salesByUsers.map((s) => ({
                    cashierName: s.cashierName,
                    totalSales: s.totalSales,
                  }))}
                  labelKey="cashierName"
                  valueKey="totalSales"
                  color="bg-sky-500"
                />
              </div>

              <div>
                <p className="text-xs font-medium text-gray-400 mb-2">Activity Log</p>
                <div className="space-y-2 max-h-40 overflow-y-auto">
                  {data.userActivity.activityLogs.map((log, i) => (
                    <div key={i} className="flex justify-between text-xs border-b border-gray-50 pb-1.5">
                      <div>
                        <span className="font-medium text-gray-700">{log.type}</span>
                        <span className="text-gray-400 ml-1">{log.reference}</span>
                        <span className="text-gray-300 ml-1">· {log.branchName}</span>
                      </div>
                      <span className="text-gray-400 flex-shrink-0">{formatDateTime(log.timestamp)}</span>
                    </div>
                  ))}
                </div>
              </div>
            </div>
          ) : null}
        </SectionCard>

        <SectionCard
          title="Recent Transactions"
          action={
            data?.recentTransactions ? (
              <div className="flex gap-2 text-xs">
                <Badge variant="success">{data.recentTransactions.paidCount} Paid</Badge>
                <Badge variant="warning">{data.recentTransactions.pendingPaymentCount} Pending</Badge>
                {data.recentTransactions.returnCount > 0 && (
                  <Badge variant="danger">{data.recentTransactions.returnCount} Returns</Badge>
                )}
              </div>
            ) : undefined
          }
        >
          {data?.recentTransactions ? (
            <div className="space-y-4">
              <div>
                <p className="text-xs font-medium text-gray-400 mb-2">Latest Sales</p>
                <div className="space-y-2">
                  {data.recentTransactions.recentSales.map((s) => (
                    <div key={s.id} className="flex items-center justify-between text-sm border-b border-gray-50 pb-2">
                      <div>
                        <span className="font-medium text-gray-800">{s.invoiceNo}</span>
                        <span className="text-gray-400 text-xs ml-2">{s.branchName}</span>
                      </div>
                      <div className="flex items-center gap-2">
                        <span className="font-medium">{fmt(s.grandTotal)}</span>
                        <Badge variant={s.paymentStatus === 'Paid' ? 'success' : 'warning'}>
                          {s.paymentStatus}
                        </Badge>
                      </div>
                    </div>
                  ))}
                  {data.recentTransactions.recentSales.length === 0 && (
                    <p className="text-sm text-gray-400">No recent sales</p>
                  )}
                </div>
              </div>

              <div>
                <p className="text-xs font-medium text-gray-400 mb-2">Latest Purchases</p>
                <div className="space-y-2">
                  {data.recentTransactions.recentPurchases.map((p) => (
                    <div key={p.id} className="flex items-center justify-between text-sm border-b border-gray-50 pb-2">
                      <div>
                        <span className="font-medium text-gray-800">{p.invoiceNo}</span>
                        <span className="text-gray-400 text-xs ml-2">{p.supplierName}</span>
                      </div>
                      <span className="font-medium">{fmt(p.totalAmount)}</span>
                    </div>
                  ))}
                  {data.recentTransactions.recentPurchases.length === 0 && (
                    <p className="text-sm text-gray-400">No recent purchases</p>
                  )}
                </div>
              </div>
            </div>
          ) : null}
        </SectionCard>
      </div>

      {/* Quick Actions */}
      <SectionCard title="Quick Actions">
        <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-6 gap-3">
          <QuickAction label="Add Branch" iconKey="branches" onClick={() => navigate('/branches')} disabled={!permBranches.canCreate} />
          <QuickAction label="Add User" iconKey="users" onClick={() => navigate('/users')} disabled={!permUsers.canCreate} />
          <QuickAction label="Add Product" iconKey="products" onClick={() => navigate('/products')} disabled={!permProducts.canCreate} />
          <QuickAction label="Manage Roles" iconKey="roles" onClick={() => navigate('/roles')} disabled={!permRoles.canView} />
          <QuickAction label="Add Purchase" iconKey="purchase" onClick={() => navigate('/purchase')} disabled={!permPurchase.canCreate} />
          <QuickAction label="Add Expense" iconKey="expenses" onClick={() => navigate('/expenses')} disabled={!permExpenses.canCreate} />
        </div>
      </SectionCard>
    </div>
  );
}
