import React, { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import { FormButton, FormInput, FormSelect, FormTextarea } from './index';
import CodeFieldWithGenerate from './CodeFieldWithGenerate';
import { CODE_MODULES } from '../../services/codeGeneratorService';
import { safeString } from '../../utils/safeValues';
import apiClient from '../../services/api';
import { useFormBranchId } from '../../hooks/useFormBranchId';
import { useProductFeatureSettings } from '../../hooks/useUnitVariantSettings';
import { useModuleSettings } from '../../hooks/useModuleSettings';
import BarcodeScanBar from './BarcodeScanBar';
import type { BarcodeLookupResult } from '../../modules/product/productService';
// MRP entered in purchase unit; backend converts to base (SaleRate / MRPBase).

export interface PurchaseItemFormData {
  productId: number;
  variantId?: number | null;
  unitId: number;
  quantity: number;
  conversionFactor: number;
  costPrice: number;
  batchNo?: string;
  expiryDate?: string | null;
  mrp?: number | null;
}

export interface PurchaseFormData {
  invoiceNo: string;
  supplierId: number;
  warehouseId: number;
  purchaseDate: string;
  notes: string;
  isCreditPurchase: boolean;
  branchId: number;
  items: PurchaseItemFormData[];
}

export type PurchaseSubmitMode = 'draft' | 'post';

interface LookupOption {
  id: number;
  name: string;
}

interface ProductOption {
  id: number;
  productName: string;
  productCode: string;
  isVariantEnabled: boolean;
  hasBatch?: boolean;
  hasExpiry?: boolean;
  mrp?: number | null;
}

interface VariantOption {
  id: number;
  variantName: string;
  sku: string;
  costPriceOverride?: number | null;
  sellingPriceOverride?: number | null;
}

interface UnitOption {
  id: number;
  unitName: string;
  conversionFactor: number;
  isBaseUnit: boolean;
  costPrice?: number | null;
  sellingPrice?: number | null;
}

interface BatchLine {
  key: string;
  batchNo: string;
  expiryDate: string;
  quantity: number;
  costPrice: number;
  mrp: number | null;
}

interface ItemRow {
  key: string;
  productId: number;
  productName: string;
  productCode: string;
  variantId: number | null;
  unitId: number;
  unitName: string;
  quantity: number;
  conversionFactor: number;
  costPrice: number;
  batches: BatchLine[];
  variants: VariantOption[];
  units: UnitOption[];
  isVariantEnabled: boolean;
  productCostPrice: number;
  /** Product-level base selling price (for default MRP per unit). */
  productSellingPrice: number;
  hasBatch: boolean;
  hasExpiry: boolean;
  /** Default MRP in the currently selected purchase unit (editable on batches). */
  productMrp: number | null;
}

interface PurchaseFormProps {
  initialData?: Partial<
    PurchaseFormData & {
      id?: number;
      status?: string;
      isCreditPurchase?: boolean;
      items?: Array<{
        productId: number;
        productName?: string;
        variantId?: number | null;
        unitId: number;
        unitName?: string;
        quantity: number;
        conversionFactor: number;
        costPrice: number;
        batchNo?: string;
        expiryDate?: string | null;
        mrp?: number | null;
      }>;
    }
  > | null;
  suppliers?: LookupOption[];
  warehouses?: LookupOption[];
  onSubmit: (data: PurchaseFormData, mode: PurchaseSubmitMode) => void;
  isLoading?: boolean;
}

const mapProductUnits = (d: Record<string, unknown>): UnitOption[] =>
  ((d.units ?? d.Units) as Record<string, unknown>[] | undefined ?? []).map((u) => ({
    id: Number(u.id ?? u.Id ?? 0),
    unitName: String(u.unitName ?? u.UnitName ?? ''),
    conversionFactor: Number(u.conversionFactor ?? u.ConversionFactor ?? 1),
    isBaseUnit: Boolean(u.isBaseUnit ?? u.IsBaseUnit ?? false),
    costPrice:
      u.costPrice != null || u.CostPrice != null
        ? Number(u.costPrice ?? u.CostPrice ?? 0)
        : null,
    sellingPrice:
      u.sellingPrice != null || u.SellingPrice != null
        ? Number(u.sellingPrice ?? u.SellingPrice ?? 0)
        : null,
  }));

const mapProductVariants = (d: Record<string, unknown>): VariantOption[] =>
  ((d.variants ?? d.Variants) as Record<string, unknown>[] | undefined ?? []).map((v) => ({
    id: Number(v.id ?? v.Id ?? 0),
    variantName: String(v.variantName ?? v.VariantName ?? ''),
    sku: String(v.sku ?? v.SKU ?? ''),
    costPriceOverride:
      v.costPriceOverride != null || v.CostPriceOverride != null
        ? Number(v.costPriceOverride ?? v.CostPriceOverride ?? 0)
        : null,
    sellingPriceOverride:
      v.sellingPriceOverride != null || v.SellingPriceOverride != null
        ? Number(v.sellingPriceOverride ?? v.SellingPriceOverride ?? 0)
        : null,
  }));

const resolvePurchaseCostPrice = (
  productCostPrice: number,
  units: UnitOption[],
  unitId: number,
  variantId: number | null,
  variants: VariantOption[]
): number => {
  const unit = units.find((u) => u.id === unitId);
  const variant = variantId != null ? variants.find((v) => v.id === variantId) : undefined;

  // A variant's own cost beats the generic base-unit cost (e.g. 400ml vs 200ml). A bigger unit (carton) that has
  // its own explicit cost keeps it.
  const variantCost = variant?.costPriceOverride;
  if (variantCost != null && variantCost > 0 && (unit == null || unit.isBaseUnit)) return variantCost;

  if (unit?.costPrice != null) {
    return unit.costPrice;
  }

  const baseCost = variant?.costPriceOverride ?? productCostPrice;
  const factor = unit?.conversionFactor ?? 1;
  return baseCost * factor;
};

/** Default batch MRP from product/unit selling price (mirrors cost fill). User can edit after. */
const resolvePurchaseDefaultMrp = (
  productSellingPrice: number,
  units: UnitOption[],
  unitId: number,
  variantId: number | null,
  variants: VariantOption[]
): number | null => {
  const unit = units.find((u) => u.id === unitId);
  const variant = variantId != null ? variants.find((v) => v.id === variantId) : undefined;

  if (unit?.sellingPrice != null && unit.sellingPrice > 0) {
    return Math.round(unit.sellingPrice * 100) / 100;
  }

  const baseSell =
    variant?.sellingPriceOverride != null && variant.sellingPriceOverride > 0
      ? variant.sellingPriceOverride
      : productSellingPrice;

  if (!(baseSell > 0)) return null;

  const factor = unit?.conversionFactor && unit.conversionFactor > 0 ? unit.conversionFactor : 1;
  return Math.round(baseSell * factor * 100) / 100;
};

const emptyBatch = (cost = 0, mrp: number | null = null): BatchLine => ({
  key: crypto.randomUUID(),
  batchNo: '',
  expiryDate: '',
  quantity: 1,
  costPrice: cost,
  mrp,
});

const emptyRow = (): ItemRow => ({
  key: crypto.randomUUID(),
  productId: 0,
  productName: '',
  productCode: '',
  variantId: null,
  unitId: 0,
  unitName: '',
  quantity: 1,
  conversionFactor: 1,
  costPrice: 0,
  batches: [],
  variants: [],
  units: [],
  isVariantEnabled: false,
  productCostPrice: 0,
  productSellingPrice: 0,
  hasBatch: false,
  hasExpiry: false,
  productMrp: null,
});

const syncQtyCostFromBatches = (row: ItemRow): ItemRow => {
  if (row.batches.length === 0) return row;
  const quantity = row.batches.reduce((s, b) => s + (Number(b.quantity) || 0), 0);
  const gross = row.batches.reduce((s, b) => s + b.quantity * b.costPrice, 0);
  const costPrice = quantity > 0 ? gross / quantity : row.costPrice;
  return { ...row, quantity, costPrice };
};

/** Group API lines (one row per batch) back into UI rows (one row per product/variant/unit). */
const buildRowsFromInitial = (
  items?: Array<{
    productId: number;
    productName?: string;
    variantId?: number | null;
    unitId: number;
    unitName?: string;
    quantity: number;
    conversionFactor: number;
    costPrice: number;
    batchNo?: string;
    expiryDate?: string | null;
    mrp?: number | null;
  }>
): ItemRow[] => {
  if (!Array.isArray(items) || items.length === 0) return [emptyRow()];

  const groups = new Map<string, ItemRow>();

  for (const item of items) {
    const productId = Number(item.productId ?? 0);
    const variantId = item.variantId ?? null;
    const unitId = Number(item.unitId ?? 0);
    const groupKey = `${productId}:${variantId ?? 'null'}:${unitId}`;

    const qty = Number(item.quantity ?? 1);
    const cost = Number(item.costPrice ?? 0);
    const batchNo = safeString(item.batchNo);
    const expiryDate = item.expiryDate ? String(item.expiryDate).slice(0, 10) : '';
    const mrp = item.mrp != null ? Number(item.mrp) : null;
    const hasBatchData = Boolean(batchNo || expiryDate);

    const batchLine: BatchLine | null = hasBatchData
      ? {
          key: crypto.randomUUID(),
          batchNo,
          expiryDate,
          quantity: qty,
          costPrice: cost,
          mrp,
        }
      : null;

    const existing = groups.get(groupKey);
    if (existing) {
      if (batchLine) {
        existing.batches.push(batchLine);
        existing.hasBatch = true;
        if (expiryDate) existing.hasExpiry = true;
      } else {
        existing.quantity += qty;
      }
      continue;
    }

    groups.set(groupKey, {
      key: crypto.randomUUID(),
      productId,
      productName: safeString(item.productName),
      productCode: '',
      variantId,
      unitId,
      unitName: safeString(item.unitName),
      quantity: qty,
      conversionFactor: Number(item.conversionFactor ?? 1),
      costPrice: cost,
      batches: batchLine ? [batchLine] : [],
      variants: [],
      units: [],
      isVariantEnabled: Boolean(variantId),
      productCostPrice: cost,
      hasBatch: hasBatchData,
      hasExpiry: Boolean(expiryDate),
      productSellingPrice: 0,
      productMrp: mrp,
    });
  }

  return Array.from(groups.values()).map((row) =>
    row.batches.length > 0 ? syncQtyCostFromBatches(row) : row
  );
};

const rowTotal = (row: ItemRow, useBatches: boolean): number => {
  if (useBatches && row.batches.length > 0) {
    return row.batches.reduce((s, b) => s + b.quantity * b.costPrice, 0);
  }
  return row.quantity * row.costPrice;
};

const inputCls =
  'w-full rounded-md border border-gray-300 bg-white px-2 py-1.5 text-sm text-gray-900 placeholder-gray-400 focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500 disabled:bg-gray-50 disabled:text-gray-400';

/* ─── Batch Entry Modal ─────────────────────────────────────────── */

interface BatchModalProps {
  open: boolean;
  productName: string;
  unitName: string;
  requireExpiry: boolean;
  mrpEnabled: boolean;
  readOnly: boolean;
  initialBatches: BatchLine[];
  defaultCost: number;
  defaultMrp: number | null;
  onClose: () => void;
  onApply: (batches: BatchLine[]) => void;
}

const BatchEntryModal: React.FC<BatchModalProps> = ({
  open,
  productName,
  unitName,
  requireExpiry,
  mrpEnabled,
  readOnly,
  initialBatches,
  defaultCost,
  defaultMrp,
  onClose,
  onApply,
}) => {
  const [lines, setLines] = useState<BatchLine[]>([]);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!open) return;
    setLines(
      initialBatches.length > 0
        ? initialBatches.map((b) => ({ ...b, key: b.key || crypto.randomUUID() }))
        : [emptyBatch(defaultCost, defaultMrp)]
    );
    setError('');
  }, [open, initialBatches, defaultCost, defaultMrp]);

  if (!open) return null;

  const updateLine = (key: string, patch: Partial<BatchLine>) => {
    setLines((prev) => prev.map((l) => (l.key === key ? { ...l, ...patch } : l)));
  };

  const addLine = () => {
    setLines((prev) => [...prev, emptyBatch(defaultCost, defaultMrp)]);
  };

  const removeLine = (key: string) => {
    setLines((prev) => (prev.length <= 1 ? prev : prev.filter((l) => l.key !== key)));
  };

  const handleApply = () => {
    if (readOnly) {
      onClose();
      return;
    }
    if (lines.length === 0) {
      setError('At least one batch is required');
      return;
    }
    for (const line of lines) {
      if (!String(line.batchNo ?? '').trim()) {
        setError('Batch number is required on every line');
        return;
      }
      if (!(line.quantity > 0)) {
        setError('Quantity must be greater than zero');
        return;
      }
      if (!(line.costPrice > 0)) {
        setError('Cost must be greater than zero');
        return;
      }
      if (mrpEnabled && (line.mrp == null || !(line.mrp > 0))) {
        setError(`MRP (Per ${unitName || 'unit'}) must be greater than zero`);
        return;
      }
      if (requireExpiry && !line.expiryDate) {
        setError('Expiry date is required');
        return;
      }
      if (requireExpiry && line.expiryDate) {
        const exp = new Date(line.expiryDate);
        const today = new Date();
        today.setHours(0, 0, 0, 0);
        if (!Number.isNaN(exp.getTime()) && exp < today) {
          setError('Cannot use an expired batch date');
          return;
        }
      }
    }
    onApply(lines);
  };

  return createPortal(
    <div className="fixed inset-0 z-[80] flex items-center justify-center p-4">
      <div className="absolute inset-0 bg-black/40" onClick={onClose} aria-hidden />
      <div
        role="dialog"
        aria-modal="true"
        className="relative z-[81] flex max-h-[90vh] w-full max-w-3xl flex-col overflow-hidden rounded-xl bg-white shadow-2xl"
      >
        <div className="flex shrink-0 items-start justify-between border-b border-gray-200 px-5 py-4">
          <div>
            <h3 className="text-lg font-semibold text-gray-900">Batch Entry</h3>
            <p className="mt-0.5 text-sm text-gray-500">{productName}</p>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="rounded-lg p-1.5 text-gray-400 hover:bg-gray-100 hover:text-gray-600"
            aria-label="Close"
          >
            <svg className="h-5 w-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </div>

        <div className="min-h-0 flex-1 overflow-y-auto px-5 py-4">
          {error && (
            <div className="mb-3 rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
              {error}
            </div>
          )}

          <div className="overflow-hidden rounded-lg border border-gray-200">
            <div
              className="grid gap-2 border-b border-gray-200 bg-gray-50 px-3 py-2 text-xs font-semibold uppercase tracking-wide text-gray-500"
              style={{
                gridTemplateColumns: mrpEnabled
                  ? '1.2fr 1fr 0.7fr 0.8fr 0.8fr 40px'
                  : '1.4fr 1.1fr 0.8fr 0.9fr 40px',
              }}
            >
              <div>Batch No</div>
              <div>Expiry</div>
              <div className="text-right">Qty</div>
              <div className="text-right">Cost</div>
              {mrpEnabled && (
                <div className="text-right normal-case tracking-normal">
                  MRP{unitName ? ` (Per ${unitName})` : ''}
                </div>
              )}
              <div />
            </div>

            <div className="divide-y divide-gray-100">
              {lines.map((line, idx) => (
                <div
                  key={line.key}
                  className="grid items-center gap-2 px-3 py-2.5"
                  style={{
                    gridTemplateColumns: mrpEnabled
                      ? '1.2fr 1fr 0.7fr 0.8fr 0.8fr 40px'
                      : '1.4fr 1.1fr 0.8fr 0.9fr 40px',
                  }}
                >
                  <input
                    type="text"
                    value={line.batchNo}
                    placeholder={`Batch ${idx + 1}`}
                    disabled={readOnly}
                    onChange={(e) => updateLine(line.key, { batchNo: e.target.value })}
                    className={inputCls}
                  />
                  <input
                    type="date"
                    value={line.expiryDate}
                    disabled={readOnly}
                    onChange={(e) => updateLine(line.key, { expiryDate: e.target.value })}
                    className={inputCls}
                  />
                  <input
                    type="number"
                    min={0.001}
                    step="any"
                    value={line.quantity}
                    disabled={readOnly}
                    onChange={(e) =>
                      updateLine(line.key, { quantity: parseFloat(e.target.value) || 0 })
                    }
                    className={`${inputCls} text-right`}
                  />
                  <input
                    type="number"
                    min={0}
                    step="0.01"
                    value={line.costPrice}
                    disabled={readOnly}
                    onChange={(e) =>
                      updateLine(line.key, { costPrice: parseFloat(e.target.value) || 0 })
                    }
                    className={`${inputCls} text-right`}
                  />
                  {mrpEnabled && (
                    <input
                      type="number"
                      min={0}
                      step="0.01"
                      value={line.mrp ?? ''}
                      placeholder="0.00"
                      disabled={readOnly}
                      onChange={(e) =>
                        updateLine(line.key, {
                          mrp: e.target.value === '' ? null : parseFloat(e.target.value),
                        })
                      }
                      className={`${inputCls} text-right`}
                    />
                  )}
                  <div className="flex justify-center">
                    {!readOnly && lines.length > 1 ? (
                      <button
                        type="button"
                        onClick={() => removeLine(line.key)}
                        className="rounded p-1 text-gray-400 hover:bg-red-50 hover:text-red-500"
                        title="Remove batch"
                      >
                        <svg className="h-4 w-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                          <path
                            strokeLinecap="round"
                            strokeLinejoin="round"
                            strokeWidth={2}
                            d="M6 18L18 6M6 6l12 12"
                          />
                        </svg>
                      </button>
                    ) : (
                      <span className="text-gray-200">—</span>
                    )}
                  </div>
                </div>
              ))}
            </div>
          </div>

          {!readOnly && (
            <button
              type="button"
              onClick={addLine}
              className="mt-3 inline-flex items-center gap-1.5 rounded-md border border-dashed border-blue-300 px-3 py-1.5 text-sm font-medium text-blue-600 hover:bg-blue-50"
            >
              <svg className="h-4 w-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 4v16m8-8H4" />
              </svg>
              Add Batch
            </button>
          )}
        </div>

        <div className="flex shrink-0 items-center justify-between border-t border-gray-200 bg-gray-50 px-5 py-3">
          <span className="text-sm text-gray-500">
            {lines.length} batch{lines.length === 1 ? '' : 'es'} · Qty{' '}
            {lines.reduce((s, l) => s + (Number(l.quantity) || 0), 0).toFixed(2)}
          </span>
          <div className="flex gap-2">
            <FormButton type="button" label="Cancel" variant="secondary" onClick={onClose} />
            <FormButton
              type="button"
              label={readOnly ? 'Close' : 'Apply Batches'}
              variant="primary"
              onClick={handleApply}
            />
          </div>
        </div>
      </div>
    </div>,
    document.body
  );
};

