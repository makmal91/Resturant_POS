import React, { useMemo } from 'react';
import type { Column } from '../../components/DataTable';
import { safeString } from '../../utils/safeValues';
import ModuleFlaggedReportPage from './ModuleFlaggedReportPage';
import { fmt } from './reportFormatters';
import { reportService, type WaiterWiseSalesReportRow } from './reportService';

const WaiterWiseSalesReportPage: React.FC = () => {
  const columns: Column<WaiterWiseSalesReportRow>[] = useMemo(
    () => [
      { key: 'waiterName', header: 'Waiter', sortable: true, render: (v) => safeString(v) },
      { key: 'invoiceCount', header: 'Invoices', sortable: true },
      { key: 'subTotal', header: 'Subtotal', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
      { key: 'discountAmount', header: 'Discount', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
      { key: 'taxAmount', header: 'Tax', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
      { key: 'grandTotal', header: 'Total', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
      { key: 'paidAmount', header: 'Paid', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
      { key: 'cashAmount', header: 'Cash', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
      { key: 'cardAmount', header: 'Card', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
    ],
    [],
  );

  return (
    <ModuleFlaggedReportPage
      title="Waiter Wise Sales"
      description="Sales grouped by assigned waiter (Enable Waiter + select waiter on POS)."
      moduleKey="restaurant"
      masterSettingKey="IsRestaurantEnabled"
      requiredSettingKey="EnableWaiter"
      disabledMessage="Enable Restaurant mode and Enable Waiter in Module Settings to use this report."
      fetcher={reportService.getWaiterWiseSalesReport}
      defaultSortColumn="grandTotal"
      columns={columns}
      searchPlaceholder="Search waiter…"
      emptyMessage="No waiter sales found for this period. Assign a waiter on POS when Enable Waiter is on."
    />
  );
};

export default WaiterWiseSalesReportPage;
