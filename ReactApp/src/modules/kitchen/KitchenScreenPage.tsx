import React, { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useBranchStore } from '../../stores/useBranchStore';
import { useModuleSettings } from '../../hooks/useModuleSettings';
import { getApiErrorMessage } from '../../services/api';
import {
  kitchenService,
  type KitchenBoardItem,
  type KitchenStation,
  type KitchenStatus,
} from './kitchenService';
import { printKitchenKot } from './printKitchenKot';

const STATUS_STYLES: Record<string, string> = {
  Pending: 'bg-amber-100 text-amber-900 border-amber-300',
  Preparing: 'bg-sky-100 text-sky-900 border-sky-300',
  Ready: 'bg-emerald-100 text-emerald-900 border-emerald-300',
};

const KitchenScreenPage: React.FC = () => {
  const selectedBranchId = useBranchStore((s) => s.selectedBranchId);
  const branchId =
    selectedBranchId !== null && selectedBranchId > 0 ? selectedBranchId : undefined;

  const { getBool, loading: settingsLoading } = useModuleSettings('restaurant', branchId);
  const enabled = getBool('IsRestaurantEnabled') && getBool('EnableKitchenOrder');
  const kotPrintEnabled = getBool('EnableKotPrint');

  const [stations, setStations] = useState<KitchenStation[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [busyItemId, setBusyItemId] = useState<number | null>(null);

  const loadBoard = useCallback(async () => {
    if (!enabled || !branchId) {
      setStations([]);
      setLoading(false);
      return;
    }
    try {
      const board = await kitchenService.getBoard(branchId);
      setStations(board.stations ?? []);
      setError('');
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load kitchen board.'));
    } finally {
      setLoading(false);
    }
  }, [enabled, branchId]);

  useEffect(() => {
    setLoading(true);
    void loadBoard();
  }, [loadBoard]);

  useEffect(() => {
    if (!enabled || !branchId) return;
    const id = window.setInterval(() => {
      void loadBoard();
    }, 5000);
    return () => window.clearInterval(id);
  }, [enabled, branchId, loadBoard]);

  const setStatus = async (item: KitchenBoardItem, status: KitchenStatus) => {
    if (!branchId || busyItemId === item.itemId) return;
    setBusyItemId(item.itemId);
    setError('');
    try {
      await kitchenService.updateItemStatus(item.itemId, status, branchId);
      await loadBoard();
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to update status.'));
    } finally {
      setBusyItemId(null);
    }
  };

  const handlePrint = async (item: KitchenBoardItem) => {
    if (!branchId) return;
    try {
      const kot = await kitchenService.getKot(item.kitchenOrderId, branchId);
      printKitchenKot(kot);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load KOT.'));
    }
  };

  if (settingsLoading) {
    return <div className="p-6 text-slate-600">Loading kitchen settings…</div>;
  }

  if (!enabled) {
    return (
      <div className="p-6 max-w-xl">
        <h1 className="text-2xl font-bold text-gray-900">Kitchen Screen</h1>
        <p className="mt-2 text-slate-600">
          Kitchen Order is off. Enable <strong>Restaurant Module</strong> and{' '}
          <strong>Enable Kitchen Order</strong> under{' '}
          <Link className="text-blue-600 underline" to="/settings/module-settings">
            Module Settings
          </Link>
          .
        </p>
      </div>
    );
  }

  return (
    <div className="p-4 md:p-6 space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-bold text-gray-900">Kitchen Screen</h1>
          <p className="text-sm text-slate-500">Grouped by kitchen section · refreshes every 5s</p>
        </div>
        <button
          type="button"
          onClick={() => {
            setLoading(true);
            void loadBoard();
          }}
          className="min-h-[40px] rounded-md border border-slate-300 bg-white px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-50 sm:min-h-0"
        >
          Refresh
        </button>
      </div>

      {error && (
        <div className="rounded-md border border-rose-200 bg-rose-50 px-3 py-2 text-sm text-rose-800">
          {error}
        </div>
      )}

      {loading && stations.length === 0 ? (
        <p className="text-slate-500">Loading orders…</p>
      ) : stations.length === 0 ? (
        <div className="rounded-lg border border-dashed border-slate-300 bg-slate-50 px-6 py-12 text-center text-slate-500">
          No pending kitchen items.
        </div>
      ) : (
        <div className="grid gap-4 lg:grid-cols-2 xl:grid-cols-3">
          {stations.map((station) => (
            <section
              key={`${station.kitchenSectionId ?? 'x'}-${station.kitchenStation}`}
              className="rounded-lg border border-slate-200 bg-white shadow-sm"
            >
              <header className="border-b border-slate-200 bg-slate-50 px-4 py-3">
                <h2 className="font-semibold text-slate-900">{station.kitchenStation}</h2>
                <p className="text-xs text-slate-500">{station.items.length} item(s)</p>
              </header>
              <ul className="divide-y divide-slate-100">
                {station.items.map((item) => (
                  <li key={item.itemId} className="px-4 py-3 space-y-2">
                    <div className="flex items-start justify-between gap-2">
                      <div>
                        {item.tableName && (
                          <span className="mb-1 inline-block rounded bg-slate-800 px-2 py-0.5 text-xs font-semibold text-white">
                            {item.tableName}
                          </span>
                        )}
                        <p className="font-medium text-slate-900">
                          <span className="mr-2 inline-block min-w-[1.5rem] text-slate-500">
                            {Number.isInteger(item.qty) ? item.qty : item.qty.toFixed(2)}×
                          </span>
                          {item.productName}
                        </p>
                        <p className="text-xs text-slate-500">
                          {item.ticketNo}
                          {item.notes ? ` · ${item.notes}` : ''}
                        </p>
                      </div>
                      <span
                        className={`shrink-0 rounded border px-2 py-0.5 text-xs font-medium ${
                          STATUS_STYLES[item.status] ?? STATUS_STYLES.Pending
                        }`}
                      >
                        {item.status}
                      </span>
                    </div>
                    <div className="flex flex-wrap gap-1.5">
                      {item.status !== 'Preparing' && (
                        <StatusBtn
                          disabled={busyItemId === item.itemId}
                          onClick={() => void setStatus(item, 'Preparing')}
                        >
                          Preparing
                        </StatusBtn>
                      )}
                      {item.status !== 'Ready' && (
                        <StatusBtn
                          disabled={busyItemId === item.itemId}
                          onClick={() => void setStatus(item, 'Ready')}
                          primary
                        >
                          Ready
                        </StatusBtn>
                      )}
                      {kotPrintEnabled && (
                        <StatusBtn disabled={busyItemId === item.itemId} onClick={() => void handlePrint(item)}>
                          Print KOT
                        </StatusBtn>
                      )}
                    </div>
                  </li>
                ))}
              </ul>
            </section>
          ))}
        </div>
      )}
    </div>
  );
};

const StatusBtn: React.FC<{
  children: React.ReactNode;
  onClick: () => void;
  disabled?: boolean;
  primary?: boolean;
}> = ({ children, onClick, disabled, primary }) => (
  <button
    type="button"
    disabled={disabled}
    onClick={onClick}
    className={`min-h-[40px] rounded px-3.5 py-1.5 text-sm font-medium disabled:opacity-50 sm:min-h-0 sm:px-2.5 sm:py-1 sm:text-xs ${
      primary
        ? 'bg-emerald-600 text-white hover:bg-emerald-700'
        : 'border border-slate-300 bg-white text-slate-700 hover:bg-slate-50'
    }`}
  >
    {children}
  </button>
);

export default KitchenScreenPage;
