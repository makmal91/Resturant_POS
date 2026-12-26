import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import DataTable, { type Action, type Column } from '../../components/DataTable';
import { useAuth } from '../../contexts/AuthContext';
import { useConfirmDialog } from '../../contexts/ConfirmDialogContext';
import SearchableSelect from '../../components/forms/SearchableSelect';
import { useModuleCrudAccess } from '../../hooks/useModuleCrudAccess';
import { useModuleSettings } from '../../hooks/useModuleSettings';
import { getApiErrorMessage } from '../../services/api';
import { hasBranchContext } from '../../types/permissions';
import { warehouseService, type WarehouseItem } from '../warehouse/warehouseService';
import {
  productPackingService,
  type PackableProduct,
  type PackingDto,
  type PackingMaterialOption,
  type PackingListItem,
} from './productPackingService';
import { toDateInput } from '../../utils/localDate';

const formatMoney = (value: number) =>
  value.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 });

const formatQty = (value: number) => +value.toFixed(4);

const todayInput = () => toDateInput();

interface DraftLine {
  productId: number;
  /** Quantity for ONE pack, in the chosen unit. */
  quantity: number;
  /** ProductUnit id of the material; null = base unit. */
  unitId: number | null;
}

const emptyLine = (): DraftLine => ({ productId: 0, quantity: 1, unitId: null });

