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
import { categoryService } from '../category/categoryService';
import {
  productPackageService,
  type PackageComponentOption,
  type PackageDto,
  type PackageListItem,
} from './productPackageService';

interface DraftLine {
  componentProductId: number;
  quantity: number;
  /** ProductUnit id of the component; null = base unit. */
  unitId: number | null;
}

const emptyLine = (): DraftLine => ({ componentProductId: 0, quantity: 1, unitId: null });

const formatMoney = (value: number) =>
  Number(value ?? 0).toLocaleString(undefined, { minimumFractionDigits: 0, maximumFractionDigits: 2 });

const PackagesPage: React.FC = () => {
  const { user } = useAuth();
  const { showConfirm } = useConfirmDialog();
  const { selectedBranchId, canAdd, canModify, canRemove, getWriteBlockMessage } =
    useModuleCrudAccess('Products.Packages');
  const branchId = hasBranchContext(selectedBranchId) && selectedBranchId !== null ? selectedBranchId : 0;
  const businessId = (user as { businessId?: number })?.businessId ?? 1;
  const productSettings = useModuleSettings('product', branchId > 0 ? branchId : undefined);
  const packagesEnabled = productSettings.getBool('EnablePackages');
  // Wait for the setting before calling the API (it refuses when packages are off).
  const canLoad = branchId > 0 && !productSettings.loading && packagesEnabled;

  // List state (server-side paging / search / sort)
  const [items, setItems] = useState<PackageListItem[]>([]);
  const [listLoading, setListLoading] = useState(false);
  const [searchTerm, setSearchTerm] = useState('');
  const [currentPage, setCurrentPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [totalRecords, setTotalRecords] = useState(0);
  const [totalPages, setTotalPages] = useState(0);
  const [sortColumn, setSortColumn] = useState<string | null>(null);
  const [sortDirection, setSortDirection] = useState<'asc' | 'desc'>('asc');

  // Catalog
  const [components, setComponents] = useState<PackageComponentOption[]>([]);
  const [categories, setCategories] = useState<Array<{ id: number; name: string }>>([]);

  // Drawer / form state
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [drawerRendered, setDrawerRendered] = useState(false);
  const [drawerVisible, setDrawerVisible] = useState(false);
  const [pkg, setPkg] = useState<PackageDto | null>(null);
  const [name, setName] = useState('');
  const [code, setCode] = useState('');
  const [description, setDescription] = useState('');
  const [categoryId, setCategoryId] = useState(0);
  const [sellingPrice, setSellingPrice] = useState(0);
  const [isActive, setIsActive] = useState(true);
  const [lines, setLines] = useState<DraftLine[]>([emptyLine()]);
  const [formLoading, setFormLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [formError, setFormError] = useState('');
  const [success, setSuccess] = useState('');

  const componentById = useMemo(() => new Map(components.map((c) => [c.id, c])), [components]);

  const loadList = useCallback(async () => {
    if (!canLoad) return;
    setListLoading(true);
    try {
      const res = await productPackageService.list(branchId, {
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
      setError(getApiErrorMessage(err, 'Failed to load packages.'));
    } finally {
      setListLoading(false);
    }
  }, [branchId, canLoad, currentPage, pageSize, searchTerm, sortColumn, sortDirection]);

  const loadCatalog = useCallback(async () => {
    if (!canLoad) return;
    try {
      const [comps, catRes] = await Promise.all([
        productPackageService.getComponents(branchId),
        categoryService.getAll(branchId, 1, 200),
      ]);
      setComponents(comps);
      const cats = Array.isArray(catRes.data?.categories) ? catRes.data.categories : [];
      setCategories(
        cats
          .filter((c: { status?: boolean }) => c.status !== false)
          .map((c: { id: number; name: string }) => ({ id: c.id, name: c.name })),
      );
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load products or categories.'));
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

  const openCreate = () => {
    const block = getWriteBlockMessage();
    if (!canAdd || block) {
      setError(block ?? 'You do not have permission to create packages.');
      return;
    }
    setPkg(null);
    setName('');
    setCode('');
    setDescription('');
    setCategoryId(0);
    setSellingPrice(0);
    setIsActive(true);
    setLines([emptyLine()]);
    setFormError('');
    setDrawerOpen(true);
  };

  const openEdit = async (id: number) => {
    const block = getWriteBlockMessage();
    if (!canModify || block) {
      setError(block ?? 'You do not have permission to edit packages.');
      return;
    }
    setFormError('');
    setFormLoading(true);
    setDrawerOpen(true);
    try {
      const data = await productPackageService.getById(id, branchId);
      if (!data) throw new Error('Package not found.');
      setPkg(data);
      setName(data.name);
      setCode(data.code);
      setDescription(data.description ?? '');
      setCategoryId(data.categoryId);
      setSellingPrice(data.sellingPrice);
      setIsActive(data.isActive);
      setLines(
        data.items.length
          ? data.items.map((i) => ({
              componentProductId: i.componentProductId,
              quantity: i.quantity,
              unitId: null, // stored quantity is already in the base unit
            }))
          : [emptyLine()],
      );
    } catch (err) {
      setDrawerOpen(false);
      setError(getApiErrorMessage(err, 'Failed to load package.'));
    } finally {
      setFormLoading(false);
    }
  };

  const closeDrawer = () => {
    if (saving) return;
    setDrawerOpen(false);
  };

  const updateLine = (index: number, patch: Partial<DraftLine>) =>
    setLines((prev) => prev.map((row, i) => (i === index ? { ...row, ...patch } : row)));

  // Quantity of one line in the component's base unit (what stock will use).
  const baseQtyOf = (line: DraftLine) => {
    const comp = componentById.get(line.componentProductId);
    const unit = comp?.units.find((u) => u.id === line.unitId);
    return line.quantity * (unit && unit.conversionFactor > 0 ? unit.conversionFactor : 1);
  };

  // Sum of the components' own selling prices: a reference to help set the deal price.
  const componentsTotal = useMemo(
    () =>
      lines.reduce((sum, l) => {
        const comp = componentById.get(l.componentProductId);
        if (!comp || l.quantity <= 0) return sum;
        const unit = comp.units.find((u) => u.id === l.unitId);
        const factor = unit && unit.conversionFactor > 0 ? unit.conversionFactor : 1;
        // Product selling price is per base unit.
        return sum + comp.sellingPrice * l.quantity * factor;
      }, 0),
    [lines, componentById],
  );

  // Sum of the components' cost: what this package costs to make.
  const componentsCost = useMemo(
    () =>
      lines.reduce((sum, l) => {
        const comp = componentById.get(l.componentProductId);
        if (!comp || l.quantity <= 0) return sum;
        const unit = comp.units.find((u) => u.id === l.unitId);
        const factor = unit && unit.conversionFactor > 0 ? unit.conversionFactor : 1;
        return sum + (comp.costPrice || 0) * l.quantity * factor;
      }, 0),
    [lines, componentById],
  );

  const handleSave = async () => {
    if (branchId <= 0) return;
    if (!name.trim()) {
      setFormError('Enter the package name.');
      return;
    }
    if (categoryId <= 0) {
      setFormError('Select a category.');
      return;
    }
    const clean = lines.filter((l) => l.componentProductId > 0 && l.quantity > 0);
    if (clean.length === 0) {
      setFormError('Add at least one product with quantity > 0.');
      return;
    }
    setSaving(true);
    setFormError('');
    try {
      const payload = {
        name: name.trim(),
        code: code.trim() || undefined,
        description: description.trim() || undefined,
        categoryId,
        sellingPrice: Number(sellingPrice) || 0,
        isActive,
        businessId,
        branchId,
        items: clean.map((l) => {
          const comp = componentById.get(l.componentProductId);
          const validUnitId = comp?.units.some((u) => u.id === l.unitId) ? l.unitId : null;
          return { componentProductId: l.componentProductId, quantity: Number(l.quantity), unitId: validUnitId };
        }),
      };
      if (pkg?.id) await productPackageService.update(pkg.id, payload, branchId);
      else await productPackageService.create(payload, branchId);
      setSuccess('Package saved.');
      setDrawerOpen(false);
      await loadList();
    } catch (err) {
      setFormError(getApiErrorMessage(err, 'Failed to save package.'));
    } finally {
      setSaving(false);
    }
  };

  const handleDelete = (row: PackageListItem) => {
    const block = getWriteBlockMessage();
    if (!canRemove || block) {
      setError(block ?? 'You do not have permission to delete packages.');
      return;
    }
    showConfirm({
      title: 'Delete package',
      message: 'Delete this package? Past invoices that sold it stay as they are.',
      highlightText: row.name,
      variant: 'danger',
      confirmLabel: 'Delete',
      onConfirm: async () => {
        try {
          await productPackageService.remove(row.id, branchId);
          setSuccess('Package deleted.');
          await loadList();
        } catch (err) {
          setError(getApiErrorMessage(err, 'Failed to delete package.'));
        }
      },
    });
  };

  const columns: Column<PackageListItem>[] = [
    { key: 'name', header: 'Package', sortable: true },
    { key: 'code', header: 'Code', sortable: true },
    { key: 'categoryName', header: 'Category' },
    { key: 'itemCount', header: 'Products' },
    {
      key: 'sellingPrice',
      header: 'Price',
      sortable: true,
      render: (v) => formatMoney(Number(v)),
    },
    {
      key: 'isActive',
      header: 'Status',
      sortable: true,
      render: (v) => (
        <span
          className={`inline-flex rounded-full px-2 py-0.5 text-xs font-medium ${
            v ? 'bg-emerald-100 text-emerald-800' : 'bg-gray-100 text-gray-600'
          }`}
        >
          {v ? 'Active' : 'Inactive'}
        </span>
      ),
    },
  ];

  const actions: Action<PackageListItem>[] = [
    { label: 'Edit', variant: 'primary', onClick: (r) => void openEdit(r.id), hidden: () => !canModify },
    { label: 'Delete', variant: 'danger', onClick: handleDelete, hidden: () => !canRemove },
  ];

  if (branchId <= 0) {
    return <div className="p-4 text-sm text-gray-700 sm:p-6">Select a branch to manage packages.</div>;
  }

  if (!productSettings.loading && !packagesEnabled) {
    return (
      <div className="p-4 sm:p-6">
        <div className="rounded-md border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-900">
          <strong>Packages</strong> are not enabled for this business. Contact your provider to enable them.
        </div>
      </div>
    );
  }

  return (
    <div className="space-y-4">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
        <div>
          <h1 className="text-2xl font-bold text-gray-900 sm:text-3xl">Packages &amp; Deals</h1>
          <p className="mt-1 text-sm text-gray-600">
            Sell several products together at one price.{' '}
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
          Add Package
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
        searchPlaceholder="Search packages..."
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
        emptyMessage="No packages yet. Click Add Package to create one."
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
            className={`fixed inset-y-0 right-0 z-50 flex h-full w-full max-w-6xl flex-col overflow-hidden border-l border-gray-200 bg-white shadow-2xl transition-transform duration-300 ease-in-out ${
              drawerVisible ? 'translate-x-0' : 'translate-x-full'
            }`}
            onClick={(e) => e.stopPropagation()}
          >
            <div className="z-10 flex shrink-0 items-center justify-between border-b border-gray-200 bg-white px-4 py-4 sm:px-6">
              <div className="min-w-0">
                <h2 className="truncate text-xl font-semibold text-gray-900">
                  {pkg ? 'Edit Package' : 'Create Package'}
                </h2>
                <p className="mt-0.5 text-sm text-gray-500">Fill in the details below</p>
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

            <div className="min-h-0 flex-1 space-y-5 overflow-y-auto px-4 py-5 sm:px-6">
              {formLoading ? (
                <p className="text-sm text-gray-500">Loading…</p>
              ) : (
                <>
                  <div className="grid grid-cols-1 gap-4 md:grid-cols-2 lg:grid-cols-3">
                    <div>
                      <label className="mb-1 block text-sm font-medium text-gray-700">Package name</label>
                      <input
                        value={name}
                        onChange={(e) => setName(e.target.value)}
                        className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none"
                        placeholder="e.g. Combo Mix Deal"
                      />
                    </div>
                    <div>
                      <label className="mb-1 block text-sm font-medium text-gray-700">Category</label>
                      <select
                        value={categoryId || ''}
                        onChange={(e) => setCategoryId(Number(e.target.value) || 0)}
                        className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none"
                      >
                        <option value="">Select category…</option>
                        {categories.map((c) => (
                          <option key={c.id} value={c.id}>
                            {c.name}
                          </option>
                        ))}
                      </select>
                    </div>
                    <div>
                      <label className="mb-1 block text-sm font-medium text-gray-700">Deal price</label>
                      <input
                        type="number"
                        min={0}
                        step="any"
                        value={sellingPrice}
                        onChange={(e) => setSellingPrice(Number(e.target.value) || 0)}
                        className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none"
                      />
                      {componentsTotal > 0 && (
                        <div className="mt-1 space-y-0.5 text-xs text-gray-500">
                          <p>
                            Products sold separately: {formatMoney(componentsTotal)}
                            {sellingPrice > 0 && componentsTotal > sellingPrice
                              ? ` (customer saves ${formatMoney(componentsTotal - sellingPrice)})`
                              : ''}
                          </p>
                          <p>Total cost: {formatMoney(componentsCost)}</p>
                          {sellingPrice > 0 && (
                            <p
                              className={
                                sellingPrice >= componentsCost
                                  ? 'font-medium text-green-600'
                                  : 'font-medium text-red-600'
                              }
                            >
                              {sellingPrice >= componentsCost ? 'Profit' : 'Loss'}:{' '}
                              {formatMoney(Math.abs(sellingPrice - componentsCost))}
                            </p>
                          )}
                        </div>
                      )}
                    </div>
                    <div>
                      <label className="mb-1 block text-sm font-medium text-gray-700">
                        Code <span className="font-normal text-gray-400">(optional, auto if empty)</span>
                      </label>
                      <input
                        value={code}
                        onChange={(e) => setCode(e.target.value)}
                        className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none"
                      />
                    </div>
                    <div className="md:col-span-1 lg:col-span-2">
                      <label className="mb-1 block text-sm font-medium text-gray-700">Description</label>
                      <input
                        value={description}
                        onChange={(e) => setDescription(e.target.value)}
                        className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none"
                      />
                    </div>
                    <label className="flex items-center gap-2 text-sm text-gray-700">
                      <input
                        type="checkbox"
                        className="h-4 w-4"
                        checked={isActive}
                        onChange={(e) => setIsActive(e.target.checked)}
                      />
                      Active (can be sold)
                    </label>
                  </div>

                  <div className="rounded-lg border border-gray-200">
                    <div className="flex items-center justify-between border-b border-gray-200 bg-gray-50 px-3 py-2">
                      <h4 className="text-sm font-semibold text-gray-800">Products in this package</h4>
                      <button
                        type="button"
                        onClick={() => setLines((prev) => [...prev, emptyLine()])}
                        className="text-sm font-medium text-blue-600 hover:underline"
                      >
                        + Add product
                      </button>
                    </div>
                    <div className="space-y-3 p-3">
                      <p className="text-xs text-gray-500">
                        When the package is sold, each product goes out of stock by its own rule: a normal product
                        reduces its own stock, a product made from a recipe reduces its raw materials.
                      </p>
                      <div className="hidden grid-cols-12 gap-2 text-xs font-semibold uppercase tracking-wide text-gray-500 sm:grid">
                        <span className="col-span-5">Product</span>
                        <span className="col-span-3">Quantity</span>
                        <span className="col-span-3">Unit</span>
                        <span className="col-span-1" />
                      </div>

                      {lines.map((line, index) => {
                        const comp = componentById.get(line.componentProductId);
                        const baseUnit = comp?.units.find((u) => u.isBaseUnit);
                        const validUnitId = comp?.units.some((u) => u.id === line.unitId) ? line.unitId : null;
                        const unitValue = validUnitId ?? baseUnit?.id ?? '';
                        const chosen = comp?.units.find((u) => u.id === unitValue);
                        const showConversion = comp && chosen && !chosen.isBaseUnit && line.quantity > 0;
                        return (
                          <div key={index} className="space-y-1 rounded-lg border border-gray-200 p-3 sm:border-0 sm:p-0">
                            <div className="grid grid-cols-1 items-center gap-2 sm:grid-cols-12">
                              <div className="sm:col-span-5">
                                <SearchableSelect
                                  label="Product"
                                  hideLabel
                                  variant="compact"
                                  name={`packageComponent${index}`}
                                  value={line.componentProductId || ''}
                                  onChange={(_name, value) =>
                                    updateLine(index, { componentProductId: Number(value) || 0, unitId: null })
                                  }
                                  placeholder="Product…"
                                  options={components.map((c) => ({
                                    label: c.productName,
                                    value: c.id,
                                    hint: c.baseUnitName,
                                  }))}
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
                                disabled={!comp}
                                onChange={(e) => updateLine(index, { unitId: Number(e.target.value) || null })}
                                className="rounded-lg border border-gray-300 px-2 py-2 text-sm disabled:bg-gray-100 sm:col-span-3"
                              >
                                {!comp && <option value="">Unit</option>}
                                {comp?.units.map((u) => (
                                  <option key={u.id} value={u.id}>
                                    {u.unitName}
                                    {u.isBaseUnit ? ' (base)' : ''}
                                  </option>
                                ))}
                              </select>
                              <button title="Remove line"
                                type="button"
                                onClick={() => setLines((prev) => prev.filter((_, i) => i !== index))}
                                className="rounded-lg border border-red-200 py-2 text-sm text-red-600 sm:col-span-1"
                                aria-label="Remove line"
                              >
                                ✕
                              </button>
                            </div>
                            {showConversion && (
                              <p className="text-xs text-gray-500">
                                = {+baseQtyOf({ ...line, unitId: chosen.id }).toFixed(4)} {comp.baseUnitName} per
                                package.
                              </p>
                            )}
                          </div>
                        );
                      })}
                    </div>
                  </div>
                </>
              )}
            </div>

            <div className="flex shrink-0 flex-col-reverse gap-2 border-t border-gray-200 bg-white px-4 py-3 sm:flex-row sm:justify-end sm:px-6">
              <button
                type="button"
                onClick={closeDrawer}
                className="rounded-lg border border-gray-300 px-4 py-2 text-sm text-gray-700 hover:bg-gray-50"
              >
                Cancel
              </button>
              <button
                type="button"
                disabled={saving || formLoading}
                onClick={() => void handleSave()}
                className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white disabled:opacity-40"
              >
                {saving ? 'Saving…' : pkg ? 'Update Package' : 'Save Package'}
              </button>
            </div>
          </div>
        </>
      )}
    </div>
  );
};

export default PackagesPage;
