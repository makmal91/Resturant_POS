import React, { useMemo } from 'react';
import type { Column } from '../../components/DataTable';
import { safeString } from '../../utils/safeValues';
import ModuleFlaggedReportPage from './ModuleFlaggedReportPage';
import { fmt, fmtQty } from './reportFormatters';
import { reportService, type FastMovingMedicineReportRow } from './reportService';

const FastMovingMedicinesReportPage: React.FC = () => {
  const columns: Column<FastMovingMedicineReportRow>[] = useMemo(
    () => [
      { key: 'rank', header: '#', sortable: false },
      { key: 'productName', header: 'Medicine', sortable: true, render: (v) => safeString(v) },
      { key: 'productCode', header: 'Code', sortable: true, render: (v) => <span className="font-mono text-xs">{safeString(v)}</span> },
      { key: 'categoryName', header: 'Category', sortable: true, render: (v) => safeString(v) || '—' },
      { key: 'totalQuantity', header: 'Qty Sold', sortable: true, render: (v) => fmtQty(Number(v ?? 0)) },
      { key: 'totalBaseQuantity', header: 'Base Qty', sortable: true, render: (v) => fmtQty(Number(v ?? 0)) },
      { key: 'totalAmount', header: 'Amount', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
      { key: 'invoiceCount', header: 'Invoices', sortable: true },
    ],
    [],
  );

  return (
    <ModuleFlaggedReportPage
      title="Fast Moving Medicines"
      description="Top-selling products by quantity in the selected branch and date range."
      moduleKey="medical"
      masterSettingKey="IsMedicalEnabled"
      disabledMessage="Enable Medical mode in Module Settings to use this report."
      fetcher={reportService.getFastMovingMedicinesReport}
      defaultSortColumn="totalQuantity"
      columns={columns}
      searchPlaceholder="Search medicine or category…"
      emptyMessage="No sales found for this period."
    />
  );
};

export default FastMovingMedicinesReportPage;
