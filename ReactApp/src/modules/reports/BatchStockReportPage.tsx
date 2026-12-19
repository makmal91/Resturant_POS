import React, { useMemo } from 'react';
import type { Column } from '../../components/DataTable';
import { safeString } from '../../utils/safeValues';
import ModuleFlaggedReportPage from './ModuleFlaggedReportPage';
import { fmt, fmtQty, formatDate } from './reportFormatters';
import { reportService, type BatchStockReportRow } from './reportService';

const BatchStockReportPage: React.FC = () => {
  const columns: Column<BatchStockReportRow>[] = useMemo(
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
      { key: 'qty', header: 'Qty', sortable: true, render: (v) => fmtQty(Number(v ?? 0)) },
      { key: 'purchaseRate', header: 'Cost', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
      { key: 'saleRate', header: 'MRP/Sale', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
      { key: 'stockValue', header: 'Value', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
      { key: 'warehouseName', header: 'Warehouse', sortable: true, render: (v) => safeString(v) },
    ],
    [],
  );

  return (
    <ModuleFlaggedReportPage
      title="Batch Stock Report"
      description="Remaining quantity by product batch for the selected branch and date filters."
      moduleKey="medical"
      masterSettingKey="IsMedicalEnabled"
      requiredSettingKey="EnableBatchTracking"
      disabledMessage="Enable Medical mode and Batch Tracking in Module Settings to use this report."
      fetcher={reportService.getBatchStockReport}
      defaultSortColumn="productName"
      defaultSortDirection="asc"
      columns={columns}
      searchPlaceholder="Search product, batch, or warehouse…"
      emptyMessage="No batch stock found for this filter."
    />
  );
};

export default BatchStockReportPage;
