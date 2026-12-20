import React, { useMemo } from 'react';
import type { Column } from '../../components/DataTable';
import Badge from '../../components/Badge';
import { safeString } from '../../utils/safeValues';
import ModuleFlaggedReportPage from './ModuleFlaggedReportPage';
import { fmt, fmtRs, formatDate } from './reportFormatters';
import { reportService, type ExpiryReportRow, type ExpiryReportSummary } from './reportService';

const qty2 = (n: number) => (Math.round(n * 100) / 100).toString();

function SummaryTile({ label, value, sub, tone }: { label: string; value: string; sub: string; tone: string }) {
  return (
    <div className={`rounded-lg px-4 py-3 ${tone}`}>
      <p className="text-xs font-medium">{label}</p>
      <p className="mt-1 text-xl font-bold">{value}</p>
      <p className="mt-0.5 text-xs opacity-80">{sub}</p>
    </div>
  );
}

const renderSummary = (s: ExpiryReportSummary) => (
  <div className="mt-4 grid grid-cols-2 gap-3 lg:grid-cols-4">
    <SummaryTile label="Expired stock" value={`Rs ${fmtRs(s.expiredValue)}`} sub={`${s.expiredBatches} batches · qty ${qty2(s.expiredQty)}`} tone="bg-red-50 text-red-700" />
    <SummaryTile label="Near expiry (30 days)" value={`Rs ${fmtRs(s.nearExpiryValue)}`} sub={`${s.nearExpiryBatches} batches`} tone="bg-amber-50 text-amber-700" />
    <SummaryTile label="Valid stock" value={`Rs ${fmtRs(s.validValue)}`} sub={`${s.validBatches} batches`} tone="bg-emerald-50 text-emerald-700" />
    <SummaryTile label="Total (cost value)" value={`Rs ${fmtRs(s.totalValue)}`} sub="All batches in range" tone="bg-slate-100 text-slate-700" />
  </div>
);

const ExpiryReportPage: React.FC = () => {
  const columns: Column<ExpiryReportRow>[] = useMemo(
    () => [
      { key: 'productName', header: 'Product', sortable: true, render: (v) => safeString(v) },
      { key: 'productCode', header: 'Code', sortable: true, render: (v) => <span className="font-mono text-xs">{safeString(v)}</span> },
      { key: 'batchNo', header: 'Batch', sortable: true, render: (v) => safeString(v) },
      {
        key: 'expiryDate',
        header: 'Expiry',
        sortable: true,
        render: (v) => (v ? formatDate(String(v)) : '—'),
      },
      {
        key: 'daysToExpiry',
        header: 'Days',
        sortable: true,
        render: (v) => {
          const d = Number(v ?? 0);
          if (d < 0) return <span className="font-semibold text-red-600">Expired {Math.abs(d)}d ago</span>;
          if (d === 0) return <span className="font-semibold text-orange-600">Expires today</span>;
          return (
            <span className={`font-semibold ${d <= 30 ? 'text-orange-600' : 'text-gray-700'}`}>
              {d} {d === 1 ? 'day' : 'days'} left
            </span>
          );
        },
      },
      {
        key: 'status',
        header: 'Status',
        sortable: true,
        render: (v) => {
          const s = String(v ?? '');
          const variant = s === 'Expired' ? 'danger' : s === 'Near Expiry' ? 'warning' : 'success';
          return <Badge variant={variant} size="sm">{s}</Badge>;
        },
      },
      { key: 'qty', header: 'Qty', sortable: true, render: (v) => qty2(Number(v ?? 0)) },
      { key: 'warehouseName', header: 'Warehouse', sortable: true, render: (v) => safeString(v) },
      { key: 'saleRate', header: 'Sale Rate', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
      { key: 'costValue', header: 'Cost Value', sortable: false, render: (v) => fmtRs(Number(v ?? 0)) },
    ],
    [],
  );

  return (
    <ModuleFlaggedReportPage
      title="Expiry Report"
      description="Batch stock expiring within the selected date range (Expired / Near Expiry / Valid)."
      moduleKey="medical"
      masterSettingKey="IsMedicalEnabled"
      requiredSettingKey="EnableExpiryTracking"
      disabledMessage="Enable Medical mode and Expiry Tracking in Module Settings to use this report."
      fetcher={reportService.getExpiryReport}
      defaultSortColumn="expiryDate"
      defaultSortDirection="asc"
      columns={columns}
      searchPlaceholder="Search product, batch, or status…"
      emptyMessage="No batches with expiry in this period."
      renderSummary={renderSummary}
    />
  );
};

export default ExpiryReportPage;