const PackingPage: React.FC = () => {
  const { user } = useAuth();
  const { showConfirm } = useConfirmDialog();
  const { selectedBranchId, canAdd, canRemove, getWriteBlockMessage } = useModuleCrudAccess('Products.Packing');
  const branchId = hasBranchContext(selectedBranchId) && selectedBranchId !== null ? selectedBranchId : 0;
  const businessId = (user as { businessId?: number })?.businessId ?? 1;
  const productSettings = useModuleSettings('product', branchId > 0 ? branchId : undefined);
  const packingEnabled = productSettings.getBool('EnablePacking');
  // Wait for the setting before calling the API (it refuses when packing is off).
  const canLoad = branchId > 0 && !productSettings.loading && packingEnabled;

  // List state (server-side paging / search / sort)
  const [items, setItems] = useState<PackingListItem[]>([]);
  const [listLoading, setListLoading] = useState(false);
  const [searchTerm, setSearchTerm] = useState('');
  const [currentPage, setCurrentPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [totalRecords, setTotalRecords] = useState(0);
  const [totalPages, setTotalPages] = useState(0);
  const [sortColumn, setSortColumn] = useState<string | null>(null);
  const [sortDirection, setSortDirection] = useState<'asc' | 'desc'>('asc');

  // Catalog
  const [packable, setPackable] = useState<PackableProduct[]>([]);
  const [warehouses, setWarehouses] = useState<WarehouseItem[]>([]);
  const [materialOptions, setMaterialOptions] = useState<PackingMaterialOption[]>([]);
  const [lines, setLines] = useState<DraftLine[]>([emptyLine()]);

  // Drawer / form state
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [drawerRendered, setDrawerRendered] = useState(false);
  const [drawerVisible, setDrawerVisible] = useState(false);
  const [viewing, setViewing] = useState<PackingDto | null>(null);
  const [productId, setProductId] = useState(0);
  const [warehouseId, setWarehouseId] = useState(0);
  const [quantity, setQuantity] = useState(1);
  const [packingDate, setPackingDate] = useState(todayInput());
  const [remarks, setRemarks] = useState('');
  const [formLoading, setFormLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [formError, setFormError] = useState('');
  const [success, setSuccess] = useState('');

  const selectedProduct = useMemo(() => packable.find((p) => p.id === productId) ?? null, [packable, productId]);

  const loadList = useCallback(async () => {
    if (!canLoad) return;
    setListLoading(true);
    try {
      const res = await productPackingService.list(branchId, {
        page: currentPage,
        pageSize,
        search: searchTerm.trim() || undefined,
        sortBy: sortColumn ?? undefined,
        sortDirection: sortColumn ? sortDirection : undefined,
      });
      setItems(res.items);
      setTotalRecords(res.totalRecords);
      setTotalPages(res.totalPages);
    } catch (err) {
      setItems([]);
      setError(getApiErrorMessage(err, 'Failed to load packing entries.'));
    } finally {
      setListLoading(false);
    }
  }, [branchId, canLoad, currentPage, pageSize, searchTerm, sortColumn, sortDirection]);

  const loadCatalog = useCallback(async () => {
    if (!canLoad) return;
    try {
      const [products, whRes, materials] = await Promise.all([
        productPackingService.getPackableProducts(branchId),
        warehouseService.getAllActive(branchId),
        productPackingService.getMaterialOptions(branchId),
      ]);
      setPackable(products);
      setMaterialOptions(materials);
      setWarehouses(Array.isArray(whRes.data) ? whRes.data : []);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load products or warehouses.'));
    }
  }, [branchId, canLoad]);

  useEffect(() => {
    const timer = setTimeout(() => void loadList(), searchTerm ? 300 : 0);
    return () => clearTimeout(timer);
  }, [loadList, searchTerm]);

  useEffect(() => {
    void loadCatalog();
  }, [loadCatalog]);

  useEffect(() => {
    setCurrentPage(1);
  }, [selectedBranchId]);

  // Slide-in animation, same behaviour as the shared FormModal drawer.
  useEffect(() => {
    if (drawerOpen) {
      setDrawerRendered(true);
      const frame = window.requestAnimationFrame(() =>
        window.requestAnimationFrame(() => setDrawerVisible(true)),
      );
      return () => window.cancelAnimationFrame(frame);
    }
    setDrawerVisible(false);
    const timer = window.setTimeout(() => setDrawerRendered(false), 300);
    return () => window.clearTimeout(timer);
  }, [drawerOpen]);

  useEffect(() => {
    if (!drawerRendered) return undefined;
    const previous = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    return () => {
      document.body.style.overflow = previous;
    };
  }, [drawerRendered]);

  useEffect(() => {
    if (!success) return undefined;
    const timer = window.setTimeout(() => setSuccess(''), 4000);
    return () => window.clearTimeout(timer);
  }, [success]);

  const openCreate = () => {
    const block = getWriteBlockMessage();
    if (!canAdd || block) {
      setError(block ?? 'You do not have permission to create packing entries.');
      return;
    }
    setViewing(null);
    setProductId(0);
    setLines([emptyLine()]);
    setWarehouseId(warehouses.length === 1 ? warehouses[0].id : 0);
    setQuantity(1);
    setPackingDate(todayInput());
    setRemarks('');
    setFormError('');
    setError('');
    setDrawerOpen(true);
  };

  const openView = async (row: PackingListItem) => {
    setFormError('');
    setError('');
    setFormLoading(true);
    setDrawerOpen(true);
    const detail = await productPackingService.getById(row.id, branchId);
    setViewing(detail ?? { ...row, materials: [] });
    setFormLoading(false);
  };

  const closeDrawer = () => setDrawerOpen(false);

  const handleSave = async () => {
    if (branchId <= 0) return;
    if (!productId) {
      setFormError('Select the product to pack.');
      return;
    }
    if (!warehouseId) {
      setFormError('Select a warehouse.');
      return;
    }
    if (!(Number(quantity) > 0)) {
      setFormError('Enter how many packs to make.');
      return;
    }
    const cleanLines = lines.filter((l) => l.productId > 0 || l.quantity !== 1);
    if (cleanLines.length === 0 || cleanLines.some((l) => l.productId <= 0 || !(l.quantity > 0))) {
      setFormError('Add the raw materials used for one pack, each with a quantity greater than zero.');
      return;
    }
    setSaving(true);
    setFormError('');
    try {
      await productPackingService.create(
        {
          materials: cleanLines.map((l) => {
            const opt = optionById.get(l.productId);
            const validUnitId = opt?.units.some((u) => u.id === l.unitId) ? l.unitId : null;
            return { productId: l.productId, quantity: Number(l.quantity), unitId: validUnitId };
          }),
          businessId,
          branchId,
          productId,
          warehouseId,
          quantity: Number(quantity),
          packingDate: new Date(packingDate).toISOString(),
          remarks: remarks.trim() || undefined,
        },
        branchId,
      );
      setSuccess('Packing saved. Raw materials went out and the packed stock came in.');
      setDrawerOpen(false);
      await Promise.all([loadList(), loadCatalog()]);
    } catch (err) {
      setFormError(getApiErrorMessage(err, 'Failed to save packing.'));
    } finally {
      setSaving(false);
    }
  };

  const handleCancel = (row: PackingListItem) => {
    const block = getWriteBlockMessage();
    if (!canRemove || block) {
      setError(block ?? 'You do not have permission to cancel packing entries.');
      return;
    }
    showConfirm({
      title: 'Cancel packing',
      message:
        'Cancel this packing? Raw materials come back into stock and the packed units are removed. ' +
        'This works only while the packed units are still in stock.',
      highlightText: `${row.packingNo} · ${row.productName}`,
      variant: 'danger',
      confirmLabel: 'Cancel packing',
      onConfirm: async () => {
        try {
          await productPackingService.cancel(row.id, branchId);
          setSuccess('Packing cancelled.');
          await Promise.all([loadList(), loadCatalog()]);
        } catch (err) {
          setError(getApiErrorMessage(err, 'Failed to cancel packing.'));
        }
      },
    });
  };

  const optionById = useMemo(() => new Map(materialOptions.map((o) => [o.id, o])), [materialOptions]);

  const updateLine = (index: number, patch: Partial<DraftLine>) =>
    setLines((prev) => prev.map((l, i) => (i === index ? { ...l, ...patch } : l)));

  /** Choosing a product pre-fills its recipe (if any); otherwise the user types the materials. */
  const selectProduct = (id: number) => {
    setProductId(id);
    const product = packable.find((p) => p.id === id);
    const fromRecipe: DraftLine[] = (product?.materials ?? []).map((m) => {
      const base = optionById.get(m.productId)?.units.find((u) => u.isBaseUnit);
      return { productId: m.productId, quantity: m.quantityPerPack, unitId: base?.id ?? null };
    });
    setLines(fromRecipe.length > 0 ? fromRecipe : [emptyLine()]);
  };

  /** Material quantity for one pack, in the material's base unit. */
  const perPackBase = (line: DraftLine) => {
    const opt = optionById.get(line.productId);
    const unit = opt?.units.find((u) => u.id === line.unitId);
    return line.quantity * (unit && unit.conversionFactor > 0 ? unit.conversionFactor : 1);
  };

  // Preview for a new packing: what will go out for the chosen quantity.
  const previewRows = useMemo(
    () =>
      lines
        .filter((l) => l.productId > 0 && l.quantity > 0 && optionById.has(l.productId))
        .map((l) => {
          const opt = optionById.get(l.productId)!;
          const perPack = perPackBase(l);
          const total = perPack * (Number(quantity) || 0);
          return {
            key: l.productId,
            name: opt.productName,
            unit: opt.baseUnitName,
            perPack,
            total,
            cost: total * (opt.costPrice || 0),
          };
        }),
    // perPackBase only reads optionById and the line itself.
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [lines, quantity, optionById],
  );
  const previewCost = previewRows.reduce((sum, r) => sum + r.cost, 0);
  const previewUnitCost = Number(quantity) > 0 ? previewCost / Number(quantity) : 0;

  const columns: Column<PackingListItem>[] = [
    { key: 'packingNo', header: 'Packing No', sortable: true },
    { key: 'product', header: 'Product', sortable: true, render: (_v, row) => row.productName },
    { key: 'warehouseName', header: 'Warehouse' },
    {
      key: 'quantity',
      header: 'Packs',
      sortable: true,
      render: (_v, row) => `${formatQty(row.quantity)} ${row.baseUnitName}`,
    },
    { key: 'totalCost', header: 'Cost', sortable: true, render: (v) => formatMoney(Number(v)) },
    {
      key: 'packingDate',
      header: 'Date',
      sortable: true,
      render: (v) => new Date(String(v)).toLocaleDateString(),
    },
    {
      key: 'isCancelled',
      header: 'Status',
      render: (v) => (
        <span
          className={`inline-flex rounded-full px-2 py-0.5 text-xs font-medium ${
            v ? 'bg-gray-100 text-gray-600' : 'bg-emerald-100 text-emerald-800'
          }`}
        >
          {v ? 'Cancelled' : 'Done'}
        </span>
      ),
    },
  ];

  const actions: Action<PackingListItem>[] = [
    { label: 'View', variant: 'primary', onClick: (r) => void openView(r) },
    { label: 'Cancel', variant: 'danger', onClick: handleCancel, hidden: (r) => !canRemove || r.isCancelled },
  ];

  if (branchId <= 0) {
    return <div className="p-4 text-sm text-gray-700 sm:p-6">Select a branch to manage packing.</div>;
  }

  if (!productSettings.loading && !packingEnabled) {
    return (
      <div className="p-4 sm:p-6">
        <div className="rounded-md border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-900">
          <strong>Packing</strong> is not enabled for this business. Contact your provider to enable it.
        </div>
      </div>
    );
  }

  const isViewing = viewing !== null;

  return (
    <div className="space-y-4">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
        <div>
          <h1 className="text-2xl font-bold text-gray-900 sm:text-3xl">Packing</h1>
          <p className="mt-1 text-sm text-gray-600">
            Turn raw materials into packed stock. A recipe, if the product has one, fills the materials for you.{' '}
            <Link to="/products" className="text-blue-600 hover:underline">
              Go to Products
            </Link>
          </p>
        </div>
        <button
          type="button"
          onClick={openCreate}
          disabled={!canAdd}
          className="inline-flex w-full items-center justify-center rounded-md bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-60 sm:w-auto"
        >
          New Packing
        </button>
      </div>

      {error && (
        <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-2 text-sm text-red-700">{error}</div>
      )}
      {success && (
        <div className="rounded-lg border border-emerald-200 bg-emerald-50 px-4 py-2 text-sm text-emerald-800">
          {success}
        </div>
      )}

      <DataTable
        data={items}
        columns={columns}
        actions={actions}
        loading={listLoading}
        searchPlaceholder="Search packing..."
        searchTerm={searchTerm}
        onSearchChange={(value) => {
          setSearchTerm(value);
          setCurrentPage(1);
        }}
        pagination
        serverSide
        pageSize={pageSize}
        pageSizeOptions={[10, 25, 50]}
        onPageSizeChange={(size) => {
          setPageSize(size);
          setCurrentPage(1);
        }}
        totalRecords={totalRecords}
        totalPages={totalPages}
        currentPage={currentPage}
        onPageChange={setCurrentPage}
        sortColumn={sortColumn}
        sortDirection={sortDirection}
        onSortChange={(column, direction) => {
          setSortColumn(column);
          setSortDirection(direction);
          setCurrentPage(1);
        }}
        emptyMessage="No packing yet. Click New Packing to make your first packs."
      />

      {drawerRendered && (
        <>
          <div
            className={`fixed inset-0 z-40 bg-black transition-opacity duration-300 ease-in-out ${
              drawerVisible ? 'bg-opacity-50' : 'bg-opacity-0'
            }`}
            onClick={closeDrawer}
            aria-hidden="true"
          />
          <div
            role="dialog"
            aria-modal="true"
            className={`fixed inset-y-0 right-0 z-50 flex h-full w-full max-w-4xl flex-col overflow-hidden border-l border-gray-200 bg-white shadow-2xl transition-transform duration-300 ease-in-out ${
              drawerVisible ? 'translate-x-0' : 'translate-x-full'
            }`}
            onClick={(e) => e.stopPropagation()}
          >
            <div className="z-10 flex shrink-0 items-center justify-between border-b border-gray-200 bg-white px-4 py-4 sm:px-6">
              <div className="min-w-0">
                <h2 className="truncate text-xl font-semibold text-gray-900">
                  {isViewing ? `Packing ${viewing.packingNo}` : 'New Packing'}
                </h2>
                <p className="mt-0.5 text-sm text-gray-500">
                  {isViewing ? 'Details of this packing' : 'Choose what to pack and how many'}
                </p>
              </div>
              <button title="Close panel"
                type="button"
                onClick={closeDrawer}
                className="rounded-lg p-2 text-gray-400 transition-colors hover:bg-gray-100 hover:text-gray-600"
                aria-label="Close panel"
              >
                <svg className="h-6 w-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            {formError && (
              <div className="shrink-0 border-b border-red-200 bg-red-50 px-4 py-3 sm:px-6">
                <p className="text-sm text-red-700">{formError}</p>
              </div>
            )}

            <div className="min-h-0 flex-1 space-y-4 overflow-y-auto p-4 sm:p-6">
              {formLoading ? (
                <p className="text-sm text-gray-500">Loading…</p>
              ) : isViewing ? (
                <>
                  <div className="grid grid-cols-1 gap-3 text-sm sm:grid-cols-2 lg:grid-cols-3">
                    <div>
                      <p className="text-xs text-gray-500">Product</p>
                      <p className="font-medium text-gray-900">{viewing.productName}</p>
                    </div>
                    <div>
                      <p className="text-xs text-gray-500">Packs made</p>
                      <p className="font-medium text-gray-900">
                        {formatQty(viewing.quantity)} {viewing.baseUnitName}
                      </p>
                    </div>
                    <div>
                      <p className="text-xs text-gray-500">Warehouse</p>
                      <p className="font-medium text-gray-900">{viewing.warehouseName}</p>
                    </div>
                    <div>
                      <p className="text-xs text-gray-500">Date</p>
                      <p className="font-medium text-gray-900">{new Date(viewing.packingDate).toLocaleDateString()}</p>
                    </div>
                    <div>
                      <p className="text-xs text-gray-500">Cost per pack</p>
                      <p className="font-medium text-gray-900">{formatMoney(viewing.unitCost)}</p>
                    </div>
                    <div>
                      <p className="text-xs text-gray-500">Total cost</p>
                      <p className="font-medium text-gray-900">{formatMoney(viewing.totalCost)}</p>
                    </div>
                    {viewing.isCancelled && (
                      <div className="sm:col-span-2 lg:col-span-3">
                        <span className="inline-flex rounded-full bg-gray-100 px-2 py-0.5 text-xs font-medium text-gray-600">
                          Cancelled — materials were returned to stock
                        </span>
                      </div>
                    )}
                    {viewing.remarks && (
                      <div className="sm:col-span-2 lg:col-span-3">
                        <p className="text-xs text-gray-500">Remarks</p>
                        <p className="text-gray-900">{viewing.remarks}</p>
                      </div>
                    )}
                  </div>

                  <MaterialsTable
                    rows={viewing.materials.map((m) => ({
                      key: m.productId,
                      name: m.productName,
                      unit: m.baseUnitName,
                      perPack: m.quantityPerPack,
                      total: m.totalQuantity,
                      cost: m.totalCost,
                    }))}
                    totalCost={viewing.totalCost}
                    title="Raw materials used"
                  />
                </>
              ) : (
                <>
                  <div className="grid grid-cols-1 gap-3 md:grid-cols-2 lg:grid-cols-3">
                    <div className="md:col-span-2 lg:col-span-1">
                      <label className="mb-1 block text-sm font-medium text-gray-700">Product to pack</label>
                      <SearchableSelect
                        label="Product to pack"
                        hideLabel
                        variant="compact"
                        name="packProduct"
                        value={productId || ''}
                        onChange={(_name, value) => selectProduct(Number(value) || 0)}
                        placeholder="Select product…"
                        options={packable.map((p) => ({ label: p.productName, value: p.id, hint: p.baseUnitName }))}
                      />
                      {packable.length === 0 && (
                        <p className="mt-1 text-xs text-amber-700">
                          No product to pack yet. Tick &quot;Track this item&apos;s own stock&quot; on the product
                          you want to pack.
                        </p>
                      )}
                    </div>
                    <div>
                      <label className="mb-1 block text-sm font-medium text-gray-700">Warehouse</label>
                      <select
                        value={warehouseId || ''}
                        onChange={(e) => setWarehouseId(Number(e.target.value) || 0)}
                        className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none"
                      >
                        <option value="">Select warehouse…</option>
                        {warehouses.map((w) => (
                          <option key={w.id} value={w.id}>
                            {w.name}
                          </option>
                        ))}
                      </select>
                    </div>
                    <div>
                      <label className="mb-1 block text-sm font-medium text-gray-700">
                        Packs to make{selectedProduct ? ` (${selectedProduct.baseUnitName})` : ''}
                      </label>
                      <input
                        type="number"
                        min={0.0001}
                        step="any"
                        value={quantity}
                        onChange={(e) => setQuantity(Number(e.target.value) || 0)}
                        className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none"
                      />
                    </div>
                    <div>
                      <label className="mb-1 block text-sm font-medium text-gray-700">Date</label>
                      <input
                        type="date"
                        value={packingDate}
                        onChange={(e) => setPackingDate(e.target.value)}
                        className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none"
                      />
                    </div>
                    <div className="md:col-span-2">
                      <label className="mb-1 block text-sm font-medium text-gray-700">Remarks</label>
                      <input
                        value={remarks}
                        onChange={(e) => setRemarks(e.target.value)}
                        className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none"
                      />
                    </div>
                  </div>

                  {productId > 0 && (
                    <>
                      <div className="rounded-lg border border-gray-200">
                        <div className="flex items-center justify-between border-b border-gray-200 bg-gray-50 px-3 py-2">
                          <h4 className="text-sm font-semibold text-gray-800">Raw materials for ONE pack</h4>
                          <button
                            type="button"
                            onClick={() => setLines((prev) => [...prev, emptyLine()])}
                            className="text-sm font-medium text-blue-600 hover:underline"
                          >
                            + Add material
                          </button>
                        </div>
                        <div className="space-y-3 p-3">
                          <p className="text-xs text-gray-500">
                            {selectedProduct && selectedProduct.materials.length > 0
                              ? 'Filled from the product recipe. You can change it for this packing.'
                              : 'This product has no recipe, so add the raw materials used for one pack.'}
                          </p>
                          <div className="hidden grid-cols-12 gap-2 text-xs font-semibold uppercase tracking-wide text-gray-500 sm:grid">
                            <span className="col-span-5">Material</span>
                            <span className="col-span-3">Qty per pack</span>
                            <span className="col-span-3">Unit</span>
                            <span className="col-span-1" />
                          </div>

                          {lines.map((line, index) => {
                            const opt = optionById.get(line.productId);
                            const baseUnit = opt?.units.find((u) => u.isBaseUnit);
                            const validUnitId = opt?.units.some((u) => u.id === line.unitId) ? line.unitId : null;
                            const unitValue = validUnitId ?? baseUnit?.id ?? '';
                            const chosen = opt?.units.find((u) => u.id === unitValue);
                            const showConversion = opt && chosen && !chosen.isBaseUnit && line.quantity > 0;
                            return (
                              <div
                                key={index}
                                className="space-y-1 rounded-lg border border-gray-200 p-3 sm:border-0 sm:p-0"
                              >
                                <div className="grid grid-cols-1 items-center gap-2 sm:grid-cols-12">
                                  <div className="sm:col-span-5">
                                    <SearchableSelect
                                      label="Material"
                                      hideLabel
                                      variant="compact"
                                      name={`packMaterial${index}`}
                                      value={line.productId || ''}
                                      onChange={(_name, value) =>
                                        updateLine(index, { productId: Number(value) || 0, unitId: null })
                                      }
                                      placeholder="Material…"
                                      options={materialOptions
                                        .filter((o) => o.id !== productId)
                                        .map((o) => ({ label: o.productName, value: o.id, hint: o.baseUnitName }))}
                                    />
                                  </div>
                                  <input
                                    type="number"
                                    min={0.0001}
                                    step="any"
                                    value={line.quantity}
                                    onChange={(e) => updateLine(index, { quantity: Number(e.target.value) || 0 })}
                                    className="min-w-0 rounded-lg border border-gray-300 px-2 py-2 text-sm sm:col-span-3"
                                    placeholder="Qty"
                                  />
                                  <select
                                    value={unitValue}
                                    disabled={!opt}
                                    onChange={(e) => updateLine(index, { unitId: Number(e.target.value) || null })}
                                    className="rounded-lg border border-gray-300 px-2 py-2 text-sm disabled:bg-gray-100 sm:col-span-3"
                                  >
                                    {!opt && <option value="">Unit</option>}
                                    {opt?.units.map((u) => (
                                      <option key={u.id} value={u.id}>
                                        {u.unitName}
                                        {u.isBaseUnit ? ' (base)' : ''}
                                      </option>
                                    ))}
                                  </select>
                                  <button title="Remove material"
                                    type="button"
                                    onClick={() => setLines((prev) => prev.filter((_, i) => i !== index))}
                                    className="rounded-lg border border-red-200 py-2 text-sm text-red-600 sm:col-span-1"
                                    aria-label="Remove material"
                                  >
                                    ✕
                                  </button>
                                </div>
                                {showConversion && (
                                  <p className="text-xs text-gray-500">
                                    = {formatQty(perPackBase(line))} {opt.baseUnitName} per pack.
                                  </p>
                                )}
                              </div>
                            );
                          })}
                        </div>
                      </div>

                      {previewRows.length > 0 && (
                        <MaterialsTable
                          rows={previewRows}
                          totalCost={previewCost}
                          title={`Raw materials that will go out for ${formatQty(Number(quantity) || 0)} pack(s)`}
                        />
                      )}
                      <p className="text-sm text-gray-700">
                        Cost per pack: <strong>{formatMoney(previewUnitCost)}</strong>
                      </p>
                    </>
                  )}
                </>
              )}
            </div>

            <div className="flex shrink-0 flex-col-reverse gap-2 border-t border-gray-200 bg-white px-4 py-3 sm:flex-row sm:justify-end sm:px-6">
              <button
                type="button"
                onClick={closeDrawer}
                className="rounded-lg border border-gray-300 px-4 py-2 text-sm text-gray-700 hover:bg-gray-50"
              >
                {isViewing ? 'Close' : 'Cancel'}
              </button>
              {!isViewing && (
                <button
                  type="button"
                  disabled={saving || formLoading}
                  onClick={() => void handleSave()}
                  className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white disabled:opacity-40"
                >
                  {saving ? 'Saving…' : 'Make Packs'}
                </button>
              )}
            </div>
          </div>
        </>
      )}
    </div>
  );
};

