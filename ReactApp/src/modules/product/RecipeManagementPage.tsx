import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import DataTable, { type Action, type Column } from '../../components/DataTable';
import { useAuth } from '../../contexts/AuthContext';
import { useConfirmDialog } from '../../contexts/ConfirmDialogContext';
import SearchableSelect from '../../components/forms/SearchableSelect';
import { useModuleCrudAccess } from '../../hooks/useModuleCrudAccess';
import { useModuleSettings } from '../../hooks/useModuleSettings';
import { getApiErrorMessage } from '../../services/api';
import { hasBranchContext } from '../../types/permissions';
import { productService, type ProductListItem } from './productService';
import {
  productRecipeService,
  type ProductRecipeDto,
  type RecipeListItem,
  type RecipeRawMaterial,
} from './productRecipeService';

interface DraftLine {
  rawMaterialProductId: number;
  quantity: number;
  /** ProductUnit row id of the raw material; empty = base unit. */
  unitId: number | null;
}

const emptyLine = (): DraftLine => ({ rawMaterialProductId: 0, quantity: 1, unitId: null });

const RecipeManagementPage: React.FC = () => {
  const { user } = useAuth();
  const { showConfirm } = useConfirmDialog();
  const { selectedBranchId, canAdd, canModify, canRemove, getWriteBlockMessage } =
    useModuleCrudAccess('Products');
  const branchId = hasBranchContext(selectedBranchId) && selectedBranchId !== null ? selectedBranchId : 0;
  const businessId = (user as { businessId?: number })?.businessId ?? 1;
  const recipeSettings = useModuleSettings('recipe', branchId > 0 ? branchId : undefined);
  const recipeEnabled = recipeSettings.getBool('EnableRecipeManagement');

  const [searchParams] = useSearchParams();
  const presetProductId = Number(searchParams.get('productId') || 0) || 0;

  // List state (server-side paging / search / sort)
  const [items, setItems] = useState<RecipeListItem[]>([]);
  const [listLoading, setListLoading] = useState(false);
  const [searchTerm, setSearchTerm] = useState('');
  const [currentPage, setCurrentPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [totalRecords, setTotalRecords] = useState(0);
  const [totalPages, setTotalPages] = useState(0);
  const [sortColumn, setSortColumn] = useState<string | null>(null);
  const [sortDirection, setSortDirection] = useState<'asc' | 'desc'>('asc');

  // Catalog
  const [products, setProducts] = useState<ProductListItem[]>([]);
  const [rawMaterials, setRawMaterials] = useState<RecipeRawMaterial[]>([]);

  // Drawer / form state
  const [drawerOpen, setDrawerOpen] = useState(false);
  // Same slide-in behaviour as the shared FormModal drawer (Purchase etc.)
  const [drawerRendered, setDrawerRendered] = useState(false);
  const [drawerVisible, setDrawerVisible] = useState(false);
  const [recipe, setRecipe] = useState<ProductRecipeDto | null>(null);
  const [productId, setProductId] = useState(0);
  const [name, setName] = useState('');
  const [lines, setLines] = useState<DraftLine[]>([emptyLine()]);
  const [formLoading, setFormLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [formError, setFormError] = useState('');
  const [success, setSuccess] = useState('');

  const selectedProduct = useMemo(
    () => products.find((p) => p.id === productId) ?? null,
    [products, productId],
  );
  const rawById = useMemo(() => new Map(rawMaterials.map((m) => [m.id, m])), [rawMaterials]);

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

  const loadList = useCallback(async () => {
    if (branchId <= 0) return;
    setListLoading(true);
    try {
      const res = await productRecipeService.list(branchId, {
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
      setError(getApiErrorMessage(err, 'Failed to load recipes.'));
    } finally {
      setListLoading(false);
    }
  }, [branchId, currentPage, pageSize, searchTerm, sortColumn, sortDirection]);

  const loadCatalog = useCallback(async () => {
    if (branchId <= 0) return;
    try {
      const [allRes, raws] = await Promise.all([
        productService.getAll(branchId, 1, 500),
        productRecipeService.getRawMaterials(branchId),
      ]);
      const all = allRes.data?.products ?? [];
      const recipeProducts = all.filter(
        (p) => p.hasRecipe || p.isRecipeRequired || p.productTypeCode === 'RecipeItem',
      );
      setProducts(recipeProducts.length > 0 ? recipeProducts : all);
      setRawMaterials(raws);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load products.'));
    }
  }, [branchId]);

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

  const openCreate = useCallback(
    (preProductId = 0) => {
      const block = getWriteBlockMessage();
      if (!canAdd || block) {
        setError(block ?? 'You do not have permission to create recipes.');
        return;
      }
      setRecipe(null);
      setProductId(preProductId);
      setName('');
      setLines([emptyLine()]);
      setFormError('');
      setDrawerOpen(true);
    },
    [canAdd, getWriteBlockMessage],
  );

  const openEdit = useCallback(
    async (recipeId: number) => {
      const block = getWriteBlockMessage();
      if (!canModify || block) {
        setError(block ?? 'You do not have permission to edit recipes.');
        return;
      }
      setFormError('');
      setFormLoading(true);
      setDrawerOpen(true);
      try {
        const data = await productRecipeService.getById(recipeId, branchId);
        if (!data) throw new Error('Recipe not found.');
        setRecipe(data);
        setProductId(data.productId);
        setName(data.name);
        setLines(
          data.details.length
            ? data.details.map((d) => ({
                rawMaterialProductId: d.rawMaterialProductId,
                quantity: d.quantity,
                unitId: d.unitId ?? null,
              }))
            : [emptyLine()],
        );
      } catch (err) {
        setDrawerOpen(false);
        setError(getApiErrorMessage(err, 'Failed to load recipe.'));
      } finally {
        setFormLoading(false);
      }
    },
    [branchId, canModify, getWriteBlockMessage],
  );

  // Coming from the product form ("Manage Recipe"): open the existing recipe or a new one for that product.
  useEffect(() => {
    if (presetProductId <= 0 || branchId <= 0) return;
    let cancelled = false;
    void (async () => {
      const existing = await productRecipeService.getByProduct(presetProductId, branchId);
      if (cancelled) return;
      if (existing) void openEdit(existing.id);
      else openCreate(presetProductId);
    })();
    return () => {
      cancelled = true;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [presetProductId, branchId]);

  const closeDrawer = () => {
    if (saving) return;
    setDrawerOpen(false);
  };

  const updateLine = (index: number, patch: Partial<DraftLine>) =>
    setLines((prev) => prev.map((row, i) => (i === index ? { ...row, ...patch } : row)));

  const handleSave = async () => {
    if (branchId <= 0) return;
    if (productId <= 0) {
      setFormError('Select the product this recipe is for.');
      return;
    }
    const clean = lines.filter((l) => l.rawMaterialProductId > 0 && l.quantity > 0);
    if (clean.length === 0) {
      setFormError('Add at least one raw material with quantity > 0.');
      return;
    }
    setSaving(true);
    setFormError('');
    try {
      const payload = {
        productId,
        name: name.trim() || `${selectedProduct?.productName ?? 'Product'} Recipe`,
        isActive: true,
        businessId,
        branchId,
        details: clean.map((l) => {
          const raw = rawById.get(l.rawMaterialProductId);
          const validUnitId = raw?.units.some((u) => u.id === l.unitId) ? l.unitId : null;
          return {
            rawMaterialProductId: l.rawMaterialProductId,
            quantity: Number(l.quantity),
            unitId: validUnitId,
          };
        }),
      };
      if (recipe?.id) await productRecipeService.update(recipe.id, payload, branchId);
      else await productRecipeService.create(payload, branchId);
      setSuccess('Recipe saved.');
      setDrawerOpen(false);
      await loadList();
    } catch (err) {
      setFormError(getApiErrorMessage(err, 'Failed to save recipe.'));
    } finally {
      setSaving(false);
    }
  };

  const handleDelete = (row: RecipeListItem) => {
    const block = getWriteBlockMessage();
    if (!canRemove || block) {
      setError(block ?? 'You do not have permission to delete recipes.');
      return;
    }
    showConfirm({
      title: 'Delete recipe',
      message: 'Delete this recipe? Selling the product will no longer use these raw materials.',
      highlightText: row.name,
      variant: 'danger',
      confirmLabel: 'Delete',
      onConfirm: async () => {
        try {
          await productRecipeService.remove(row.id, branchId);
          setSuccess('Recipe deleted.');
          await loadList();
        } catch (err) {
          setError(getApiErrorMessage(err, 'Failed to delete recipe.'));
        }
      },
    });
  };

  const columns: Column<RecipeListItem>[] = [
    { key: 'name', header: 'Recipe', sortable: true },
    {
      key: 'productName',
      header: 'Product',
      sortable: true,
      render: (_v, r) => (
        <span>
          {r.productName} <span className="text-xs text-gray-500">({r.productCode})</span>
        </span>
      ),
    },
    { key: 'lineCount', header: 'Raw materials', sortable: true },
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

  const actions: Action<RecipeListItem>[] = [
    {
      label: 'Edit',
      variant: 'primary',
      onClick: (r) => void openEdit(r.id),
      hidden: () => !canModify,
    },
    {
      label: 'Delete',
      variant: 'danger',
      onClick: handleDelete,
      hidden: () => !canRemove,
    },
  ];

  if (branchId <= 0) {
    return <div className="p-4 text-sm text-gray-700 sm:p-6">Select a branch to manage recipes.</div>;
  }

  if (!recipeSettings.loading && !recipeEnabled) {
    return (
      <div className="p-4 sm:p-6">
        <div className="rounded-md border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-900">
          Enable <strong>Recipe Management</strong> in Module Settings to use this screen.
        </div>
      </div>
    );
  }

  return (
    <div className="space-y-4">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
        <div>
          <h1 className="text-2xl font-bold text-gray-900 sm:text-3xl">Recipes</h1>
          <p className="mt-1 text-sm text-gray-600">
            Raw materials used up when a recipe product is sold.{' '}
            <Link to="/products" className="text-blue-600 hover:underline">
              Go to Products
            </Link>
          </p>
        </div>
        <button
          type="button"
          onClick={() => openCreate()}
          disabled={!canAdd}
          className="inline-flex w-full items-center justify-center rounded-md bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-60 sm:w-auto"
        >
          Add Recipe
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
        searchPlaceholder="Search recipes or products..."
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
        emptyMessage="No recipes yet. Click Add Recipe to create one."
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
                  {recipe ? 'Edit Recipe' : 'Create Recipe'}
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
                  <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
                    <div>
                      <label className="mb-1 block text-sm font-medium text-gray-700">Product</label>
                      <SearchableSelect
                        label="Product"
                        hideLabel
                        variant="compact"
                        name="recipeProduct"
                        value={productId || ''}
                        disabled={Boolean(recipe)}
                        onChange={(_name, value) => setProductId(Number(value) || 0)}
                        placeholder="Select product…"
                        options={products.map((p) => ({
                          label: `${p.productName} (${p.productCode})`,
                          value: p.id,
                        }))}
                      />
                      {selectedProduct && (
                        <p className="mt-1 text-xs text-gray-500">
                          Quantities below are for 1{' '}
                          <span className="font-medium">{selectedProduct.baseUnitName || 'base unit'}</span> of this
                          product.
                        </p>
                      )}
                    </div>
                    <div>
                      <label className="mb-1 block text-sm font-medium text-gray-700">Recipe Name</label>
                      <input
                        value={name}
                        onChange={(e) => setName(e.target.value)}
                        className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none"
                        placeholder="e.g. Burger Recipe"
                      />
                    </div>
                  </div>

                  <div className="rounded-lg border border-gray-200">
                    <div className="flex items-center justify-between border-b border-gray-200 bg-gray-50 px-3 py-2">
                      <h4 className="text-sm font-semibold text-gray-800">Raw Materials</h4>
                      <button
                        type="button"
                        onClick={() => setLines((prev) => [...prev, emptyLine()])}
                        className="text-sm font-medium text-blue-600 hover:underline"
                      >
                        + Add line
                      </button>
                    </div>
                    <div className="space-y-3 p-3">
                      <p className="text-xs text-gray-500">
                        Pick any unit of the raw material. Stock is always reduced in its base unit, so the
                        quantity is converted automatically when you save.
                      </p>
                      <div className="hidden grid-cols-12 gap-2 text-xs font-semibold uppercase tracking-wide text-gray-500 sm:grid">
                        <span className="col-span-5">Raw material</span>
                        <span className="col-span-3">Quantity</span>
                        <span className="col-span-3">Unit</span>
                        <span className="col-span-1" />
                      </div>

                      {lines.map((line, index) => {
                        const raw = rawById.get(line.rawMaterialProductId);
                        const baseUnit = raw?.units.find((u) => u.isBaseUnit);
                        // A stale unit id (units are re-created when a product is edited) falls back to base.
                        const validUnitId = raw?.units.some((u) => u.id === line.unitId) ? line.unitId : null;
                        const unitValue = validUnitId ?? baseUnit?.id ?? '';
                        const chosen = raw?.units.find((u) => u.id === unitValue);
                        const showConversion = raw && chosen && !chosen.isBaseUnit && line.quantity > 0;
                        return (
                          <div key={index} className="space-y-1 rounded-lg border border-gray-200 p-3 sm:border-0 sm:p-0">
                            <div className="grid grid-cols-1 items-center gap-2 sm:grid-cols-12">
                              <div className="sm:col-span-5">
                                <SearchableSelect
                                  label="Raw material"
                                  hideLabel
                                  variant="compact"
                                  name={`recipeMaterial${index}`}
                                  value={line.rawMaterialProductId || ''}
                                  onChange={(_name, value) =>
                                    updateLine(index, { rawMaterialProductId: Number(value) || 0, unitId: null })
                                  }
                                  placeholder="Raw material…"
                                  options={rawMaterials.map((m) => ({
                                    label: m.productName,
                                    value: m.id,
                                    hint: m.baseUnitName,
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
                                disabled={!raw}
                                onChange={(e) => updateLine(index, { unitId: Number(e.target.value) || null })}
                                className="rounded-lg border border-gray-300 px-2 py-2 text-sm disabled:bg-gray-100 sm:col-span-3"
                              >
                                {!raw && <option value="">Unit</option>}
                                {raw?.units.map((u) => (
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
                                = {+(line.quantity * chosen.conversionFactor).toFixed(4)} {raw.baseUnitName} will be
                                deducted from stock.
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
                {saving ? 'Saving…' : recipe ? 'Update Recipe' : 'Save Recipe'}
              </button>
            </div>
          </div>
        </>
      )}
    </div>
  );
};

export default RecipeManagementPage;
