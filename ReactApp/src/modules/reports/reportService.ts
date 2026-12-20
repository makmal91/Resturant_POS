import apiClient from '../../services/api';

// ─── Shared paged response ────────────────────────────────────────────────────

export interface ReportPagedResponse<T> {
  data: T[];
  totalRecords: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
}

export interface ReportQueryParams {
  fromDate?: string;
  toDate?: string;
  pageNumber?: number;
  pageSize?: number;
  search?: string;
  sortColumn?: string;
  sortDirection?: 'asc' | 'desc';
  customerId?: number;
  supplierId?: number;
  productId?: number;
  categoryId?: number;
  subCategoryId?: number;
  brandId?: number;
  agingBucket?: string;
  groupBy?: 'day' | 'month' | 'year';
}

// ─── Report row types ─────────────────────────────────────────────────────────

export interface SalesReportRow {
  id: number;
  invoiceNo: string;
  saleDate: string;
  customerId?: number | null;
  customerName: string;
  subTotal: number;
  discountAmount: number;
  taxAmount: number;
  grandTotal: number;
  paidAmount: number;
  balanceDue: number;
  paymentMethod: string;
  isCreditSale: boolean;
  cashAmount: number;
  cardAmount: number;
  status: string;
  cashierName?: string | null;
}

export interface PurchaseReportRow {
  id: number;
  invoiceNo: string;
  purchaseDate: string;
  supplierId: number;
  supplierName: string;
  totalAmount: number;
  paidAmount: number;
  balanceDue: number;
  status: string;
  isCreditPurchase: boolean;
}

export interface CustomerOutstandingRow {
  customerId: number;
  customerCode: string;
  customerName: string;
  phone?: string | null;
  openingBalance: number;
  outstandingInvoices: number;
  invoiceOutstanding: number;
  outstandingAmount: number;
  lastSaleDate?: string | null;
}

export interface SupplierPayableRow {
  supplierId: number;
  supplierCode: string;
  supplierName: string;
  phone: string;
  outstandingInvoices: number;
  invoicePayable: number;
  payableAmount: number;
  lastPurchaseDate?: string | null;
}

export interface TableWiseSalesReportRow {
  tableId: number;
  tableName: string;
  tableNumber: number;
  floor: string;
  orderCount: number;
  invoiceCount: number;
  subTotal: number;
  discountAmount: number;
  taxAmount: number;
  grandTotal: number;
  paidAmount: number;
}

export interface KitchenItemSalesReportRow {
  productId: number;
  productName: string;
  productCode: string;
  kitchenSection?: string | null;
  totalQuantity: number;
  totalAmount: number;
  invoiceCount: number;
}

export interface WaiterWiseSalesReportRow {
  waiterName: string;
  invoiceCount: number;
  subTotal: number;
  discountAmount: number;
  taxAmount: number;
  grandTotal: number;
  paidAmount: number;
  cashAmount: number;
  cardAmount: number;
}

export interface ExpiryReportRow {
  productBatchId: number;
  productId: number;
  productName: string;
  productCode: string;
  batchNo: string;
  expiryDate?: string | null;
  daysToExpiry: number;
  status: string;
  qty: number;
  warehouseId: number;
  warehouseName: string;
  saleRate: number;
  purchaseRate: number;
  costValue: number;
}

export interface ExpiryReportSummary {
  expiredBatches: number;
  expiredQty: number;
  expiredValue: number;
  nearExpiryBatches: number;
  nearExpiryValue: number;
  validBatches: number;
  validValue: number;
  totalValue: number;
}

export interface BatchStockReportRow {
  productBatchId: number;
  productId: number;
  productName: string;
  productCode: string;
  batchNo: string;
  expiryDate?: string | null;
  qty: number;
  purchaseRate: number;
  saleRate: number;
  stockValue: number;
  warehouseId: number;
  warehouseName: string;
}

