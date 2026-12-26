import React, { useEffect, useState } from 'react';
import { createPortal } from 'react-dom';
import apiClient from '../../services/api';
import { getApiErrorMessage } from '../../services/api';
import {
  productService,
  type BarcodeLookupResult,
  type ProductDetail,
  type ProductListItem,
} from '../../modules/product/productService';

interface BarcodeLinkDialogProps {
  open: boolean;
  barcode: string;
  branchId: number;
  onClose: () => void;
  onResolved: (match: BarcodeLookupResult) => void;
}

type Mode = 'link' | 'create';

const inputCls =
  'h-11 w-full rounded-lg border border-gray-300 bg-white px-3 text-sm text-gray-900 placeholder-gray-400 focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100 disabled:bg-gray-50 sm:h-10';
const labelCls = 'mb-1 block text-xs font-medium text-gray-600';

interface Option {
  id: number;
  name: string;
}

const BarcodeLinkDialog: React.FC<BarcodeLinkDialogProps> = ({
  open,
  barcode,
  branchId,
  onClose,
  onResolved,
}) => {
  const [mode, setMode] = useState<Mode>('link');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  // link
  const [search, setSearch] = useState('');
  const [results, setResults] = useState<ProductListItem[]>([]);
  const [searching, setSearching] = useState(false);
  const [selected, setSelected] = useState<ProductDetail | null>(null);
  const [unitId, setUnitId] = useState('');
  const [variantId, setVariantId] = useState('');

  // create
  const [name, setName] = useState('');
  const [categories, setCategories] = useState<Option[]>([]);
  const [units, setUnits] = useState<Option[]>([]);
  const [categoryId, setCategoryId] = useState('');
  const [baseUnitId, setBaseUnitId] = useState('');
  const [costPrice, setCostPrice] = useState('');
  const [sellingPrice, setSellingPrice] = useState('');

  useEffect(() => {
    if (!open) return;
    setMode('link');
    setError('');
    setSearch('');
    setResults([]);
    setSelected(null);
    setUnitId('');
    setVariantId('');
    setName('');
    setCostPrice('');
    setSellingPrice('');
  }, [open, barcode]);

  // Product search (link mode)
  useEffect(() => {
    if (!open || mode !== 'link' || !search.trim() || branchId <= 0) {
      setResults([]);
      return;
    }
    const timer = window.setTimeout(() => {
      setSearching(true);
      productService
        .getAll(branchId, 1, 15, { search: search.trim(), status: true })
        .then((res) => setResults(res.data?.products ?? []))
        .catch(() => setResults([]))
        .finally(() => setSearching(false));
    }, 250);
    return () => window.clearTimeout(timer);
  }, [search, open, mode, branchId]);

  // Masters (create mode)
  useEffect(() => {
    if (!open || mode !== 'create' || branchId <= 0 || categories.length > 0) return;
    const headers = { 'X-Branch-Id': String(branchId) };
    void (async () => {
      try {
        const [catRes, unitRes] = await Promise.all([
          apiClient.get('/categories', { params: { branchId, pageSize: 500 }, headers }),
          apiClient.get('/units', { params: { branchId }, headers }).catch(() => null),
        ]);
        const cats = (Array.isArray(catRes.data?.categories) ? catRes.data.categories : [])
          .map((c: Record<string, unknown>) => ({ id: Number(c.id ?? 0), name: String(c.name ?? '') }))
          .filter((c: Option) => c.id > 0);
        setCategories(cats);
        if (cats.length === 1) setCategoryId(String(cats[0].id));

        const raw = unitRes?.data as unknown;
        const list: unknown[] = Array.isArray(raw)
          ? raw
          : Array.isArray((raw as { units?: unknown[] })?.units)
            ? (raw as { units: unknown[] }).units
            : Array.isArray((raw as { items?: unknown[] })?.items)
              ? (raw as { items: unknown[] }).items
              : [];
        const parsedUnits = (list as Record<string, unknown>[])
          .map((u) => ({
            id: Number(u.id ?? u.Id ?? 0),
            name: String(u.name ?? u.Name ?? u.unitName ?? u.UnitName ?? ''),
          }))
          .filter((u) => u.id > 0 && u.name);
        setUnits(parsedUnits);
        const piece = parsedUnits.find((u) => /^(piece|pcs|pc)$/i.test(u.name)) ?? parsedUnits[0];
        if (piece) setBaseUnitId(String(piece.id));
      } catch (err) {
        setError(getApiErrorMessage(err, 'Failed to load categories.'));
      }
    })();
  }, [open, mode, branchId, categories.length]);

  if (!open) return null;

  const pickProduct = async (p: ProductListItem) => {
    setError('');
    try {
      const res = await productService.getById(p.id, branchId);
      setSelected(res.data);
      setUnitId('');
      setVariantId('');
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load product.'));
    }
  };

  const linkToProduct = async () => {
    if (!selected) return;
    setSaving(true);
    setError('');
    try {
      const existing = (selected.barcodes ?? []).map((b) => ({
        id: b.id,
        barcodeValue: b.barcodeValue,
        unitId: b.unitId ?? null,
        variantId: b.variantId ?? null,
        unitName: b.unitName ?? null,
        variantName: b.variantName ?? null,
        isPrimary: b.isPrimary,
      }));
      const items = [
        ...existing,
        {
          barcodeValue: barcode,
          unitId: unitId ? Number(unitId) : null,
          variantId: variantId ? Number(variantId) : null,
          unitName: unitId ? (selected.units ?? []).find((u) => String(u.id) === unitId)?.unitName ?? null : null,
          variantName: variantId
            ? (selected.variants ?? []).find((v) => String(v.id) === variantId)?.variantName ?? null
            : null,
          isPrimary: existing.length === 0,
        },
      ];
      await productService.updateBarcodes(selected.id, branchId, items);
      onResolved({
        productId: selected.id,
        productName: selected.productName,
        productCode: selected.productCode,
        variantId: variantId ? Number(variantId) : null,
        unitId: unitId ? Number(unitId) : null,
        barcodeValue: barcode,
      });
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to link barcode.'));
    } finally {
      setSaving(false);
    }
  };

  const createProduct = async () => {
    if (!name.trim()) return setError('Product name is required.');
    if (!categoryId) return setError('Category is required.');
    setSaving(true);
    setError('');
    try {
      const unitName = units.find((u) => String(u.id) === baseUnitId)?.name ?? 'Piece';
      const cost = Number(costPrice) || 0;
      const sell = Number(sellingPrice) || 0;
      const res = await productService.create(
        {
          productName: name.trim(),
          categoryId: Number(categoryId),
          status: true,
          costPrice: cost,
          sellingPrice: sell,
          wholesalePrice: sell,
          isVariantEnabled: false,
          isDiscountAllowed: false,
          discountValue: 0,
          branchId,
          units: [
            {
              unitId: baseUnitId ? Number(baseUnitId) : null,
              unitName,
              conversionFactor: 1,
              isBaseUnit: true,
              isDefaultSaleUnit: true,
              costPrice: cost,
              sellingPrice: sell,
            },
          ],
          variants: [],
          barcodes: [{ barcodeValue: barcode, isPrimary: true }],
        },
        branchId,
      );
      onResolved({
        productId: res.data.id,
        productName: res.data.productName,
        productCode: res.data.productCode,
        variantId: null,
        unitId: null,
        barcodeValue: barcode,
      });
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to create product.'));
    } finally {
      setSaving(false);
    }
  };

  const tabCls = (active: boolean) =>
    `flex-1 rounded-md px-3 py-2 text-sm font-medium transition-colors ${
      active ? 'bg-white text-blue-700 shadow-sm' : 'text-gray-600 hover:text-gray-900'
    }`;

  return createPortal(
    <div className="fixed inset-0 z-[100] flex items-end justify-center bg-black/40 p-0 sm:items-center sm:p-4">
      <div
        role="dialog"
        aria-modal="true"
        aria-label="Unknown barcode"
        className="flex max-h-[92vh] w-full flex-col overflow-hidden rounded-t-2xl bg-white shadow-2xl sm:max-w-lg sm:rounded-2xl"
      >
        <div className="flex items-start justify-between gap-3 border-b border-gray-100 px-4 py-4 sm:px-6">
          <div className="min-w-0">
            <h3 className="text-base font-semibold text-gray-900">Barcode not found</h3>
            <p className="mt-0.5 text-sm text-gray-500">
              <span className="break-all font-mono font-semibold text-gray-800">{barcode}</span> is not registered. Link it
              to an existing product or create a new one.
            </p>
          </div>
          <button title="Close"
            type="button"
            onClick={onClose}
            className="-mr-1 shrink-0 rounded-md p-2 text-gray-400 hover:bg-gray-100 hover:text-gray-600"
            aria-label="Close"
          >
            ✕
          </button>
        </div>

        <div className="px-4 pt-3 sm:px-6">
          <div className="flex gap-1 rounded-lg bg-gray-100 p-1">
            <button type="button" className={tabCls(mode === 'link')} onClick={() => setMode('link')}>
              Link to existing
            </button>
            <button type="button" className={tabCls(mode === 'create')} onClick={() => setMode('create')}>
              Create new
            </button>
          </div>
        </div>

        <div className="min-h-0 flex-1 overflow-y-auto px-4 py-4 sm:px-6">
          {error && (
            <div className="mb-3 rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
              {error}
            </div>
          )}

          {mode === 'link' ? (
            <div className="space-y-3">
              {!selected ? (
                <>
                  <div>
                    <label className={labelCls}>Search product</label>
                    <input
                      autoFocus
                      className={inputCls}
                      value={search}
                      onChange={(e) => setSearch(e.target.value)}
                      placeholder="e.g. Sting"
                    />
                  </div>
                  {searching && <p className="text-xs text-gray-400">Searching…</p>}
                  {results.length > 0 && (
                    <ul className="max-h-60 divide-y divide-gray-100 overflow-auto rounded-lg border border-gray-200">
                      {results.map((p) => (
                        <li key={p.id}>
                          <button
                            type="button"
                            onClick={() => void pickProduct(p)}
                            className="flex w-full items-center justify-between gap-2 px-3 py-3 text-left text-sm hover:bg-blue-50"
                          >
                            <span className="min-w-0">
                              <span className="block truncate font-medium text-gray-900">{p.productName}</span>
                              <span className="block text-xs text-gray-400">{p.productCode}</span>
                            </span>
                            <span className="shrink-0 text-xs text-blue-600">Select</span>
                          </button>
                        </li>
                      ))}
                    </ul>
                  )}
                  {!searching && search.trim() && results.length === 0 && (
                    <p className="text-sm text-gray-500">No matching product. Use “Create new”.</p>
                  )}
                </>
              ) : (
                <>
                  <div className="flex items-center justify-between gap-2 rounded-lg border border-blue-100 bg-blue-50 px-3 py-2">
                    <div className="min-w-0">
                      <p className="truncate text-sm font-semibold text-gray-900">{selected.productName}</p>
                      <p className="text-xs text-gray-500">{selected.productCode}</p>
                    </div>
                    <button
                      type="button"
                      onClick={() => setSelected(null)}
                      className="shrink-0 text-xs font-medium text-blue-600 hover:underline"
                    >
                      Change
                    </button>
                  </div>

                  <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                    <div>
                      <label className={labelCls}>This barcode is for unit</label>
                      <select className={inputCls} value={unitId} onChange={(e) => setUnitId(e.target.value)}>
                        <option value="">Default (base unit)</option>
                        {(selected.units ?? [])
                          .filter((u) => (u.id ?? 0) > 0)
                          .map((u) => (
                            <option key={u.id} value={u.id}>
                              {u.unitName}
                              {u.isBaseUnit ? ' (Base)' : ` (×${u.conversionFactor})`}
                            </option>
                          ))}
                      </select>
                    </div>
                    {(selected.variants ?? []).length > 0 && (
                      <div>
                        <label className={labelCls}>Variant</label>
                        <select className={inputCls} value={variantId} onChange={(e) => setVariantId(e.target.value)}>
                          <option value="">No variant</option>
                          {(selected.variants ?? []).map((v) => (
                            <option key={v.id} value={v.id}>
                              {v.variantName}
                            </option>
                          ))}
                        </select>
                      </div>
                    )}
                  </div>
                  <p className="text-xs text-gray-500">
                    Example: a carton barcode → choose the “Carton” unit so scanning it adds one carton.
                  </p>
                </>
              )}
            </div>
          ) : (
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <div className="sm:col-span-2">
                <label className={labelCls}>Product name *</label>
                <input
                  autoFocus
                  className={inputCls}
                  value={name}
                  onChange={(e) => setName(e.target.value)}
                  placeholder="e.g. Sting 250ml"
                />
              </div>
              <div>
                <label className={labelCls}>Category *</label>
                <select className={inputCls} value={categoryId} onChange={(e) => setCategoryId(e.target.value)}>
                  <option value="">Select category</option>
                  {categories.map((c) => (
                    <option key={c.id} value={c.id}>
                      {c.name}
                    </option>
                  ))}
                </select>
              </div>
              <div>
                <label className={labelCls}>Base unit</label>
                <select className={inputCls} value={baseUnitId} onChange={(e) => setBaseUnitId(e.target.value)}>
                  {units.length === 0 && <option value="">Piece</option>}
                  {units.map((u) => (
                    <option key={u.id} value={u.id}>
                      {u.name}
                    </option>
                  ))}
                </select>
              </div>
              <div>
                <label className={labelCls}>Cost price</label>
                <input
                  type="number"
                  min={0}
                  step="0.01"
                  className={inputCls}
                  value={costPrice}
                  onChange={(e) => setCostPrice(e.target.value)}
                  placeholder="0.00"
                />
              </div>
              <div>
                <label className={labelCls}>Selling price</label>
                <input
                  type="number"
                  min={0}
                  step="0.01"
                  className={inputCls}
                  value={sellingPrice}
                  onChange={(e) => setSellingPrice(e.target.value)}
                  placeholder="0.00"
                />
              </div>
            </div>
          )}
        </div>

        <div className="flex flex-col-reverse gap-2 border-t border-gray-100 bg-white px-4 py-3 sm:flex-row sm:justify-end sm:px-6">
          <button
            type="button"
            onClick={onClose}
            className="h-11 rounded-lg border border-gray-300 px-4 text-sm font-medium text-gray-700 hover:bg-gray-50 sm:h-10"
          >
            Cancel
          </button>
          {mode === 'link' ? (
            <button
              type="button"
              onClick={() => void linkToProduct()}
              disabled={!selected || saving}
              className="h-11 rounded-lg bg-blue-600 px-4 text-sm font-medium text-white hover:bg-blue-700 disabled:cursor-not-allowed disabled:bg-gray-300 sm:h-10"
            >
              {saving ? 'Linking…' : 'Link barcode & add'}
            </button>
          ) : (
            <button
              type="button"
              onClick={() => void createProduct()}
              disabled={saving}
              className="h-11 rounded-lg bg-blue-600 px-4 text-sm font-medium text-white hover:bg-blue-700 disabled:cursor-not-allowed disabled:bg-gray-300 sm:h-10"
            >
              {saving ? 'Creating…' : 'Create product & add'}
            </button>
          )}
        </div>
      </div>
    </div>,
    document.body,
  );
};

export default BarcodeLinkDialog;
