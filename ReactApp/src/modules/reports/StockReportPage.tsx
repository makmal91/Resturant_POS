import React, { useCallback, useEffect, useMemo, useState } from 'react';
import type { Column } from '../../components/DataTable';
import Badge from '../../components/Badge';
import { useBranchWriteAccess } from '../../hooks/useBranchWriteAccess';
import { hasBranchContext } from '../../types/permissions';
import { getApiErrorMessage } from '../../services/api';
import { warehouseService, type WarehouseItem } from '../warehouse/warehouseService';
import {
  getStockStatus,
  stockStatusBadgeVariant,
  stockStatusLabel,
  stockStatusQtyColor,
} from '../stock/stockService';
import { StockAttractiveSummary } from './reportAttractiveSummaries';
import ReportPageShell from './ReportPageShell';
import { stockExportColumns } from './reportExportColumns';
import { fmtQty, fmtRs, monthStart, todayStr } from './reportFormatters';
import { reportService, type StockSummaryItem } from './reportService';
import { useReportExport } from './useReportExport';
import StockUnitBreakdownModal from './StockUnitBreakdownModal';
import { useUnitVariantSettings } from '../../hooks/useUnitVariantSettings';

const StockReportPage: React.FC = () => {
  const { selectedBranchId } = useBranchWriteAccess();
  const branchId = hasBranchContext(selectedBranchId) && selectedBranchId !== null ? selectedBranchId : 0;
  const { unitFeatureEnabled } = useUnitVariantSettings(branchId > 0 ? branchId : undefined);
  const [fromDate, setFromDate] = useState(monthStart);
  const [toDate, setToDate] = useState(todayStr);
  const [warehouseId, setWarehouseId] = useState<number | ''>('');
  const [warehouses, setWarehouses] = useState<WarehouseItem[]>([]);
  const [stockStatus, setStockStatus] = useState<'all' | 'low' | 'out'>('all');
  const [rows, setRows] = useState<StockSummaryItem[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize, setPageSize] = useState(25);
  const [search, setSearch] = useState('');
  const [sortColumn, setSortColumn] = useState('productName');
  const [sortDirection, setSortDirection] = useState<'asc' | 'desc'>('asc');
  const [totalRecords, setTotalRecords] = useState(0);
  const [totalPages, setTotalPages] = useState(0);
  const [detailRow, setDetailRow] = useState<StockSummaryItem | null>(null);
  const [totalStockValue, setTotalStockValue] = useState(0);
  const [glBalance, setGlBalance] = useState<number | null>(null);

  useEffect(() => {
    if (branchId <= 0) {
      setWarehouses([]);
      return;
    }
    void warehouseService.getAll(branchId, 1, 100).then((res) => {
      setWarehouses(Array.isArray(res.data?.warehouses) ? res.data.warehouses : []);
    }).catch(() => setWarehouses([]));
  }, [branchId]);

  const fetchExportPage = useCallback(async (page: number, size: number) => {
    const res = await reportService.getStockSummary(branchId, {
      fromDate,
      toDate,
      warehouseId: warehouseId === '' ? undefined : Number(warehouseId),
      page,
      pageSize: size,
      search: search.trim() || undefined,
      sortBy: sortColumn,
      sortDirection,
      stockStatus,
    });
    return { data: res.data.items ?? [], totalRecords: res.data.totalRecords ?? 0 };
  }, [branchId, fromDate, toDate, warehouseId, search, sortColumn, sortDirection, stockStatus]);

  const load = useCallback(async () => {
    if (branchId <= 0) return;
    setLoading(true);
    setError(null);
    try {
      const res = await reportService.getStockSummary(branchId, {
        fromDate,
        toDate,
        warehouseId: warehouseId === '' ? undefined : Number(warehouseId),
        page: pageNumber,
        pageSize,
        search: search.trim() || undefined,
        sortBy: sortColumn,
        sortDirection,
        stockStatus,
      });
      const raw = res.data;
      setRows(Array.isArray(raw?.items) ? raw.items : []);
      setTotalRecords(raw?.totalRecords ?? 0);
      setTotalPages(raw?.totalPages ?? 0);
      setTotalStockValue(raw?.totalStockValue ?? 0);
      setGlBalance(raw?.glInventoryBalance ?? null);
    } catch (err) {
      setRows([]);
      setError(getApiErrorMessage(err, 'Failed to load stock report.'));
    } finally {
      setLoading(false);
    }
  }, [branchId, fromDate, toDate, warehouseId, pageNumber, pageSize, search, sortColumn, sortDirection, stockStatus]);

  const { exporting, onExport } = useReportExport(
    `stock-report-${fromDate}-${toDate}`,
    stockExportColumns,
    fetchExportPage,
    branchId > 0,
  );

  useEffect(() => {
    const timer = setTimeout(() => { void load(); }, search ? 300 : 0);
    return () => clearTimeout(timer);
  }, [load, search]);

  useEffect(() => {
    setPageNumber(1);
  }, [branchId, fromDate, toDate, warehouseId, pageSize, stockStatus]);

  const columns: Column<StockSummaryItem>[] = useMemo(() => [
    {
      key: 'productId',
      header: 'Code',
      sortable: true,
      render: (_v, row) => <span className="font-mono text-xs text-gray-600">{row.productCode || `#${row.productId}`}</span>,
    },
    { key: 'productName', header: 'Product', sortable: true },
    {
      key: 'categoryName',
      header: 'Category',
      render: (_v, row) => <span className="text-sm text-gray-600">{row.categoryName || '—'}</span>,
    },
    {
      key: 'closingBalance',
      header: 'Stock in Hand',
      sortable: true,
      render: (v, row) => {
        const q = Number(v ?? row.closingBalance ?? 0);
        const status = getStockStatus(q, row);
        return (
          <span className={`font-semibold tabular-nums ${stockStatusQtyColor(status)}`}>
            {fmtQty(q)}
          </span>
        );
      },
    },
    {
      key: 'lowStockAlertLevel',
      header: 'Alert Level',
      render: (_v, row) => (
        <span className="text-sm text-gray-600 tabular-nums">
          {row.enableLowStockAlert && row.lowStockAlertLevel != null ? fmtQty(Number(row.lowStockAlertLevel)) : '—'}
        </span>
      ),
    },
    {
      key: 'baseUnitName',
      header: 'Unit',
      render: (_v, row) => (
        <span className="text-sm text-gray-600">{row.baseUnitName || '—'}</span>
      ),
    },
    {
      key: 'status',
      header: 'Status',
      render: (v, row) => {
        const q = Number(row.closingBalance ?? 0);
        const status = getStockStatus(q, row);
        return <Badge variant={stockStatusBadgeVariant(status)} size="sm" dot>{stockStatusLabel(status)}</Badge>;
      },
    },
    {
      key: 'stockValue',
      header: 'Stock Value',
      sortable: true,
      render: (_v, row) => (
        <span className="font-semibold tabular-nums text-gray-800">{fmtRs(Number(row.stockValue ?? 0))}</span>
      ),
    },
    {
      key: 'details',
      header: '',
      render: (_v, row) => (
        unitFeatureEnabled && row.hasMultipleUnits ? (
          <button
            type="button"
            onClick={() => setDetailRow(row)}
            className="rounded-md border border-gray-200 px-2.5 py-1 text-xs font-semibold text-blue-600 hover:border-blue-300 hover:bg-blue-50 transition whitespace-nowrap"
          >
            View units
          </button>
        ) : null
      ),
    },
  ], [unitFeatureEnabled]);

  if (branchId <= 0) {
    return (
      <div className="rounded-md border border-gray-200 bg-gray-50 px-4 py-3 text-sm text-gray-700">
        Select a branch from the header to view this report.
      </div>
    );
  }

  return (
    <>
      <ReportPageShell
        title="Stock Report"
        description="Stock in hand of each product on the To Date (from the stock ledger). The quantity is in the unit shown next to it; use View units for other units."
        fromDate={fromDate}
        toDate={toDate}
        onFromDateChange={setFromDate}
        onToDateChange={setToDate}
        extraFilters={(
          <>
          <div>
            <label className="mb-1 block text-sm font-medium text-gray-700">Warehouse</label>
            <select
              value={warehouseId}
              onChange={(e) => setWarehouseId(e.target.value === '' ? '' : Number(e.target.value))}
              className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none"
            >
              <option value="">All Warehouses</option>
              {warehouses.map((w) => (
                <option key={w.id} value={w.id}>{w.name}</option>
              ))}
            </select>
          </div>
          <div>
            <label className="mb-1 block text-sm font-medium text-gray-700">Stock Status</label>
            <select
              value={stockStatus}
              onChange={(e) => setStockStatus(e.target.value as 'all' | 'low' | 'out')}
              className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none"
            >
              <option value="all">All items</option>
              <option value="low">Low stock only</option>
              <option value="out">Out of stock only</option>
            </select>
          </div>
          </>
        )}
        error={error}
        loading={loading}
        onRefresh={load}
        onExport={onExport}
        exporting={exporting}
        columns={columns}
        rows={rows}
        searchPlaceholder="Search products..."
        emptyMessage="No stock balances found."
        pageNumber={pageNumber}
        pageSize={pageSize}
        totalRecords={totalRecords}
        totalPages={totalPages}
        search={search}
        sortColumn={sortColumn}
        sortDirection={sortDirection}
        onPageChange={setPageNumber}
        onPageSizeChange={(size) => { setPageSize(size); setPageNumber(1); }}
        onSearchChange={(value) => { setSearch(value); setPageNumber(1); }}
        onSortChange={(column, direction) => { setSortColumn(column); setSortDirection(direction); setPageNumber(1); }}
        summary={(
          <StockAttractiveSummary
            loading={loading}
            productCount={totalRecords}
            totalValue={totalStockValue}
            glBalance={glBalance}
            asOnDate={toDate}
            warehouseLabel={
              warehouseId === ''
                ? 'All warehouses'
                : warehouses.find((w) => w.id === Number(warehouseId))?.name ?? 'Selected warehouse'
            }
          />
        )}
      />

      <StockUnitBreakdownModal
        open={detailRow != null}
        onClose={() => setDetailRow(null)}
        branchId={branchId}
        productId={detailRow?.productId ?? 0}
        productName={detailRow?.productName ?? ''}
        closingBalance={detailRow?.closingBalance ?? 0}
        baseUnitName={detailRow?.baseUnitName}
        warehouseId={warehouseId === '' ? undefined : Number(warehouseId)}
        toDate={toDate}
      />
    </>
  );
};

export default StockReportPage;
