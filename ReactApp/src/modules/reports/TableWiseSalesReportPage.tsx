import React, { useMemo } from 'react';
import type { Column } from '../../components/DataTable';
import { safeString } from '../../utils/safeValues';
import ModuleFlaggedReportPage from './ModuleFlaggedReportPage';
import { fmt } from './reportFormatters';
import { reportService, type TableWiseSalesReportRow } from './reportService';

const TableWiseSalesReportPage: React.FC = () => {
  const columns: Column<TableWiseSalesReportRow>[] = useMemo(
    () => [
      { key: 'tableName', header: 'Table', sortable: true, render: (v) => safeString(v) },
      { key: 'tableNumber', header: 'No.', sortable: true },
      { key: 'floor', header: 'Floor', sortable: true, render: (v) => safeString(v) || '—' },
      { key: 'orderCount', header: 'Orders', sortable: true },
      { key: 'invoiceCount', header: 'Invoices', sortable: true },
      { key: 'subTotal', header: 'Subtotal', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
      { key: 'discountAmount', header: 'Discount', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
      { key: 'taxAmount', header: 'Tax', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
      { key: 'grandTotal', header: 'Total', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
      { key: 'paidAmount', header: 'Paid', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
    ],
    [],
  );

  return (
    <ModuleFlaggedReportPage
      title="Table Wise Sales"
      description="Sales settled against restaurant tables for the selected branch and date range."
      moduleKey="restaurant"
      masterSettingKey="IsRestaurantEnabled"
      requiredSettingKey="EnableTableManagement"
      disabledMessage="Enable Restaurant mode and Table Management in Module Settings to use this report."
      fetcher={reportService.getTableWiseSalesReport}
      defaultSortColumn="grandTotal"
      columns={columns}
      searchPlaceholder="Search table or floor…"
      emptyMessage="No table sales found for this period."
    />
  );
};

export default TableWiseSalesReportPage;
