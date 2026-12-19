import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { useBranchStore } from '../../stores/useBranchStore';
import { useModuleSettings } from '../../hooks/useModuleSettings';
import { useBusinessCurrency } from '../../hooks/useBusinessCurrency';
import { getApiErrorMessage } from '../../services/api';
import {
  tableService,
  type FloorTable,
  type TableOrder,
  type TableOrderItem,
} from './tableService';
import { productService } from '../product/productService';
import { maybePrintKot } from '../kitchen/maybePrintKot';

type ActionMode = 'idle' | 'transfer' | 'merge' | 'split' | 'addItems';

const STATUS_STYLES: Record<string, { bg: string; border: string; text: string; label: string }> = {
  Available: { bg: 'bg-emerald-50', border: 'border-emerald-300', text: 'text-emerald-800', label: 'Available' },
  Occupied: { bg: 'bg-rose-50', border: 'border-rose-300', text: 'text-rose-800', label: 'Occupied' },
  Reserved: { bg: 'bg-amber-50', border: 'border-amber-300', text: 'text-amber-800', label: 'Reserved' },
  Held: { bg: 'bg-violet-50', border: 'border-violet-300', text: 'text-violet-800', label: 'Held' },
  Maintenance: { bg: 'bg-slate-100', border: 'border-slate-300', text: 'text-slate-700', label: 'Maintenance' },
};

interface ProductHit {
  id: number;
  productName: string;
  sellingPrice: number;
}