export interface FastMovingMedicineReportRow {
  productId: number;
  productName: string;
  productCode: string;
  categoryName?: string | null;
  totalQuantity: number;
  totalBaseQuantity: number;
  totalAmount: number;
  invoiceCount: number;
  rank: number;
}

export interface ProfitLossRow {
  date: string;
  revenue: number;
  discounts: number;
  tax: number;
  costOfGoodsSold: number;
  grossProfit: number;
  expenses: number;
  netProfit: number;
  salesCount: number;
}

export interface ProfitLossReportSummary {
  totalRevenue: number;
  totalDiscounts: number;
  totalTax: number;
  totalCostOfGoodsSold: number;
  totalGrossProfit: number;
  totalExpenses: number;
  totalNetProfit: number;
  totalSalesCount: number;
  stockAdjustmentGain?: number;
  stockAdjustmentLoss?: number;
}

export interface ProfitLossReportPagedResponse extends ReportPagedResponse<ProfitLossRow> {
  summary: ProfitLossReportSummary;
}

export interface ProfitLossExpenseLine {
  categoryId: number;
  categoryName: string;
  amount: number;
}

export interface ProfitLossStatement {
  branchId: number;
  branchName: string;
  fromDate: string;
  toDate: string;
  summary: ProfitLossReportSummary;
  expenseLines: ProfitLossExpenseLine[];
}

export interface ReceivableAgingRow {
  invoiceId: number;
  customerId: number;
  customerName: string;
  invoiceNo: string;
  invoiceDate: string;
  totalAmount: number;
  paidAmount: number;
  outstanding: number;
  daysOverdue: number;
  agingBucket: string;
}

export interface PayableAgingRow {
  invoiceId: number;
  supplierId: number;
  supplierName: string;
  invoiceNo: string;
  invoiceDate: string;
  totalAmount: number;
  paidAmount: number;
  outstanding: number;
  daysOverdue: number;
  agingBucket: string;
}

export interface AgingReportSummary {
  totalOutstanding: number;
  bucket0To30: number;
  bucket31To60: number;
  bucket61To90: number;
  bucket90Plus: number;
  asOfDate: string;
}

export interface AgingReportPagedResponse<T> extends ReportPagedResponse<T> {
  summary: AgingReportSummary;
}

// ─── Legacy report types (stock / summary) ────────────────────────────────────

export interface SalesDailyTrend {
  date: string;
  invoiceCount: number;
  totalSales: number;
  cashSales: number;
  cardSales: number;
}

export interface SalesSummaryDto {
  branchId: number;
  branchName: string;
  fromDate: string;
  toDate: string;
  totalInvoices: number;
  totalSales: number;
  totalDiscount: number;
  totalTax: number;
  totalCash: number;
  totalCard: number;
  totalPaid: number;
  averageSale: number;
  dailyTrend: SalesDailyTrend[];
}

export interface SalesByProductRow {
  productId: number;
  productName: string;
  productCode: string;
  totalQuantity: number;
  totalAmount: number;
  invoiceCount: number;
}

export interface ProductWiseSalesReportRow {
  productId: number;
  productName: string;
  productCode: string;
  sku: string;
  categoryId: number;
  categoryName: string;
  subCategoryId?: number | null;
  subCategoryName?: string | null;
  brandId?: number | null;
  brandName?: string | null;
  totalQuantity: number;
  totalBaseQuantity: number;
  totalAmount: number;
  totalDiscount: number;
  totalTax: number;
  totalCost: number;
  grossProfit: number;
  invoiceCount: number;
}

export interface ProductWiseSalesReportSummary {
  totalProducts: number;
  totalQuantity: number;
  totalAmount: number;
  totalDiscount: number;
  totalTax: number;
  totalCost: number;
  grossProfit: number;
  totalInvoices: number;
}

export interface ProductWiseSalesReportPagedResponse extends ReportPagedResponse<ProductWiseSalesReportRow> {
  summary: ProductWiseSalesReportSummary;
}

