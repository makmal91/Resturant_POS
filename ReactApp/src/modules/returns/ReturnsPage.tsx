import React, { useCallback, useEffect, useState } from 'react';
import DataTable, { type Action, type Column } from '../../components/DataTable';
import { useModuleCrudAccess } from '../../hooks/useModuleCrudAccess';
import { useServerSideTable } from '../../hooks/useServerSideTable';
import { useBusinessCurrency } from '../../hooks/useBusinessCurrency';
import { getApiErrorMessage } from '../../services/api';
import { hasBranchContext } from '../../types/permissions';
import type { PagedListParams } from '../shared/pagedList';
import NewReturnModal from './NewReturnModal';
import ReturnDetailModal from './ReturnDetailModal';
import { inBaseUnit, returnService, type ReturnKind, type ReturnNote } from './returnService';

const fmtDate = (value: string) => new Date(value).toLocaleDateString(undefined, { year: 'numeric', month: 'short', day: 'numeric' });

const ReturnsPage: React.FC<{ kind: ReturnKind }> = ({ kind }) => {
  const isSale = kind === 'sale';
  const { fmt } = useBusinessCurrency();
  const { canAdd, selectedBranchId } = useModuleCrudAccess(isSale ? 'Sales' : 'Purchase');
  const branchId = selectedBranchId ?? 0;
  const [creating, setCreating] = useState(false);
  const [viewing, setViewing] = useState<ReturnNote | null>(null);
  const [notice, setNotice] = useState<{ type: 'success' | 'error'; message: string } | null>(null);

  const fetcher = useCallback(
    async (params: PagedListParams) => {
      try {
        return await returnService.list(kind, branchId, params);
      } catch (error) {
        setNotice({ type: 'error', message: getApiErrorMessage(error, 'Failed to load returns.') });
        throw error;
      }
    },
    [kind, branchId],
  );

  const table = useServerSideTable<ReturnNote>({
    fetcher,
    enabled: hasBranchContext(selectedBranchId),
    defaultPageSize: 25,
    defaultSortColumn: 'returnDate',
    defaultSortDirection: 'desc',
    resetDeps: [kind, branchId],
  });

  useEffect(() => {
    setCreating(false);
    setViewing(null);
    setNotice(null);
  }, [kind, branchId]);

  const columns: Column<ReturnNote>[] = [
    { key: 'returnNo', header: 'Return No', sortable: true },
    { key: 'returnDate', header: 'Date', sortable: true, render: (_, row) => fmtDate(row.returnDate) },
    {
      key: 'sourceNo',
      header: isSale ? 'Invoice / Customer' : 'Purchase / Supplier',
      sortable: true,
      render: (_, row) => (
        <>
          <span className="block">{row.sourceNo}</span>
          <span className="block text-xs text-gray-500">{row.partyName}</span>
        </>
      ),
    },
    {
      key: 'items',
      header: 'Returned items',
      render: (_, row) => (
        <ul className="min-w-[11rem] whitespace-normal">
          {row.items.map((item, i) => (
            <li key={i}>
              <b className="font-semibold">{item.quantity} {item.unitName}{inBaseUnit(item)}</b> {item.productName}
            </li>
          ))}
        </ul>
      ),
    },
    { key: 'totalAmount', header: 'Amount', sortable: true, render: (_, row) => fmt(row.totalAmount) },
    { key: 'refundAmount', header: isSale ? 'Refunded' : 'Received back', render: (_, row) => fmt(row.refundAmount) },
  ];

  const actions: Action<ReturnNote>[] = [{ label: 'View', icon: '👁', iconOnly: true, onClick: (row) => setViewing(row) }];

  return (
    <div className="space-y-4 p-3 sm:p-6">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-xl font-bold text-gray-800 sm:text-2xl">{isSale ? 'Sale Returns' : 'Purchase Returns'}</h1>
          <p className="text-sm text-gray-500">
            {isSale ? 'Take back all or some items of a sale invoice.' : 'Send all or some items of a purchase back to the supplier.'}
          </p>
        </div>
        {canAdd && (
          <button
            type="button"
            onClick={() => { setNotice(null); setCreating(true); }}
            className="min-h-[44px] w-full rounded-lg bg-blue-600 px-4 text-sm font-semibold text-white hover:bg-blue-700 sm:w-auto"
          >
            + New Return
          </button>
        )}
      </div>

      {selectedBranchId === 0 && (
        <p className="rounded-lg border border-amber-200 bg-amber-50 p-3 text-sm text-amber-800">
          Select a branch to record a return.
        </p>
      )}
      {notice && (
        <p
          role="status"
          className={`rounded-lg border p-3 text-sm ${notice.type === 'success' ? 'border-green-200 bg-green-50 text-green-800' : 'border-red-200 bg-red-50 text-red-700'}`}
        >
          {notice.message}
        </p>
      )}

      <DataTable
        data={table.items}
        columns={columns}
        actions={actions}
        loading={table.loading}
        serverSide
        searchable
        searchPlaceholder="Search return, invoice or name..."
        pagination
        emptyMessage="No returns yet."
        totalRecords={table.totalRecords}
        totalPages={table.totalPages}
        currentPage={table.currentPage}
        pageSize={table.pageSize}
        onPageChange={table.setCurrentPage}
        onPageSizeChange={table.handlePageSizeChange}
        searchTerm={table.searchTerm}
        onSearchChange={table.handleSearchChange}
        sortColumn={table.sortColumn}
        sortDirection={table.sortDirection}
        onSortChange={table.handleSortChange}
      />

      {creating && (
        <NewReturnModal
          kind={kind}
          branchId={branchId}
          onClose={() => setCreating(false)}
          onSaved={(note) => {
            setCreating(false);
            setNotice({ type: 'success', message: `Return ${note.returnNo} saved.` });
            setViewing(note);
            void table.reload();
          }}
        />
      )}
      {viewing && <ReturnDetailModal kind={kind} note={viewing} onClose={() => setViewing(null)} />}
    </div>
  );
};

export const SaleReturnsPage: React.FC = () => <ReturnsPage kind="sale" />;
export const PurchaseReturnsPage: React.FC = () => <ReturnsPage kind="purchase" />;