/* ─── Purchase Form ─────────────────────────────────────────────── */

const PurchaseForm: React.FC<PurchaseFormProps> = ({
  initialData,
  suppliers = [],
  warehouses = [],
  onSubmit,
  isLoading = false,
}) => {
  const isPosted = initialData?.status === 'Posted';
  const isEditMode = Number(initialData?.id ?? 0) > 0;
  const { branchId, branchError } = useFormBranchId(initialData?.branchId);
  const { unitFeatureEnabled, variantFeatureEnabled, stockFeatureEnabled } =
    useProductFeatureSettings(branchId > 0 ? branchId : undefined);
  const { getBool } = useModuleSettings('medical', branchId);
  const medicalEnabled = getBool('IsMedicalEnabled');
  const batchTracking =
    stockFeatureEnabled && medicalEnabled && getBool('EnableBatchTracking');
  const expiryTracking =
    stockFeatureEnabled && medicalEnabled && getBool('EnableExpiryTracking');
  const mrpEnabled = medicalEnabled && getBool('EnableMRP');

  const lineGridColumns = useMemo(() => {
    const parts = ['minmax(160px, 2fr)'];
    if (variantFeatureEnabled) parts.push('minmax(100px, 1fr)');
    if (unitFeatureEnabled) parts.push('minmax(90px, 0.9fr)');
    parts.push('70px', '72px', '80px', '88px', '88px');
    return parts.join(' ');
  }, [variantFeatureEnabled, unitFeatureEnabled]);

  const [invoiceNo, setInvoiceNo] = useState(safeString(initialData?.invoiceNo));
  const [invoiceCodeResetKey, setInvoiceCodeResetKey] = useState(0);
  const [supplierId, setSupplierId] = useState(Number(initialData?.supplierId ?? 0));
  const [warehouseId, setWarehouseId] = useState(Number(initialData?.warehouseId ?? 0));
  const [purchaseDate, setPurchaseDate] = useState(
    initialData?.purchaseDate
      ? String(initialData.purchaseDate).slice(0, 10)
      : new Date().toISOString().slice(0, 10)
  );
  const [notes, setNotes] = useState(safeString(initialData?.notes));
  const [isCreditPurchase, setIsCreditPurchase] = useState(Boolean(initialData?.isCreditPurchase));
  const [rows, setRows] = useState<ItemRow[]>(() => buildRowsFromInitial(initialData?.items));
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [showNotes, setShowNotes] = useState(Boolean(safeString(initialData?.notes)));

  const [searchRowKey, setSearchRowKey] = useState<string | null>(null);
  const [searchTerm, setSearchTerm] = useState('');
  const [searchResults, setSearchResults] = useState<ProductOption[]>([]);
  const [searchLoading, setSearchLoading] = useState(false);
  const searchInputRef = useRef<HTMLInputElement>(null);
  const searchDropdownRef = useRef<HTMLDivElement>(null);

  const [batchModalRowKey, setBatchModalRowKey] = useState<string | null>(null);

  useEffect(() => {
    setInvoiceNo(safeString(initialData?.invoiceNo));
    setSupplierId(Number(initialData?.supplierId ?? 0));
    setWarehouseId(Number(initialData?.warehouseId ?? 0));
    setPurchaseDate(
      initialData?.purchaseDate
        ? String(initialData.purchaseDate).slice(0, 10)
        : new Date().toISOString().slice(0, 10)
    );
    setNotes(safeString(initialData?.notes));
    setIsCreditPurchase(Boolean(initialData?.isCreditPurchase));
    setShowNotes(Boolean(safeString(initialData?.notes)));
    setRows(buildRowsFromInitial(initialData?.items));
    setErrors({});
  }, [initialData]);

  // Simple billing: hide warehouse UI but still send a default warehouse to satisfy FK.
  useEffect(() => {
    if (stockFeatureEnabled) return;
    if (warehouseId > 0) return;
    if (warehouses.length === 0) return;
    setWarehouseId(warehouses[0].id);
  }, [stockFeatureEnabled, warehouseId, warehouses]);

  useEffect(() => {
    if (branchId <= 0 || !initialData?.items?.length) return;

    const productIds = [
      ...new Set(
        initialData.items
          .map((item) => Number(item.productId ?? 0))
          .filter((id) => id > 0)
      ),
    ];
    if (productIds.length === 0) return;

    let cancelled = false;

    void (async () => {
      const productMap = new Map<
        number,
        {
          units: UnitOption[];
          variants: VariantOption[];
          productCostPrice: number;
          productSellingPrice: number;
          isVariantEnabled: boolean;
          hasBatch: boolean;
          hasExpiry: boolean;
        }
      >();

      await Promise.all(
        productIds.map(async (productId) => {
          try {
            const res = await apiClient.get(`/products/${productId}`, {
              params: { branchId },
              headers: { 'X-Branch-Id': String(branchId) },
            });
            const d = res.data as Record<string, unknown>;
            const variants = mapProductVariants(d);
            productMap.set(productId, {
              units: mapProductUnits(d),
              variants,
              productCostPrice: Number(d.costPrice ?? d.CostPrice ?? 0),
              productSellingPrice: Number(d.sellingPrice ?? d.SellingPrice ?? 0),
              isVariantEnabled:
                Boolean(d.isVariantEnabled ?? d.IsVariantEnabled ?? false) || variants.length > 0,
              hasBatch: Boolean(
                d.hasBatch ??
                  d.HasBatch ??
                  d.hasBatchTracking ??
                  d.HasBatchTracking ??
                  d.isBatchRequired ??
                  d.IsBatchRequired ??
                  false
              ),
              hasExpiry: Boolean(
                d.hasExpiry ?? d.HasExpiry ?? d.hasExpiryTracking ?? d.HasExpiryTracking ?? false
              ),
            });
          } catch {
            /* keep row as-is */
          }
        })
      );

      if (cancelled) return;

      setRows((prev) =>
        prev.map((row) => {
          if (row.productId <= 0) return row;
          const meta = productMap.get(row.productId);
          if (!meta) return row;

          const costPrice = resolvePurchaseCostPrice(
            meta.productCostPrice,
            meta.units,
            row.unitId,
            row.variantId,
            meta.variants
          );
          const defaultMrp = mrpEnabled
            ? resolvePurchaseDefaultMrp(
                meta.productSellingPrice,
                meta.units,
                row.unitId,
                row.variantId,
                meta.variants
              )
            : null;

          let next: ItemRow = {
            ...row,
            units: meta.units,
            variants: meta.variants,
            isVariantEnabled: meta.isVariantEnabled,
            productCostPrice: meta.productCostPrice,
            productSellingPrice: meta.productSellingPrice,
            hasBatch: meta.hasBatch,
            hasExpiry: meta.hasExpiry,
            // Keep saved MRP on edit; only default from selling price when missing.
            productMrp: row.productMrp != null ? row.productMrp : defaultMrp,
            unitName: meta.units.find((u) => u.id === row.unitId)?.unitName ?? row.unitName,
          };

          if (batchTracking && meta.hasBatch) {
            if (next.batches.length === 0) {
              next.batches = [
                {
                  ...emptyBatch(row.costPrice || costPrice, defaultMrp),
                  quantity: row.quantity || 1,
                  costPrice: row.costPrice || costPrice,
                },
              ];
            }
            next = syncQtyCostFromBatches(next);
          } else if (!meta.hasBatch) {
            next.batches = [];
            next.costPrice = row.costPrice || costPrice;
          }

          return next;
        })
      );
    })();

    return () => {
      cancelled = true;
    };
  }, [initialData?.items, branchId, batchTracking, mrpEnabled]);

  useEffect(() => {
    if (!searchTerm.trim() || branchId <= 0) {
      setSearchResults([]);
      return;
    }

    const timer = setTimeout(() => {
      setSearchLoading(true);
      void (async () => {
        try {
          const res = await apiClient.get('/products', {
            params: { branchId, search: searchTerm, pageSize: 20 },
            headers: { 'X-Branch-Id': String(branchId) },
          });
          const data = (res.data as { products?: unknown[] })?.products ?? [];
          setSearchResults(
            (data as Record<string, unknown>[]).map((p) => ({
              id: Number(p.id ?? p.Id ?? 0),
              productName: String(p.productName ?? p.ProductName ?? ''),
              productCode: String(p.productCode ?? p.ProductCode ?? ''),
              isVariantEnabled: Boolean(p.isVariantEnabled ?? p.IsVariantEnabled ?? false),
              hasBatch: Boolean(
                p.hasBatch ?? p.HasBatch ?? p.hasBatchTracking ?? p.HasBatchTracking ?? false
              ),
              hasExpiry: Boolean(
                p.hasExpiry ?? p.HasExpiry ?? p.hasExpiryTracking ?? p.HasExpiryTracking ?? false
              ),
              mrp: p.mrp != null || p.MRP != null ? Number(p.mrp ?? p.MRP) : null,
            }))
          );
        } catch {
          setSearchResults([]);
        } finally {
          setSearchLoading(false);
        }
      })();
    }, 250);

    return () => clearTimeout(timer);
  }, [searchTerm, branchId]);

  useEffect(() => {
    const handler = (e: MouseEvent) => {
      if (searchDropdownRef.current && !searchDropdownRef.current.contains(e.target as Node)) {
        closeSearch();
      }
    };
    document.addEventListener('mousedown', handler);
    return () => document.removeEventListener('mousedown', handler);
  }, []);

  const openSearch = useCallback((rowKey: string) => {
    setSearchRowKey(rowKey);
    setSearchTerm('');
    setSearchResults([]);
    setTimeout(() => searchInputRef.current?.focus(), 50);
  }, []);

  const closeSearch = () => {
    setSearchRowKey(null);
    setSearchTerm('');
    setSearchResults([]);
  };

  const rowNeedsBatch = (row: ItemRow) => batchTracking && row.hasBatch && row.productId > 0;

  const selectProduct = async (
    product: ProductOption,
    opts?: { rowKey?: string; variantId?: number | null; unitId?: number | null }
  ) => {
    const targetRowKey = opts?.rowKey ?? searchRowKey;
    if (!targetRowKey) return;
    closeSearch();

    let units: UnitOption[] = [];
    let variants: VariantOption[] = [];
    let productCostPrice = 0;
    let productSellingPrice = 0;
    let isVariantEnabledFromDetail = false;
    let hasBatch = Boolean(product.hasBatch);
    let hasExpiry = Boolean(product.hasExpiry);

    try {
      const res = await apiClient.get(`/products/${product.id}`, {
        params: { branchId },
        headers: { 'X-Branch-Id': String(branchId) },
      });
      const d = res.data as Record<string, unknown>;
      isVariantEnabledFromDetail = Boolean(d.isVariantEnabled ?? d.IsVariantEnabled ?? false);
      productCostPrice = Number(d.costPrice ?? d.CostPrice ?? 0);
      productSellingPrice = Number(d.sellingPrice ?? d.SellingPrice ?? 0);
      hasBatch = Boolean(
        d.hasBatch ??
          d.HasBatch ??
          d.hasBatchTracking ??
          d.HasBatchTracking ??
          d.isBatchRequired ??
          d.IsBatchRequired ??
          product.hasBatch ??
          false
      );
      hasExpiry = Boolean(
        d.hasExpiry ??
          d.HasExpiry ??
          d.hasExpiryTracking ??
          d.HasExpiryTracking ??
          product.hasExpiry ??
          false
      );
      units = mapProductUnits(d);
      variants = mapProductVariants(d);
    } catch {
      /* use list flags */
    }

    const hasVariants = variantFeatureEnabled && (isVariantEnabledFromDetail || variants.length > 0);
    const baseUnit = units.find((u) => u.isBaseUnit) ?? units[0];
    const preferredVariant =
      opts?.variantId != null ? variants.find((v) => v.id === opts.variantId) : undefined;
    const preferredUnit =
      opts?.unitId != null ? units.find((u) => u.id === opts.unitId) : undefined;
    const selectedVariantId =
      hasVariants && variants.length > 0 ? (preferredVariant?.id ?? variants[0].id) : null;
    const selectedUnit = preferredUnit ?? baseUnit;
    const selectedUnitId = selectedUnit?.id ?? 0;
    const costPrice = resolvePurchaseCostPrice(
      productCostPrice,
      units,
      selectedUnitId,
      selectedVariantId,
      variants
    );
    const needsBatch = batchTracking && hasBatch;
    // Like cost: default MRP from unit/product selling price (editable in batch modal).
    const mrpVal = mrpEnabled
      ? resolvePurchaseDefaultMrp(
          productSellingPrice,
          units,
          selectedUnitId,
          selectedVariantId,
          variants
        )
      : null;

    setRows((prev) =>
      prev.map((r) =>
        r.key === targetRowKey
          ? {
              ...r,
              productId: product.id,
              productName: product.productName,
              productCode: product.productCode,
              isVariantEnabled: hasVariants,
              variantId: selectedVariantId,
              unitId: selectedUnitId,
              unitName: selectedUnit?.unitName ?? '',
              conversionFactor: selectedUnit?.conversionFactor ?? 1,
              costPrice,
              quantity: 1,
              units,
              variants,
              productCostPrice,
              productSellingPrice,
              hasBatch,
              hasExpiry,
              productMrp: mrpVal,
              batches: needsBatch ? [emptyBatch(costPrice, mrpVal)] : [],
            }
          : r
      )
    );

    if (needsBatch) {
      setBatchModalRowKey(targetRowKey);
    }
  };

  const updateRow = (key: string, field: Partial<ItemRow>) => {
    setRows((prev) =>
      prev.map((r) => {
        if (r.key !== key) return r;
        let updated = { ...r, ...field };
        if ('unitId' in field) {
          const unit = updated.units.find((u) => u.id === updated.unitId);
          if (unit) {
            updated.unitName = unit.unitName;
            updated.conversionFactor = unit.conversionFactor > 0 ? unit.conversionFactor : 1;
          }
        }
        if ('unitId' in field || 'variantId' in field) {
          const cost = resolvePurchaseCostPrice(
            updated.productCostPrice,
            updated.units,
            updated.unitId,
            updated.variantId,
            updated.variants
          );
          updated.costPrice = cost;

          // Same as cost: refresh default MRP from selling price for the new unit (still editable).
          if (mrpEnabled) {
            const mrp = resolvePurchaseDefaultMrp(
              updated.productSellingPrice,
              updated.units,
              updated.unitId,
              updated.variantId,
              updated.variants
            );
            updated.productMrp = mrp;
            if (rowNeedsBatch(updated) && updated.batches.length > 0) {
              updated.batches = updated.batches.map((b) => ({
                ...b,
                costPrice: cost,
                mrp,
              }));
            }
          } else if (rowNeedsBatch(updated) && updated.batches.length > 0) {
            updated.batches = updated.batches.map((b) => ({ ...b, costPrice: cost }));
          }

          if (rowNeedsBatch(updated) && updated.batches.length > 0) {
            updated = syncQtyCostFromBatches(updated);
          }
        }
        if (
          'unitId' in field &&
          updated.variantId == null &&
          updated.isVariantEnabled &&
          updated.variants.length > 0
        ) {
          updated.variantId = updated.variants[0].id;
        }
        return updated;
      })
    );
  };

  const applyBatches = (rowKey: string, batches: BatchLine[]) => {
    setRows((prev) =>
      prev.map((r) => {
        if (r.key !== rowKey) return r;
        return syncQtyCostFromBatches({ ...r, batches });
      })
    );
    setBatchModalRowKey(null);
  };

  const resetRow = (key: string) => {
    setRows((prev) => prev.map((r) => (r.key === key ? { ...emptyRow(), key: r.key } : r)));
  };

  const removeRow = (key: string) => {
    if (rows.length <= 1) {
      resetRow(key);
    } else {
      setRows((prev) => prev.filter((r) => r.key !== key));
    }
    if (searchRowKey === key) closeSearch();
    if (batchModalRowKey === key) setBatchModalRowKey(null);
  };

  const addRow = () => {
    setRows((prev) => [...prev, emptyRow()]);
  };

  /** Barcode scanned (or linked/created via the dialog): add the line, or +1 qty if it is already there. */
  const handleBarcodeResolved = async (match: BarcodeLookupResult) => {
    const sameLine = rows.find(
      (r) =>
        r.productId === match.productId &&
        (r.variantId ?? null) === (match.variantId ?? null) &&
        (match.unitId == null || r.unitId === match.unitId)
    );

    if (sameLine) {
      if (rowNeedsBatch(sameLine)) {
        // Batch-tracked items need batch details — add an empty batch line and reopen the dialog instead of silently +1.
        setRows((prev) =>
          prev.map((r) =>
            r.key === sameLine.key
              ? { ...r, batches: [...r.batches, emptyBatch(r.costPrice, r.productMrp ?? null)] }
              : r
          )
        );
        setBatchModalRowKey(sameLine.key);
      } else {
        updateRow(sameLine.key, { quantity: (Number(sameLine.quantity) || 0) + 1 });
      }
      return;
    }

    const emptyExisting = rows.find((r) => r.productId <= 0);
    let targetKey = emptyExisting?.key;
    if (!targetKey) {
      const fresh = emptyRow();
      targetKey = fresh.key;
      setRows((prev) => [...prev, fresh]);
    }

    await selectProduct(
      {
        id: match.productId,
        productName: match.productName,
        productCode: match.productCode,
        isVariantEnabled: match.variantId != null,
      },
      { rowKey: targetKey, variantId: match.variantId ?? null, unitId: match.unitId ?? null }
    );
  };

  const filledRows = rows.filter((r) => r.productId > 0);
  const grandTotal = filledRows.reduce((s, r) => s + rowTotal(r, rowNeedsBatch(r)), 0);

  const validateForm = () => {
    const nextErrors: Record<string, string> = {};
    if (supplierId <= 0) nextErrors.supplierId = 'Supplier is required';
    if (stockFeatureEnabled && warehouseId <= 0) nextErrors.warehouseId = 'Warehouse is required';
    if (branchId <= 0) nextErrors.branchId = branchError ?? 'Branch is required';
    if (!stockFeatureEnabled && warehouseId <= 0) {
      nextErrors.warehouseId = 'No warehouse available — create one or enable Stock Tracking';
    }

    const filled = rows.filter((r) => r.productId > 0);
    const missingVariantRows = variantFeatureEnabled
      ? filled.filter(
          (r) =>
            r.isVariantEnabled &&
            r.variants.length > 0 &&
            (r.variantId == null || r.variantId <= 0)
        )
      : [];

    if (filled.length === 0) {
      nextErrors.items = 'At least one product is required';
    } else if (missingVariantRows.length > 0) {
      nextErrors.items = 'All variant-enabled products must have a variant selected';
    } else {
      for (const r of filled) {
        if (r.unitId <= 0) {
          nextErrors.items = 'All added items must have a unit';
          break;
        }
        if (rowNeedsBatch(r)) {
          if (r.batches.length === 0) {
            nextErrors.items = `Enter batches for ${r.productName || 'product'}`;
            break;
          }
          const badBatch = r.batches.find(
            (b) =>
              !String(b.batchNo ?? '').trim() ||
              !(b.quantity > 0) ||
              !(b.costPrice > 0) ||
              (expiryTracking && r.hasExpiry && !b.expiryDate)
          );
          if (badBatch) {
            nextErrors.items = `Complete batch entry for ${r.productName || 'product'}`;
            break;
          }
          const expired = r.batches.find((b) => {
            if (!(expiryTracking && r.hasExpiry && b.expiryDate)) return false;
            const exp = new Date(b.expiryDate);
            const today = new Date();
            today.setHours(0, 0, 0, 0);
            return !Number.isNaN(exp.getTime()) && exp < today;
          });
          if (expired) {
            nextErrors.items = 'Cannot purchase products with an expired batch date';
            break;
          }
        } else if (!(r.quantity > 0)) {
          nextErrors.items = 'Quantity must be greater than zero';
          break;
        } else if (!(r.costPrice > 0)) {
          nextErrors.items = 'Cost price must be greater than zero for all items';
          break;
        }
      }
    }

    setErrors(nextErrors);
    return Object.keys(nextErrors).length === 0;
  };

  const handleReset = () => {
    setInvoiceNo(safeString(initialData?.invoiceNo));
    if (!isEditMode) setInvoiceCodeResetKey((key) => key + 1);
    setSupplierId(Number(initialData?.supplierId ?? 0));
    setWarehouseId(Number(initialData?.warehouseId ?? 0));
    setPurchaseDate(
      initialData?.purchaseDate
        ? String(initialData.purchaseDate).slice(0, 10)
        : new Date().toISOString().slice(0, 10)
    );
    setNotes(safeString(initialData?.notes));
    setIsCreditPurchase(Boolean(initialData?.isCreditPurchase));
    setShowNotes(Boolean(safeString(initialData?.notes)));
    setRows(buildRowsFromInitial(initialData?.items));
    setErrors({});
    closeSearch();
    setBatchModalRowKey(null);
  };

  const submitModeRef = useRef<PurchaseSubmitMode>('draft');

  const flattenItems = (): PurchaseItemFormData[] => {
    const items: PurchaseItemFormData[] = [];
    for (const r of rows) {
      if (r.productId <= 0 || r.unitId <= 0) continue;
      if (rowNeedsBatch(r) && r.batches.length > 0) {
        for (const b of r.batches) {
          items.push({
            productId: r.productId,
            variantId: r.variantId,
            unitId: r.unitId,
            quantity: b.quantity,
            conversionFactor: r.conversionFactor,
            costPrice: b.costPrice,
            batchNo: b.batchNo.trim() || undefined,
            expiryDate: b.expiryDate || null,
            mrp: mrpEnabled ? b.mrp : null,
          });
        }
      } else {
        items.push({
          productId: r.productId,
          variantId: r.variantId,
          unitId: r.unitId,
          quantity: r.quantity,
          conversionFactor: r.conversionFactor,
          costPrice: r.costPrice,
          batchNo: undefined,
          expiryDate: null,
          mrp: mrpEnabled ? r.productMrp : null,
        });
      }
    }
    return items;
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!validateForm()) return;
    onSubmit(
      {
        invoiceNo: invoiceNo.trim(),
        supplierId,
        warehouseId,
        purchaseDate,
        notes: notes.trim(),
        isCreditPurchase,
        branchId,
        items: flattenItems(),
      },
      submitModeRef.current
    );
  };

  const batchModalRow = batchModalRowKey
    ? rows.find((r) => r.key === batchModalRowKey) ?? null
    : null;

  return (
    <form onSubmit={handleSubmit} className="flex h-full min-h-0 flex-col bg-gray-50/40">
      {/* ── Header (compact) ── */}
      <div className="shrink-0 space-y-3 border-b border-gray-200 bg-white px-5 py-4">
        {errors.branchId && <p className="text-sm text-red-600">{errors.branchId}</p>}

        <div className={`grid grid-cols-2 gap-3 ${stockFeatureEnabled ? 'lg:grid-cols-4' : 'lg:grid-cols-3'}`}>
          <FormSelect
            label="Supplier"
            name="supplierId"
            value={String(supplierId || '')}
            onChange={(e) => {
              setSupplierId(Number(e.target.value || 0));
              setErrors((prev) => ({ ...prev, supplierId: '' }));
            }}
            options={[
              { label: 'Select supplier', value: '' },
              ...suppliers.map((s) => ({ label: s.name, value: String(s.id) })),
            ]}
            error={errors.supplierId}
            required
            disabled={isPosted}
          />
          <CodeFieldWithGenerate
            label="Invoice No"
            name="invoiceNo"
            value={invoiceNo}
            onChange={(value) => {
              setInvoiceNo(value);
              setErrors((prev) => ({ ...prev, invoiceNo: '' }));
            }}
            module={CODE_MODULES.Purchase}
            branchId={branchId}
            error={errors.invoiceNo}
            isEditMode={isEditMode}
            resetKey={invoiceCodeResetKey}
          />
          <FormInput
            label="Invoice Date"
            name="purchaseDate"
            type="date"
            value={purchaseDate}
            onChange={(e) => setPurchaseDate(e.target.value)}
            required
            disabled={isPosted}
          />
          {stockFeatureEnabled && (
            <FormSelect
              label="Warehouse"
              name="warehouseId"
              value={String(warehouseId || '')}
              onChange={(e) => {
                setWarehouseId(Number(e.target.value || 0));
                setErrors((prev) => ({ ...prev, warehouseId: '' }));
              }}
              options={[
                { label: 'Select warehouse', value: '' },
                ...warehouses.map((w) => ({ label: w.name, value: String(w.id) })),
              ]}
              error={errors.warehouseId}
              required
              disabled={isPosted}
            />
          )}
        </div>
        {errors.warehouseId && !stockFeatureEnabled && (
          <p className="text-sm text-red-600">{errors.warehouseId}</p>
        )}

        <div className="flex flex-wrap items-center gap-4">
          <label className="inline-flex cursor-pointer items-center gap-2 text-sm text-gray-700">
            <input
              type="checkbox"
              checked={isCreditPurchase}
              disabled={isPosted}
              onChange={(e) => setIsCreditPurchase(e.target.checked)}
              className="h-4 w-4 rounded border-gray-300 text-blue-600 focus:ring-blue-500"
            />
            Credit Purchase
          </label>
          <button
            type="button"
            onClick={() => setShowNotes((v) => !v)}
            className="text-sm font-medium text-blue-600 hover:underline"
          >
            {showNotes ? 'Hide notes' : 'Add notes'}
          </button>
        </div>

        {showNotes && (
          <FormTextarea
            label="Notes"
            name="notes"
            value={notes}
            onChange={(e) => setNotes(e.target.value)}
            rows={2}
            disabled={isPosted}
          />
        )}
      </div>

      {/* ── Line items ── */}
      <div className="flex min-h-0 flex-1 flex-col px-5 py-4">
          <div className="mb-2 flex items-center justify-between">
            <div>
              <h3 className="text-sm font-semibold text-gray-900">Line Items</h3>
              <p className="text-xs text-gray-500">
                {filledRows.length} product{filledRows.length === 1 ? '' : 's'}
                {batchTracking ? ' · use Batch on a row for medical stock' : ''}
              </p>
            </div>
            {!isPosted && (
              <button
                type="button"
                onClick={addRow}
                className="inline-flex items-center gap-1 rounded-md bg-blue-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-blue-700"
              >
                <svg className="h-4 w-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 4v16m8-8H4" />
                </svg>
                Add Row
              </button>
            )}
          </div>

          {!isPosted && (
            <BarcodeScanBar
              className="mb-3"
              branchId={branchId}
              onResolved={handleBarcodeResolved}
            />
          )}

          {errors.items && (
            <div className="mb-2 rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
              {errors.items}
            </div>
          )}

          <div className="flex min-h-0 flex-1 flex-col overflow-hidden rounded-lg border border-gray-200 bg-white shadow-sm">
            <div
              className="shrink-0 grid gap-2 border-b border-gray-200 bg-gray-50 px-3 py-2.5 text-xs font-semibold uppercase tracking-wide text-gray-500"
              style={{ gridTemplateColumns: lineGridColumns }}
            >
              <div>Product</div>
              {variantFeatureEnabled && <div>Variant</div>}
              {unitFeatureEnabled && <div>Unit</div>}
              <div className="text-right">Qty</div>
              <div className="text-right">Base Qty</div>
              <div className="text-right">Cost</div>
              <div className="text-right">Total</div>
              <div className="text-center">Action</div>
            </div>

            <div className="min-h-0 flex-1 divide-y divide-gray-100 overflow-y-auto">
              {rows.map((row, idx) => {
                const needsBatch = rowNeedsBatch(row);
                const qtyLocked = needsBatch;
                const total = rowTotal(row, needsBatch);
                const baseQty =
                  row.conversionFactor > 0 ? row.quantity * row.conversionFactor : row.quantity;
                const batchCount = row.batches.filter((b) => String(b.batchNo).trim()).length;
                const batchIncomplete =
                  needsBatch &&
                  (row.batches.length === 0 ||
                    row.batches.some(
                      (b) =>
                        !String(b.batchNo).trim() ||
                        !(b.quantity > 0) ||
                        (expiryTracking && row.hasExpiry && !b.expiryDate)
                    ));

                return (
                  <div
                    key={row.key}
                    className={`grid items-center gap-2 px-3 py-2.5 ${
                      row.productId > 0 ? 'bg-white' : 'bg-gray-50/50'
                    }`}
                    style={{ gridTemplateColumns: lineGridColumns }}
                  >
                    {/* Product */}
                    <div className="min-w-0 pr-1">
                      {searchRowKey === row.key ? (
                        <div className="relative" ref={searchDropdownRef}>
                          <div className="flex items-center gap-1 rounded-md border border-blue-400 bg-white px-2 py-1.5 ring-2 ring-blue-100">
                            <input
                              ref={searchInputRef}
                              type="text"
                              value={searchTerm}
                              onChange={(e) => setSearchTerm(e.target.value)}
                              placeholder="Search name / code…"
                              className="min-w-0 flex-1 bg-transparent text-sm outline-none"
                              onKeyDown={(e) => e.key === 'Escape' && closeSearch()}
                            />
                            {searchLoading && (
                              <svg
                                className="h-3.5 w-3.5 animate-spin text-blue-500"
                                fill="none"
                                viewBox="0 0 24 24"
                              >
                                <circle
                                  className="opacity-25"
                                  cx="12"
                                  cy="12"
                                  r="10"
                                  stroke="currentColor"
                                  strokeWidth="4"
                                />
                                <path
                                  className="opacity-75"
                                  fill="currentColor"
                                  d="M4 12a8 8 0 018-8v8H4z"
                                />
                              </svg>
                            )}
                            <button
                              type="button"
                              onClick={closeSearch}
                              className="text-xs text-gray-500 hover:text-gray-700"
                            >
                              Cancel
                            </button>
                          </div>
                          {searchResults.length > 0 && (
                            <div className="absolute left-0 top-full z-50 mt-1 max-h-56 w-80 overflow-auto rounded-lg border border-gray-200 bg-white shadow-xl">
                              {searchResults.map((p) => (
                                <button
                                  key={p.id}
                                  type="button"
                                  onClick={() => void selectProduct(p)}
                                  className="flex w-full items-center justify-between px-3 py-2.5 text-left text-sm hover:bg-blue-50"
                                >
                                  <div>
                                    <p className="font-medium text-gray-900">{p.productName}</p>
                                    <p className="text-xs text-gray-400">{p.productCode}</p>
                                  </div>
                                  {batchTracking && p.hasBatch && (
                                    <span className="ml-2 shrink-0 rounded bg-sky-100 px-1.5 py-0.5 text-[10px] font-medium text-sky-700">
                                      Batch
                                    </span>
                                  )}
                                </button>
                              ))}
                            </div>
                          )}
                          {searchTerm.length > 1 && !searchLoading && searchResults.length === 0 && (
                            <div className="absolute left-0 top-full z-50 mt-1 w-72 rounded-lg border border-gray-200 bg-white px-3 py-3 text-sm text-gray-500 shadow-xl">
                              No products found
                            </div>
                          )}
                        </div>
                      ) : row.productId > 0 ? (
                        <div className="min-w-0">
                          <p className="truncate text-sm font-medium text-gray-900">{row.productName}</p>
                          {row.productCode && (
                            <p className="text-xs text-gray-400">{row.productCode}</p>
                          )}
                          {!isPosted && (
                            <button
                              type="button"
                              onClick={() => openSearch(row.key)}
                              className="mt-0.5 text-xs font-medium text-blue-600 hover:underline"
                            >
                              Change
                            </button>
                          )}
                        </div>
                      ) : (
                        <button
                          type="button"
                          onClick={() => openSearch(row.key)}
                          disabled={isPosted}
                          className="flex w-full items-center gap-1.5 rounded-md border border-dashed border-gray-300 px-2 py-1.5 text-xs text-gray-400 hover:border-blue-400 hover:bg-blue-50 hover:text-blue-600 disabled:opacity-50"
                        >
                          Row {idx + 1} — Select product
                        </button>
                      )}
                    </div>

                    {variantFeatureEnabled && (
                      <div>
                        {row.isVariantEnabled && row.variants.length > 0 ? (
                          <select
                            value={row.variantId ?? ''}
                            disabled={isPosted || row.productId <= 0}
                            onChange={(e) =>
                              updateRow(row.key, {
                                variantId: e.target.value ? Number(e.target.value) : null,
                              })
                            }
                            className={inputCls}
                          >
                            <option value="">— Select —</option>
                            {row.variants.map((v) => (
                              <option key={v.id} value={v.id}>
                                {v.variantName}
                              </option>
                            ))}
                          </select>
                        ) : (
                          <span className="text-sm text-gray-300">—</span>
                        )}
                      </div>
                    )}

                    {unitFeatureEnabled && (
                      <div>
                        {row.units.length > 0 ? (
                          <select
                            value={row.unitId || ''}
                            disabled={isPosted || row.productId <= 0}
                            onChange={(e) =>
                              updateRow(row.key, { unitId: Number(e.target.value || 0) })
                            }
                            className={inputCls}
                          >
                            {row.units.map((u) => (
                              <option key={u.id} value={u.id}>
                                {u.unitName}
                              </option>
                            ))}
                          </select>
                        ) : (
                          <span className="text-sm text-gray-300">—</span>
                        )}
                      </div>
                    )}

                    <div>
                      <input
                        type="number"
                        min={0.001}
                        step="any"
                        value={row.quantity}
                        disabled={isPosted || row.productId <= 0 || qtyLocked}
                        title={qtyLocked ? 'Qty is set from batches' : undefined}
                        onChange={(e) =>
                          updateRow(row.key, { quantity: parseFloat(e.target.value) || 0 })
                        }
                        className={`${inputCls} text-right`}
                      />
                    </div>

                    <div className="text-right text-sm text-gray-600">
                      {row.productId > 0 ? baseQty.toFixed(2) : (
                        <span className="text-gray-300">—</span>
                      )}
                    </div>

                    <div>
                      <input
                        type="number"
                        min={0}
                        step="0.01"
                        value={Number.isFinite(row.costPrice) ? row.costPrice : 0}
                        disabled={isPosted || row.productId <= 0 || qtyLocked}
                        title={qtyLocked ? 'Cost is set from batches' : undefined}
                        onChange={(e) =>
                          updateRow(row.key, { costPrice: parseFloat(e.target.value) || 0 })
                        }
                        className={`${inputCls} text-right`}
                      />
                    </div>

                    <div className="text-right text-sm font-semibold text-gray-800">
                      {row.productId > 0 ? total.toFixed(2) : (
                        <span className="font-normal text-gray-300">—</span>
                      )}
                    </div>

                    <div className="flex items-center justify-center gap-1">
                      {needsBatch && (
                        <button
                          type="button"
                          onClick={() => setBatchModalRowKey(row.key)}
                          title={batchIncomplete ? 'Batches required' : 'Edit batches'}
                          className={`rounded p-1.5 ${
                            batchIncomplete
                              ? 'bg-amber-50 text-amber-600 ring-1 ring-amber-200'
                              : 'text-sky-600 hover:bg-sky-50'
                          }`}
                        >
                          <svg className="h-4 w-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                            <path
                              strokeLinecap="round"
                              strokeLinejoin="round"
                              strokeWidth={2}
                              d="M19 11H5m14 0a2 2 0 012 2v6a2 2 0 01-2 2H5a2 2 0 01-2-2v-6a2 2 0 012-2m14 0V9a2 2 0 00-2-2M5 11V9a2 2 0 012-2m0 0V5a2 2 0 012-2h6a2 2 0 012 2v2M7 7h10"
                            />
                          </svg>
                          {batchCount > 0 && (
                            <span className="sr-only">{batchCount} batches</span>
                          )}
                        </button>
                      )}
                      {!isPosted && (row.productId > 0 || rows.length > 1) ? (
                        <button
                          type="button"
                          onClick={() => removeRow(row.key)}
                          className="rounded p-1.5 text-gray-400 hover:bg-red-50 hover:text-red-500"
                          title="Remove"
                        >
                          <svg className="h-4 w-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                            <path
                              strokeLinecap="round"
                              strokeLinejoin="round"
                              strokeWidth={2}
                              d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16"
                            />
                          </svg>
                        </button>
                      ) : !needsBatch ? (
                        <span className="text-gray-200">—</span>
                      ) : null}
                    </div>
                  </div>
                );
              })}
            </div>

            <div className="flex shrink-0 items-center justify-between rounded-b-lg border-t border-gray-200 bg-gray-50 px-4 py-3">
              <span className="text-sm font-medium text-gray-500">
                {filledRows.length} of {rows.length}{' '}
                {rows.length === 1 ? 'row' : 'rows'} filled
              </span>
              <div className="flex items-center gap-3">
                <span className="text-sm font-medium text-gray-600">Grand Total</span>
                <span className="min-w-[100px] rounded-md bg-blue-600 px-4 py-1.5 text-right text-sm font-bold text-white">
                  {grandTotal.toFixed(2)}
                </span>
              </div>
            </div>
          </div>
      </div>

      {/* ── Sticky actions ── */}
      <div className="flex shrink-0 items-center justify-between border-t border-gray-200 bg-white px-5 py-3">
        <FormButton type="button" label="Reset" variant="secondary" onClick={handleReset} />
        {isPosted ? (
          <span className="text-sm font-medium text-gray-500">Posted — read only</span>
        ) : (
          <div className="flex gap-2">
            <FormButton
              type="submit"
              label="Save as Draft"
              variant="secondary"
              loading={isLoading}
              onClick={() => {
                submitModeRef.current = 'draft';
              }}
            />
            <FormButton
              type="submit"
              label="Post Purchase"
              variant="primary"
              loading={isLoading}
              onClick={() => {
                submitModeRef.current = 'post';
              }}
            />
          </div>
        )}
      </div>

      {batchModalRow && (
        <BatchEntryModal
          open={Boolean(batchModalRowKey)}
          productName={batchModalRow.productName}
          unitName={batchModalRow.unitName || 'unit'}
          requireExpiry={expiryTracking && batchModalRow.hasExpiry}
          mrpEnabled={mrpEnabled}
          readOnly={isPosted}
          initialBatches={batchModalRow.batches}
          defaultCost={batchModalRow.costPrice || batchModalRow.productCostPrice}
          defaultMrp={batchModalRow.productMrp}
          onClose={() => setBatchModalRowKey(null)}
          onApply={(batches) => applyBatches(batchModalRow.key, batches)}
        />
      )}
    </form>
  );
};

export default PurchaseForm;