export interface StockUnitBreakdownItem {
  unitId: number;
  unitName: string;
  quantity: number;
  isBaseUnit: boolean;
}

export interface StockUnitBreakdownResponse {
  productId: number;
  productName: string;
  closingBalance: number;
  baseUnitName: string;
  units: StockUnitBreakdownItem[];
}

export interface StockSummaryItem {
  productId: number;
  productName: string;
  productCode?: string;
  categoryName?: string;
  closingBalance: number;
  stockValue?: number;
  baseUnitName?: string;
  baseUnitId?: number | null;
  hasMultipleUnits?: boolean;
  enableLowStockAlert?: boolean;
  lowStockAlertLevel?: number | null;
}

export interface StockSummaryResponse {
  items: StockSummaryItem[];
  totalRecords: number;
  totalPages: number;
  currentPage: number;
  pageSize: number;
  fromDate: string;
  toDate: string;
  totalClosingBalance: number;
  totalStockValue?: number;
  /** Inventory balance in the books (dashboard Stock Value); null when a warehouse is selected. */
  glInventoryBalance?: number | null;
}

export interface StockByUnitPivotColumn {
  key: string;
  label: string;
}

export interface StockByUnitPivotRow {
  productId: number;
  productName: string;
  baseStock?: number;
  [unitKey: string]: string | number | null | undefined;
}

export interface StockByUnitPivotResponse {
  columns: StockByUnitPivotColumn[];
  rows: StockByUnitPivotRow[];
  totalRecords: number;
  totalPages: number;
  currentPage: number;
  pageSize: number;
  fromDate: string;
  toDate: string;
}

export interface ReportDateRange {
  fromDate?: string;
  toDate?: string;
}

const bh = (branchId: number) => ({ headers: { 'X-Branch-Id': String(branchId) } });

const reportParams = (branchId: number, params: ReportQueryParams = {}) => ({
  branchId,
  ...params,
});

// ─── Service ──────────────────────────────────────────────────────────────────

