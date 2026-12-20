import React, { useMemo, useState } from 'react';
import type { Column } from '../../components/DataTable';
import { useBranchWriteAccess } from '../../hooks/useBranchWriteAccess';
import { useModuleSettings } from '../../hooks/useModuleSettings';
import { hasBranchContext } from '../../types/permissions';
import ReportPageShell from './ReportPageShell';
import { monthStart, todayStr } from './reportFormatters';
import type { ReportPagedResponse, ReportQueryParams } from './reportService';
import { useReportTable } from './useReportTable';

type Fetcher<T> = (
  branchId: number,
  params: ReportQueryParams,
) => Promise<{ data: ReportPagedResponse<T> }>;

export interface ModuleFlaggedReportPageProps<T extends Record<string, unknown>> {
  title: string;
  description: string;
  moduleKey: 'restaurant' | 'medical';
  /** Master switch key (IsRestaurantEnabled / IsMedicalEnabled). */
  masterSettingKey: string;
  /** Optional extra flag required (e.g. EnableTableManagement). */
  requiredSettingKey?: string;
  disabledMessage: string;
  fetcher: Fetcher<T>;
  defaultSortColumn: string;
  defaultSortDirection?: 'asc' | 'desc';
  columns: Column<T>[];
  searchPlaceholder: string;
  emptyMessage: string;
  /** Optional totals block, built from the `summary` the report endpoint returns. */
  renderSummary?: (summary: any) => React.ReactNode; // eslint-disable-line @typescript-eslint/no-explicit-any
}

export default function ModuleFlaggedReportPage<T extends Record<string, unknown>>({
  title,
  description,
  moduleKey,
  masterSettingKey,
  requiredSettingKey,
  disabledMessage,
  fetcher,
  defaultSortColumn,
  defaultSortDirection = 'desc',
  columns,
  searchPlaceholder,
  emptyMessage,
  renderSummary,
}: ModuleFlaggedReportPageProps<T>) {
  const { selectedBranchId } = useBranchWriteAccess();
  const branchId = hasBranchContext(selectedBranchId) && selectedBranchId !== null ? selectedBranchId : 0;
  const settings = useModuleSettings(moduleKey, branchId > 0 ? branchId : undefined);
  const [fromDate, setFromDate] = useState(monthStart);
  const [toDate, setToDate] = useState(todayStr);

  const featureEnabled =
    !settings.loading &&
    settings.getBool(masterSettingKey) &&
    (!requiredSettingKey || settings.getBool(requiredSettingKey));

  const table = useReportTable<T>({
    branchId,
    enabled: branchId > 0 && featureEnabled,
    fetcher,
    defaultSortColumn,
    defaultSortDirection,
    fromDate,
    toDate,
  });

  const gateMessage = useMemo(() => {
    if (branchId <= 0) return 'Select a branch from the header to view this report.';
    if (settings.loading) return 'Loading module settings…';
    if (!featureEnabled) return disabledMessage;
    return null;
  }, [branchId, settings.loading, featureEnabled, disabledMessage]);

  if (gateMessage) {
    return (
      <div className="rounded-md border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-900">
        <p className="font-semibold">{title}</p>
        <p className="mt-1">{gateMessage}</p>
      </div>
    );
  }

  return (
    <ReportPageShell
      title={title}
      description={description}
      fromDate={fromDate}
      toDate={toDate}
      onFromDateChange={setFromDate}
      onToDateChange={setToDate}
      error={table.error || settings.error || null}
      loading={table.loading}
      onRefresh={table.reload}
      columns={columns}
      rows={table.rows}
      searchPlaceholder={searchPlaceholder}
      emptyMessage={emptyMessage}
      summary={renderSummary && table.summary ? renderSummary(table.summary) : undefined}
      pageNumber={table.pageNumber}
      pageSize={table.pageSize}
      totalRecords={table.totalRecords}
      totalPages={table.totalPages}
      search={table.search}
      sortColumn={table.sortColumn}
      sortDirection={table.sortDirection}
      onPageChange={table.setPageNumber}
      onPageSizeChange={table.onPageSizeChange}
      onSearchChange={table.onSearchChange}
      onSortChange={table.onSortChange}
    />
  );
}
