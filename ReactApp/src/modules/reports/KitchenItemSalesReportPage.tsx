import React, { useMemo } from 'react';
import type { Column } from '../../components/DataTable';
import { safeString } from '../../utils/safeValues';
import ModuleFlaggedReportPage from './ModuleFlaggedReportPage';
import { fmt, fmtQty } from './reportFormatters';
import { reportService, type KitchenItemSalesReportRow } from './reportService';

const KitchenItemSalesReportPage: React.FC = () => {
  const columns: Column<KitchenItemSalesReportRow>[] = useMemo(
    () => [
      { key: 'productName', header: 'Item', sortable: true, render: (v) => safeString(v) },
      { key: 'productCode', header: 'Code', sortable: true, render: (v) => <span className="font-mono text-xs">{safeString(v)}</span> },
      { key: 'kitchenSection', header: 'Section', sortable: true, render: (v) => safeString(v) || 'General' },
      { key: 'totalQuantity', header: 'Qty', sortable: true, render: (v) => fmtQty(Number(v ?? 0)) },
      { key: 'totalAmount', header: 'Amount', sortable: true, render: (v) => fmt(Number(v ?? 0)) },
      { key: 'invoiceCount', header: 'Invoices', sortable: true },
    ],
    [],
  );

  return (
    <ModuleFlaggedReportPage
      title="Kitchen Item Sales"
      description="Item-wise sales for kitchen products (IsKitchenItem) in the selected period."
      moduleKey="restaurant"
      masterSettingKey="IsRestaurantEnabled"
      requiredSettingKey="EnableKitchenOrder"
      disabledMessage="Enable Restaurant mode and Kitchen Order in Module Settings to use this report."
      fetcher={reportService.getKitchenItemSalesReport}
      defaultSortColumn="totalQuantity"
      columns={columns}
      searchPlaceholder="Search item, code, or section…"
      emptyMessage="No kitchen item sales found for this period."
    />
  );
};

export default KitchenItemSalesReportPage;