interface MaterialRow {
  key: number;
  name: string;
  unit: string;
  perPack: number;
  total: number;
  cost: number;
}

const MaterialsTable: React.FC<{ rows: MaterialRow[]; totalCost: number; title: string }> = ({
  rows,
  totalCost,
  title,
}) => (
  <div className="rounded-lg border border-gray-200">
    <div className="border-b border-gray-200 bg-gray-50 px-3 py-2">
      <h4 className="text-sm font-semibold text-gray-800">{title}</h4>
    </div>
    <div className="overflow-x-auto">
      <table className="min-w-full text-sm">
        <thead>
          <tr className="text-left text-xs uppercase tracking-wide text-gray-500">
            <th className="px-3 py-2">Material</th>
            <th className="px-3 py-2 text-right">Per pack</th>
            <th className="px-3 py-2 text-right">Total</th>
            <th className="px-3 py-2 text-right">Cost</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-gray-100">
          {rows.map((r) => (
            <tr key={r.key}>
              <td className="px-3 py-2 text-gray-900">{r.name}</td>
              <td className="whitespace-nowrap px-3 py-2 text-right text-gray-700">
                {formatQty(r.perPack)} {r.unit}
              </td>
              <td className="whitespace-nowrap px-3 py-2 text-right text-gray-700">
                {formatQty(r.total)} {r.unit}
              </td>
              <td className="whitespace-nowrap px-3 py-2 text-right text-gray-700">{formatMoney(r.cost)}</td>
            </tr>
          ))}
        </tbody>
        <tfoot>
          <tr className="border-t border-gray-200 font-semibold text-gray-900">
            <td className="px-3 py-2" colSpan={3}>
              Total cost
            </td>
            <td className="whitespace-nowrap px-3 py-2 text-right">{formatMoney(totalCost)}</td>
          </tr>
        </tfoot>
      </table>
    </div>
  </div>
);

export default PackingPage;
