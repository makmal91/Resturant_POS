import React, { useMemo } from 'react';
import type { Column } from '../../components/DataTable';
import Badge from '../../components/Badge';
import { safeString } from '../../utils/safeValues';
import ModuleFlaggedReportPage from './ModuleFlaggedReportPage';
import { fmt, fmtQty, formatDate } from './reportFormatters';
import { reportService, type ExpiryReportRow } from './reportService';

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
      { key: 'daysToExpiry', header: 'Days', sortable: true },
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
      { key: 'qty', header: 'Qty', sortable: true, render: (v) => fmtQty(Number(v ?? 0)) },
      { key: 'warehouseName', header: 'Warehouse', sortable: true, render: (v) => safeString(v) },
      { key: 'saleRate', header: 'Sale Rate', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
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
    />
  );
};

export default ExpiryReportPage;