const TableManagementPage: React.FC = () => {
  const { fmt } = useBusinessCurrency();
  const selectedBranchId = useBranchStore((s) => s.selectedBranchId);
  const branchId =
    selectedBranchId !== null && selectedBranchId > 0 ? selectedBranchId : undefined;

  const { getBool, loading: settingsLoading } = useModuleSettings('restaurant', branchId);
  const enabled =
    getBool('IsRestaurantEnabled') && getBool('EnableTableManagement');
  const splitEnabled = getBool('EnableSplitBill');
  const kotPrintEnabled =
    getBool('IsRestaurantEnabled') &&
    getBool('EnableKitchenOrder') &&
    getBool('EnableKotPrint');

  const [tables, setTables] = useState<FloorTable[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');
  const [selected, setSelected] = useState<FloorTable | null>(null);
  const [order, setOrder] = useState<TableOrder | null>(null);
  const [actionMode, setActionMode] = useState<ActionMode>('idle');
  const [busy, setBusy] = useState(false);

  const [showCreate, setShowCreate] = useState(false);
  const [newName, setNewName] = useState('');
  const [newCapacity, setNewCapacity] = useState(4);

  const [productQuery, setProductQuery] = useState('');
  const [productHits, setProductHits] = useState<ProductHit[]>([]);
  const [splitIds, setSplitIds] = useState<number[]>([]);

  const loadFloor = useCallback(async () => {
    if (!enabled || !branchId) {
      setTables([]);
      setLoading(false);
      return;
    }
    setLoading(true);
    setError('');
    try {
      const data = await tableService.getFloor(branchId);
      setTables(data);
    } catch (err) {
      setTables([]);
      setError(getApiErrorMessage(err, 'Failed to load tables.'));
    } finally {
      setLoading(false);
    }
  }, [enabled, branchId]);

  useEffect(() => {
    void loadFloor();
  }, [loadFloor]);

  useEffect(() => {
    if (!success) return;
    const t = window.setTimeout(() => setSuccess(''), 3500);
    return () => window.clearTimeout(t);
  }, [success]);

  const counts = useMemo(() => {
    const c = { Available: 0, Occupied: 0, Reserved: 0, Held: 0 };
    for (const t of tables) {
      const key = (t.status in c ? t.status : 'Occupied') as keyof typeof c;
      if (key in c) c[key] += 1;
    }
    return c;
  }, [tables]);

  const run = async (fn: () => Promise<void>, okMsg: string) => {
    setBusy(true);
    setError('');
    try {
      await fn();
      setSuccess(okMsg);
      await loadFloor();
    } catch (err) {
      setError(getApiErrorMessage(err, 'Action failed.'));
    } finally {
      setBusy(false);
    }
  };

  const selectTable = async (table: FloorTable) => {
    setSelected(table);
    setOrder(null);
    setActionMode('idle');
    setSplitIds([]);
    if (table.activeOrderId) {
      try {
        const o = await tableService.getOrder(table.id, branchId);
        setOrder(o);
      } catch {
        setOrder(null);
      }
    }
  };

  const handleOpen = () => {
    if (!selected) return;
    void run(async () => {
      const o = await tableService.open(selected.id, 2, branchId);
      setOrder(o);
      setSelected({ ...selected, status: 'Occupied', activeOrderId: o.id });
    }, `Opened ${selected.name}`);
  };

  const handleHold = () => {
    if (!order) return;
    void run(async () => {
      const o = await tableService.hold(order.id, branchId);
      setOrder(o);
    }, 'Order held');
  };

  const handleResume = () => {
    if (!order) return;
    void run(async () => {
      const o = await tableService.resume(order.id, branchId);
      setOrder(o);
    }, 'Order resumed');
  };

  const handleClose = () => {
    if (!order) return;
    void run(async () => {
      await tableService.close(order.id, branchId);
      setOrder(null);
      setSelected(null);
    }, 'Order closed — table available');
  };

  const handleReserve = () => {
    if (!selected) return;
    void run(async () => {
      await tableService.reserve(selected.id, branchId);
    }, `${selected.name} reserved`);
  };

  const handleUnreserve = () => {
    if (!selected) return;
    void run(async () => {
      await tableService.unreserve(selected.id, branchId);
    }, 'Reservation cleared');
  };

  const handleCreate = () => {
    if (!branchId || !newName.trim()) return;
    void run(async () => {
      await tableService.create({
        name: newName.trim(),
        capacity: newCapacity,
        branchId,
      });
      setShowCreate(false);
      setNewName('');
      setNewCapacity(4);
    }, 'Table created');
  };

  const handlePickTarget = (target: FloorTable) => {
    if (!selected || !order) return;
    if (actionMode === 'transfer') {
      void run(async () => {
        const o = await tableService.transfer(order.id, target.id, branchId);
        setOrder(o);
        setActionMode('idle');
        setSelected(target);
      }, `Transferred to ${target.name}`);
    } else if (actionMode === 'merge') {
      void run(async () => {
        const o = await tableService.merge(selected.id, target.id, branchId);
        setOrder(o);
        setActionMode('idle');
        setSelected(target);
      }, `Merged into ${target.name}`);
    }
  };

  const searchProducts = async (q: string) => {
    setProductQuery(q);
    if (!branchId || q.trim().length < 1) {
      setProductHits([]);
      return;
    }
    try {
      const res = await productService.getAll(branchId, 1, 8, { search: q.trim() });
      setProductHits(
        (res.data?.products ?? []).slice(0, 8).map((p) => ({
          id: p.id,
          productName: p.productName,
          sellingPrice: p.sellingPrice,
        }))
      );
    } catch {
      setProductHits([]);
    }
  };

  const addProduct = (p: ProductHit) => {
    if (!order) return;
    void run(async () => {
      const o = await tableService.addItems(
        order.id,
        [{ productId: p.id, qty: 1, unitPrice: p.sellingPrice }],
        branchId
      );
      setOrder(o);
      setProductQuery('');
      setProductHits([]);
      setActionMode('idle');
      void maybePrintKot(o.firedKitchenOrderId, branchId, kotPrintEnabled);
    }, `Added ${p.productName}`);
  };

  const handleSplit = () => {
    if (!order || splitIds.length === 0) return;
    const free = tables.find((t) => t.status === 'Available' && t.id !== selected?.id);
    if (!free) {
      setError('Split needs a free table. Make another table Available first.');
      return;
    }
    void run(async () => {
      const o = await tableService.split(order.id, splitIds, free.id, branchId);
      setOrder(o);
      setSplitIds([]);
      setActionMode('idle');
      setSelected(free);
    }, `Bill split onto ${free.name}`);
  };

  const toggleSplitItem = (item: TableOrderItem) => {
    setSplitIds((prev) =>
      prev.includes(item.id) ? prev.filter((id) => id !== item.id) : [...prev, item.id]
    );
  };

  if (settingsLoading) {
    return <div className="p-6 text-sm text-gray-500">Loading settings...</div>;
  }

  if (!enabled) {
    return (
      <div className="p-6">
        <h1 className="text-2xl font-bold text-gray-900">Table Management</h1>
        <div className="mt-4 rounded-xl border border-amber-200 bg-amber-50 px-5 py-4 text-sm text-amber-900">
          Table Management is off. Enable <strong>Restaurant Module</strong> and{' '}
          <strong>Enable Table Management</strong> under{' '}
          <Link to="/settings/module-settings" className="underline font-medium">
            Settings → Module Settings
          </Link>
          .
        </div>
      </div>
    );
  }

  return (
    <div className="flex h-[calc(100vh-4rem)] min-h-0 flex-col bg-slate-50">
      <header className="flex shrink-0 flex-wrap items-center justify-between gap-3 border-b border-slate-200 bg-white px-3 py-3 sm:px-5">
        <div>
          <h1 className="text-xl font-bold text-gray-900">Table Management</h1>
          <p className="text-xs text-gray-500">Floor view · tap a table to act</p>
        </div>
        <div className="flex flex-wrap items-center gap-2 text-xs font-medium">
          {Object.entries(counts).map(([status, count]) => {
            const s = STATUS_STYLES[status] ?? STATUS_STYLES.Available;
            return (
              <span
                key={status}
                className={`inline-flex items-center gap-1.5 rounded-full border px-2.5 py-1 ${s.bg} ${s.border} ${s.text}`}
              >
                <span className="h-2 w-2 rounded-full bg-current opacity-70" />
                {status} {count}
              </span>
            );
          })}
          <button
            type="button"
            onClick={() => setShowCreate(true)}
            className="ml-2 rounded-lg bg-blue-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-blue-700"
          >
            + Add Table
          </button>
          <button
            type="button"
            onClick={() => void loadFloor()}
            className="rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-sm text-slate-700 hover:bg-slate-50"
          >
            Refresh
          </button>
        </div>
      </header>

      {(error || success) && (
        <div className="shrink-0 px-5 pt-3">
          {success && (
            <div className="rounded-lg border border-green-200 bg-green-50 px-4 py-2 text-sm text-green-800">
              {success}
            </div>
          )}
          {error && (
            <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-2 text-sm text-red-800">
              {error}
            </div>
          )}
        </div>
      )}

      {actionMode !== 'idle' && actionMode !== 'addItems' && actionMode !== 'split' && (
        <div className="shrink-0 mx-5 mt-3 rounded-lg border border-blue-200 bg-blue-50 px-4 py-2 text-sm text-blue-900">
          {actionMode === 'transfer' && 'Select an Available table to transfer to.'}
          {actionMode === 'merge' && 'Select another Occupied table to merge into.'}
          <button
            type="button"
            className="ml-3 font-medium underline"
            onClick={() => setActionMode('idle')}
          >
            Cancel
          </button>
        </div>
      )}

      <div className="flex min-h-0 flex-1 flex-col gap-0 lg:flex-row">
        <div className="min-h-0 flex-1 overflow-y-auto p-3 sm:p-5">
          {loading ? (
            <p className="text-sm text-gray-500">Loading floor...</p>
          ) : tables.length === 0 ? (
            <div className="rounded-xl border border-dashed border-slate-300 bg-white p-10 text-center text-sm text-slate-600">
              No tables yet. Click <strong>Add Table</strong> to create the floor.
            </div>
          ) : (
            <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 md:grid-cols-4 xl:grid-cols-5 2xl:grid-cols-6">
              {tables.map((table) => {
                const style = STATUS_STYLES[table.status] ?? STATUS_STYLES.Occupied;
                const isSelected = selected?.id === table.id;
                const pickable =
                  (actionMode === 'transfer' && table.status === 'Available' && table.id !== selected?.id) ||
                  (actionMode === 'merge' &&
                    (table.status === 'Occupied' || table.status === 'Held') &&
                    table.id !== selected?.id);

                return (
                  <button
                    key={table.id}
                    type="button"
                    disabled={busy}
                    onClick={() => {
                      if (actionMode === 'transfer' || actionMode === 'merge') {
                        if (pickable) handlePickTarget(table);
                        return;
                      }
                      void selectTable(table);
                    }}
                    className={`relative flex aspect-[4/3] flex-col items-center justify-center rounded-2xl border-2 p-3 text-center shadow-sm transition ${style.bg} ${style.border} ${style.text} ${
                      isSelected ? 'ring-2 ring-blue-500 ring-offset-2' : 'hover:shadow-md'
                    } ${pickable ? 'animate-pulse ring-2 ring-blue-400' : ''}`}
                  >
                    <span className="text-lg font-bold tracking-tight">{table.name}</span>
                    <span className="mt-1 text-[11px] font-semibold uppercase opacity-80">
                      {style.label}
                    </span>
                    <span className="mt-1 text-xs opacity-70">{table.capacity} seats</span>
                    {table.itemCount > 0 && (
                      <span className="mt-2 rounded-full bg-white/70 px-2 py-0.5 text-[11px] font-medium">
                        {table.itemCount} items · {fmt(table.orderTotal)}
                      </span>
                    )}
                  </button>
                );
              })}
            </div>
          )}
        </div>

        <aside
          className={`${selected ? 'flex' : 'hidden lg:flex'} max-h-[60%] min-h-0 w-full flex-col overflow-y-auto border-t border-slate-200 bg-white lg:max-h-none lg:max-w-md lg:shrink-0 lg:border-l lg:border-t-0`}
        >
          {!selected ? (
            <div className="flex flex-1 items-center justify-center p-6 text-sm text-slate-500">
              Select a table to open, reserve, or manage its order.
            </div>
          ) : (
            <>
              <div className="border-b border-slate-100 px-5 py-4">
                <div className="flex items-start justify-between gap-2">
                  <div>
                    <h2 className="text-lg font-bold text-gray-900">{selected.name}</h2>
                    <p className="text-xs text-gray-500">
                      {selected.capacity} seats · {selected.status}
                      {selected.floor ? ` · ${selected.floor}` : ''}
                    </p>
                  </div>
                  <button
                    type="button"
                    className="text-xs text-slate-500 hover:text-slate-800"
                    onClick={() => {
                      setSelected(null);
                      setOrder(null);
                      setActionMode('idle');
                    }}
                  >
                    Close
                  </button>
                </div>

                <div className="mt-3 flex flex-wrap gap-2">
                  {selected.status === 'Available' && (
                    <>
                      <ActionBtn disabled={busy} onClick={handleOpen} primary>
                        Open Table
                      </ActionBtn>
                      <ActionBtn disabled={busy} onClick={handleReserve}>
                        Reserve
                      </ActionBtn>
                    </>
                  )}
                  {selected.status === 'Reserved' && (
                    <>
                      <ActionBtn disabled={busy} onClick={handleOpen} primary>
                        Open Table
                      </ActionBtn>
                      <ActionBtn disabled={busy} onClick={handleUnreserve}>
                        Unreserve
                      </ActionBtn>
                    </>
                  )}
                  {(selected.status === 'Occupied' || selected.status === 'Held') && order && (
                    <>
                      <ActionBtn disabled={busy} onClick={() => setActionMode('addItems')} primary>
                        Add Items
                      </ActionBtn>
                      {order.status === 'Open' && (
                        <ActionBtn disabled={busy} onClick={handleHold}>
                          Hold
                        </ActionBtn>
                      )}
                      {order.status === 'Held' && (
                        <ActionBtn disabled={busy} onClick={handleResume}>
                          Resume
                        </ActionBtn>
                      )}
                      <ActionBtn disabled={busy} onClick={() => setActionMode('transfer')}>
                        Transfer
                      </ActionBtn>
                      <ActionBtn disabled={busy} onClick={() => setActionMode('merge')}>
                        Merge
                      </ActionBtn>
                      {splitEnabled && (
                        <ActionBtn disabled={busy} onClick={() => setActionMode('split')}>
                          Split Bill
                        </ActionBtn>
                      )}
                      <ActionBtn disabled={busy} onClick={handleClose}>
                        Close Order
                      </ActionBtn>
                    </>
                  )}
                </div>
              </div>

              {actionMode === 'addItems' && (
                <div className="border-b border-slate-100 px-5 py-3">
                  <input
                    type="search"
                    value={productQuery}
                    onChange={(e) => void searchProducts(e.target.value)}
                    placeholder="Search products to add..."
                    className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none"
                    autoFocus
                  />
                  {productHits.length > 0 && (
                    <ul className="mt-2 max-h-40 overflow-y-auto rounded-lg border border-slate-200 bg-white">
                      {productHits.map((p) => (
                        <li key={p.id}>
                          <button
                            type="button"
                            className="flex w-full items-center justify-between px-3 py-2 text-left text-sm hover:bg-slate-50"
                            onClick={() => addProduct(p)}
                          >
                            <span>{p.productName}</span>
                            <span className="text-slate-500">{fmt(p.sellingPrice)}</span>
                          </button>
                        </li>
                      ))}
                    </ul>
                  )}
                </div>
              )}

              <div className="min-h-0 flex-1 overflow-y-auto px-5 py-3">
                {!order ? (
                  <p className="text-sm text-slate-500">No active order on this table.</p>
                ) : (
                  <>
                    <div className="mb-2 flex items-center justify-between text-xs text-slate-500">
                      <span>
                        Order #{order.id} · {order.status}
                      </span>
                      <span className="font-semibold text-gray-900">{fmt(order.subTotal)}</span>
                    </div>
                    {order.items.length === 0 ? (
                      <p className="text-sm text-slate-500">No items yet. Use Add Items.</p>
                    ) : (
                      <ul className="space-y-2">
                        {order.items.map((item) => (
                          <li
                            key={item.id}
                            className={`flex items-start gap-2 rounded-lg border px-3 py-2 text-sm ${
                              splitIds.includes(item.id)
                                ? 'border-blue-300 bg-blue-50'
                                : 'border-slate-100 bg-slate-50'
                            }`}
                          >
                            {actionMode === 'split' && (
                              <input
                                type="checkbox"
                                checked={splitIds.includes(item.id)}
                                onChange={() => toggleSplitItem(item)}
                                className="mt-1"
                              />
                            )}
                            <div className="min-w-0 flex-1">
                              <p className="font-medium text-gray-900">
                                {item.qty}× {item.productName}
                                {item.variantName ? ` (${item.variantName})` : ''}
                              </p>
                              <p className="text-xs text-slate-500">{fmt(item.lineTotal)}</p>
                            </div>
                          </li>
                        ))}
                      </ul>
                    )}
                    {actionMode === 'split' && (
                      <button
                        type="button"
                        disabled={busy || splitIds.length === 0}
                        onClick={handleSplit}
                        className="mt-4 w-full rounded-lg bg-blue-600 py-2 text-sm font-medium text-white disabled:opacity-50"
                      >
                        Split selected items
                      </button>
                    )}
                  </>
                )}
              </div>
            </>
          )}
        </aside>
      </div>

      {showCreate && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4">
          <div className="w-full max-w-sm rounded-xl bg-white p-5 shadow-xl">
            <h3 className="text-lg font-semibold text-gray-900">Add Table</h3>
            <label className="mt-4 block text-sm font-medium text-gray-700">Name</label>
            <input
              value={newName}
              onChange={(e) => setNewName(e.target.value)}
              placeholder="T-01"
              className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
            />
            <label className="mt-3 block text-sm font-medium text-gray-700">Capacity</label>
            <input
              type="number"
              min={1}
              value={newCapacity}
              onChange={(e) => setNewCapacity(Number(e.target.value) || 1)}
              className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
            />
            <div className="mt-5 flex justify-end gap-2">
              <button
                type="button"
                className="rounded-lg px-3 py-2 text-sm text-slate-600 hover:bg-slate-100"
                onClick={() => setShowCreate(false)}
              >
                Cancel
              </button>
              <button
                type="button"
                disabled={busy || !newName.trim()}
                className="rounded-lg bg-blue-600 px-3 py-2 text-sm font-medium text-white disabled:opacity-50"
                onClick={handleCreate}
              >
                Create
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};

const ActionBtn: React.FC<{
  children: React.ReactNode;
  onClick: () => void;
  disabled?: boolean;
  primary?: boolean;
}> = ({ children, onClick, disabled, primary }) => (
  <button
    type="button"
    disabled={disabled}
    onClick={onClick}
    className={`rounded-lg px-2.5 py-1.5 text-xs font-medium disabled:opacity-50 ${
      primary
        ? 'bg-blue-600 text-white hover:bg-blue-700'
        : 'border border-slate-300 bg-white text-slate-700 hover:bg-slate-50'
    }`}
  >
    {children}
  </button>
);

export default TableManagementPage;