export const reportService = {
  getSalesReport: (branchId: number, params: ReportQueryParams = {}) =>
    apiClient.get<ReportPagedResponse<SalesReportRow>>('/reports/sales', {
      params: reportParams(branchId, params),
      ...bh(branchId),
    }),

  getProductWiseSalesReport: (branchId: number, params: ReportQueryParams = {}) =>
    apiClient.get<ProductWiseSalesReportPagedResponse>('/reports/product-wise-sales', {
      params: reportParams(branchId, params),
      ...bh(branchId),
    }),

  getTableWiseSalesReport: (branchId: number, params: ReportQueryParams = {}) =>
    apiClient.get<ReportPagedResponse<TableWiseSalesReportRow>>('/reports/table-wise-sales', {
      params: reportParams(branchId, params),
      ...bh(branchId),
    }),

  getKitchenItemSalesReport: (branchId: number, params: ReportQueryParams = {}) =>
    apiClient.get<ReportPagedResponse<KitchenItemSalesReportRow>>('/reports/kitchen-item-sales', {
      params: reportParams(branchId, params),
      ...bh(branchId),
    }),

  getWaiterWiseSalesReport: (branchId: number, params: ReportQueryParams = {}) =>
    apiClient.get<ReportPagedResponse<WaiterWiseSalesReportRow>>('/reports/waiter-wise-sales', {
      params: reportParams(branchId, params),
      ...bh(branchId),
    }),

  getExpiryReport: (branchId: number, params: ReportQueryParams = {}) =>
    apiClient.get<ReportPagedResponse<ExpiryReportRow> & { summary?: ExpiryReportSummary }>('/reports/expiry', {
      params: reportParams(branchId, params),
      ...bh(branchId),
    }),

  getBatchStockReport: (branchId: number, params: ReportQueryParams = {}) =>
    apiClient.get<ReportPagedResponse<BatchStockReportRow>>('/reports/batch-stock', {
      params: reportParams(branchId, params),
      ...bh(branchId),
    }),

  getFastMovingMedicinesReport: (branchId: number, params: ReportQueryParams = {}) =>
    apiClient.get<ReportPagedResponse<FastMovingMedicineReportRow>>('/reports/fast-moving-medicines', {
      params: reportParams(branchId, params),
      ...bh(branchId),
    }),

  getPurchaseReport: (branchId: number, params: ReportQueryParams = {}) =>
    apiClient.get<ReportPagedResponse<PurchaseReportRow>>('/reports/purchases', {
      params: reportParams(branchId, params),
      ...bh(branchId),
    }),

  getCustomerOutstandingReport: (branchId: number, params: ReportQueryParams = {}) =>
    apiClient.get<ReportPagedResponse<CustomerOutstandingRow>>('/reports/customer-outstanding', {
      params: reportParams(branchId, params),
      ...bh(branchId),
    }),

  getSupplierPayableReport: (branchId: number, params: ReportQueryParams = {}) =>
    apiClient.get<ReportPagedResponse<SupplierPayableRow>>('/reports/supplier-payable', {
      params: reportParams(branchId, params),
      ...bh(branchId),
    }),

  getProfitLossReport: (branchId: number, params: ReportQueryParams = {}) =>
    apiClient.get<ProfitLossReportPagedResponse>('/reports/profit-loss', {
      params: reportParams(branchId, params),
      ...bh(branchId),
    }),

  getProfitLossStatement: (branchId: number, params: ReportQueryParams = {}) =>
    apiClient.get<ProfitLossStatement>('/reports/profit-loss-statement', {
      params: reportParams(branchId, params),
      ...bh(branchId),
    }),

  getReceivableAgingReport: (branchId: number, params: ReportQueryParams = {}) =>
    apiClient.get<AgingReportPagedResponse<ReceivableAgingRow>>('/reports/receivable-aging', {
      params: reportParams(branchId, params),
      ...bh(branchId),
    }),

  getPayableAgingReport: (branchId: number, params: ReportQueryParams = {}) =>
    apiClient.get<AgingReportPagedResponse<PayableAgingRow>>('/reports/payable-aging', {
      params: reportParams(branchId, params),
      ...bh(branchId),
    }),

  getSalesSummary: (branchId: number, params: ReportDateRange = {}) =>
    apiClient.get<SalesSummaryDto>('/reports/sales-summary', {
      params: { branchId, ...params },
      ...bh(branchId),
    }),

  getStockSummary: (
    branchId: number,
    params: ReportDateRange & {
      warehouseId?: number;
      page?: number;
      pageSize?: number;
      search?: string;
      sortBy?: string;
      sortDirection?: 'asc' | 'desc';
      stockStatus?: 'all' | 'low' | 'out';
    } = {},
  ) =>
    apiClient.get<StockSummaryResponse>('/reports/stock-summary', {
      params: { branchId, ...params },
      ...bh(branchId),
    }),

  getStockUnitBreakdown: (
    branchId: number,
    productId: number,
    params: { warehouseId?: number; toDate?: string } = {},
  ) =>
    apiClient.get<StockUnitBreakdownResponse>(`/reports/stock-summary/${productId}/unit-breakdown`, {
      params: { branchId, ...params },
      ...bh(branchId),
    }),

  getStockByUnitPivot: (
    branchId: number,
    params: ReportDateRange & {
      warehouseId?: number;
      productId?: number;
      categoryId?: number;
      subCategoryId?: number;
      brandId?: number;
      page?: number;
      pageSize?: number;
      search?: string;
      sortBy?: string;
      sortDirection?: 'asc' | 'desc';
    } = {},
  ) =>
    apiClient.get<StockByUnitPivotResponse>('/reports/stock-by-unit-pivot', {
      params: { branchId, ...params },
      ...bh(branchId),
    }),
};
