import React, {
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
} from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../../contexts/AuthContext';
import { hasBranchContext } from '../../types/permissions';
import { warehouseService, type WarehouseItem } from '../warehouse/warehouseService';
import { customerService, type CustomerDetail } from '../customer/customerService';
import {
  posService,
  type CartItem,
  type PosCustomer,
  type PosProductLookup,
  type PosSearchGroup,
  type SaleInvoiceDto,
  cartKey,
  computeLineTotal,
  lookupToCartItem,
  groupRowToLookup,
  applyUnitToCartItem,
  resolveSaleUnitPrice,
  applyBatchSaleRateToCartItem,
  usesBatchSaleRatePricing,
  resolveBatchUnitPrice,
  checkStockForCartLine,
  validateCartStock,
} from './posService';
import { UnitSelector, lastUnitStorageKey } from './UnitSelector';
import { ReceiptPrintModal } from '../../components/receipt';
import { getApiErrorMessage } from '../../services/api';
import { useBusinessCurrency } from '../../hooks/useBusinessCurrency';
import { useProductFeatureSettings } from '../../hooks/useUnitVariantSettings';
import { usePosModuleMode } from '../../hooks/usePosModuleMode';
import { fireKitchenFromCart, maybePrintKot, maybePrintKotForSale } from '../kitchen/maybePrintKot';
import { applySelectedBatch, attachFifoBatch } from '../product/productBatchService';
import BarcodeLinkDialog from '../../components/forms/BarcodeLinkDialog';
import { usePermission } from '../../hooks/usePermission';
import { tableService, type FloorTable } from '../tables/tableService';
import WaiterSelect from './WaiterSelect';

// ─── helpers ─────────────────────────────────────────────────────────────────

function useDebounce<T>(value: T, delay: number): T {
  const [dv, setDv] = useState(value);
  useEffect(() => {
    const t = setTimeout(() => setDv(value), delay);
    return () => clearTimeout(t);
  }, [value, delay]);
  return dv;
}

// ─── Payment Modal ────────────────────────────────────────────────────────────

interface PaymentModalProps {
  grandTotal: number;
  hasCustomer: boolean;
  onClose: () => void;
  onConfirm: (method: 'Cash' | 'Card' | 'Mixed' | 'Credit', paid: number, cash: number, card: number) => void;
  loading: boolean;
}

const PaymentModal: React.FC<PaymentModalProps> = ({ grandTotal, hasCustomer, onClose, onConfirm, loading }) => {
  const { fmt } = useBusinessCurrency();
  const [method, setMethod] = useState<'Cash' | 'Card' | 'Mixed' | 'Credit'>('Cash');
  const [cash, setCash] = useState(grandTotal);
  const [card, setCard] = useState(0);
  const cashRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    setCash(grandTotal);
    setCard(0);
  }, [grandTotal]);

  useEffect(() => {
    setTimeout(() => { cashRef.current?.focus(); cashRef.current?.select(); }, 50);
  }, [method]);

  const paid = method === 'Credit' ? 0 : method === 'Mixed' ? cash + card : method === 'Cash' ? cash : card;
  const change = method === 'Credit' ? 0 : Math.max(0, paid - grandTotal);
  const isValid = method === 'Credit'
    ? hasCustomer
    : method === 'Mixed'
      ? Math.abs(cash + card - grandTotal) < 0.01
      : paid >= grandTotal;

  const handleConfirm = () => {
    if (!isValid) return;
    onConfirm(
      method,
      paid,
      method === 'Cash' || method === 'Mixed' ? cash : 0,
      method === 'Card' || method === 'Mixed' ? card : 0
    );
  };

  const methodBtns: { key: 'Cash' | 'Card' | 'Mixed' | 'Credit'; label: string; icon: string }[] = [
    { key: 'Cash', label: 'Cash', icon: '💵' },
    { key: 'Card', label: 'Card', icon: '💳' },
    { key: 'Mixed', label: 'Mixed', icon: '🔀' },
    { key: 'Credit', label: 'Credit', icon: '📝' },
  ];

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 backdrop-blur-sm">
      <div className="bg-white rounded-2xl shadow-2xl w-full max-w-md mx-4 overflow-hidden border border-gray-200">
        {/* Header */}
        <div className="bg-blue-600 px-6 py-5">
          <p className="text-blue-100 text-sm font-medium">Total Due</p>
          <p className="text-4xl font-black text-white mt-1">{fmt(grandTotal)}</p>
        </div>

        <div className="p-6 space-y-5">
          {/* Payment method selector */}
          <div className="grid grid-cols-2 gap-2">
            {methodBtns.map((m) => (
              <button
                key={m.key}
                onClick={() => {
                  setMethod(m.key);
                  if (m.key === 'Cash') { setCash(grandTotal); setCard(0); }
                  else if (m.key === 'Card') { setCash(0); setCard(grandTotal); }
                  else if (m.key === 'Mixed') { setCash(grandTotal); setCard(0); }
                }}
                className={`py-3 rounded-xl font-semibold text-sm transition-all border ${
                  method === m.key
                    ? 'bg-blue-600 border-blue-600 text-white shadow-sm'
                    : 'bg-white border-gray-200 text-gray-600 hover:border-blue-300 hover:text-blue-600'
                }`}
              >
                <span className="mr-1">{m.icon}</span>{m.label}
              </button>
            ))}
          </div>

          {method === 'Credit' && (
            <div className={`rounded-xl p-4 text-center ${hasCustomer ? 'bg-amber-50 border border-amber-200' : 'bg-red-50 border border-red-200'}`}>
              <p className="text-sm font-medium text-gray-700">Credit Sale — full amount on customer account</p>
              <p className="text-2xl font-black text-gray-800 mt-1">{fmt(grandTotal)}</p>
              {!hasCustomer && (
                <p className="text-red-600 text-xs mt-2">Select a customer before completing a credit sale.</p>
              )}
            </div>
          )}

          {/* Amount inputs */}
          {method !== 'Credit' && method === 'Cash' && (
            <div>
              <label className="block text-sm font-semibold text-gray-700 mb-1.5">Cash Received</label>
              <input
                ref={cashRef}
                type="number"
                value={cash}
                onChange={(e) => setCash(parseFloat(e.target.value) || 0)}
                className="w-full px-4 py-3 text-2xl font-bold border-2 border-gray-200 rounded-xl focus:outline-none focus:border-blue-500 transition"
              />
            </div>
          )}
          {method !== 'Credit' && method === 'Card' && (
            <div>
              <label className="block text-sm font-semibold text-gray-700 mb-1.5">Card Amount</label>
              <input
                type="number"
                value={card}
                onChange={(e) => setCard(parseFloat(e.target.value) || 0)}
                className="w-full px-4 py-3 text-2xl font-bold border-2 border-gray-200 rounded-xl focus:outline-none focus:border-blue-500 transition"
              />
            </div>
          )}
          {method !== 'Credit' && method === 'Mixed' && (
            <div className="space-y-3">
              <div>
                <label className="block text-sm font-semibold text-gray-700 mb-1">💵 Cash</label>
                <input
                  ref={cashRef}
                  type="number"
                  value={cash}
                  onChange={(e) => { const c = parseFloat(e.target.value) || 0; setCash(c); setCard(Math.max(0, grandTotal - c)); }}
                  className="w-full px-4 py-3 text-lg font-bold border-2 border-gray-200 rounded-xl focus:outline-none focus:border-blue-500 transition"
                />
              </div>
              <div>
                <label className="block text-sm font-semibold text-gray-700 mb-1">💳 Card</label>
                <input
                  type="number"
                  value={card}
                  onChange={(e) => { const c = parseFloat(e.target.value) || 0; setCard(c); setCash(Math.max(0, grandTotal - c)); }}
                  className="w-full px-4 py-3 text-lg font-bold border-2 border-gray-200 rounded-xl focus:outline-none focus:border-blue-500 transition"
                />
              </div>
              {!isValid && <p className="text-red-500 text-xs">Cash + Card must equal the total.</p>}
            </div>
          )}

          {method !== 'Credit' && (
          <div className={`rounded-xl p-4 text-center ${change > 0 ? 'bg-green-50 border border-green-200' : 'bg-gray-50 border border-gray-200'}`}>
            <p className="text-xs font-medium text-gray-500 uppercase tracking-wide">Change</p>
            <p className={`text-3xl font-black mt-1 ${change > 0 ? 'text-green-600' : 'text-gray-400'}`}>{fmt(change)}</p>
          </div>
          )}
        </div>

        <div className="px-6 pb-6 flex gap-3">
          <button onClick={onClose} className="flex-1 py-3.5 rounded-xl border border-gray-200 text-gray-600 font-semibold hover:bg-gray-50 transition">
            Cancel
          </button>
          <button
            onClick={handleConfirm}
            disabled={!isValid || loading}
            className="flex-1 py-3.5 rounded-xl bg-blue-600 hover:bg-blue-700 disabled:opacity-50 disabled:cursor-not-allowed text-white font-bold text-base transition shadow-sm"
          >
            {loading ? 'Processing…' : method === 'Credit' ? '✓ Confirm Credit Sale' : '✓ Confirm Payment'}
          </button>
        </div>
      </div>
    </div>
  );
};

// ─── Held Bills Modal ─────────────────────────────────────────────────────────

interface HeldBillsModalProps {
  bills: SaleInvoiceDto[];
  onResume: (bill: SaleInvoiceDto) => void;
  onCancel: (id: number) => void;
  onClose: () => void;
}

const HeldBillsModal: React.FC<HeldBillsModalProps> = ({ bills, onResume, onCancel, onClose }) => {
  const { fmt } = useBusinessCurrency();
  return (
  <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 backdrop-blur-sm">
    <div className="bg-white rounded-2xl shadow-2xl w-full max-w-lg mx-4 overflow-hidden border border-gray-200 max-h-[80vh] flex flex-col">
      <div className="flex items-center justify-between px-6 py-4 border-b border-gray-100">
        <div>
          <h2 className="text-lg font-bold text-gray-800">Held Bills</h2>
          <p className="text-sm text-gray-500">{bills.length} bill{bills.length !== 1 ? 's' : ''} on hold</p>
        </div>
        <button title="Close" aria-label="Close" onClick={onClose} className="w-8 h-8 flex items-center justify-center rounded-lg hover:bg-gray-100 text-gray-500 text-xl transition">×</button>
      </div>
      <div className="overflow-y-auto flex-1 divide-y divide-gray-100">
        {bills.length === 0 ? (
          <div className="p-12 text-center text-gray-400">
            <p className="text-4xl mb-3">📋</p>
            <p className="font-medium">No held bills</p>
          </div>
        ) : (
          bills.map((b) => (
            <div key={b.id} className="px-5 py-4 flex items-center gap-4 hover:bg-gray-50 transition">
              <div className="flex-1 min-w-0">
                <p className="font-semibold text-gray-800 text-sm">{b.invoiceNo}</p>
                <p className="text-xs text-gray-500 mt-0.5">{b.customerName ?? 'Walk-in Customer'} · {b.items.length} item{b.items.length !== 1 ? 's' : ''}</p>
                {b.heldNote && <p className="text-xs text-amber-600 mt-0.5 italic">"{b.heldNote}"</p>}
              </div>
              <span className="text-sm font-bold text-gray-700 tabular-nums">{fmt(b.grandTotal)}</span>
              <button onClick={() => onResume(b)} className="px-3 py-1.5 bg-blue-600 hover:bg-blue-700 text-white rounded-lg text-xs font-semibold transition">Resume</button>
              <button onClick={() => onCancel(b.id)} className="px-3 py-1.5 bg-red-50 hover:bg-red-100 text-red-600 border border-red-200 rounded-lg text-xs font-semibold transition">Cancel</button>
            </div>
          ))
        )}
      </div>
    </div>
  </div>
  );
};

// ─── Main POS Billing Page ────────────────────────────────────────────────────

const POSBillingPage: React.FC = () => {
  const { fmt } = useBusinessCurrency();
  const { user, selectedBranchId } = useAuth();
  const branchId: number = selectedBranchId ?? (user as { branchId?: number })?.branchId ?? 1;
  const businessId: number = (user as { businessId?: number })?.businessId ?? 1;
  const { variantFeatureEnabled, stockFeatureEnabled } =
    useProductFeatureSettings(
      selectedBranchId && selectedBranchId > 0 ? selectedBranchId : branchId
    );
  const posMode = usePosModuleMode(
    selectedBranchId && selectedBranchId > 0 ? selectedBranchId : branchId
  );
  const {
    isRestaurantMode,
    enableTableManagement,
    enableKitchenOrder,
    enableKotPrint: kotPrintEnabled,
    enableWaiter,
    enableBatchTracking: batchTrackingSetting,
    enableExpiryTracking,
    enableMrp,
  } = posMode;
  const batchTrackingEnabled = stockFeatureEnabled && batchTrackingSetting;

  // ── State ──
  const [warehouses, setWarehouses] = useState<WarehouseItem[]>([]);
  const [warehouseId, setWarehouseId] = useState<number>(0);
  const [cart, setCart] = useState<CartItem[]>([]);
  const [orderType, setOrderType] = useState<'Dine-in' | 'Takeaway' | 'Delivery'>('Takeaway');
  const [floorTables, setFloorTables] = useState<FloorTable[]>([]);
  const [selectedTableId, setSelectedTableId] = useState<number>(0);
  const [activeTableOrderId, setActiveTableOrderId] = useState<number>(0);
  const [lastKitchenOrderId, setLastKitchenOrderId] = useState<number>(0);
  const [kitchenBusy, setKitchenBusy] = useState(false);
  const [waiterId, setWaiterId] = useState(0);
  const [waiterName, setWaiterName] = useState('');
  const [discountMode, setDiscountMode] = useState<'percent' | 'amount'>('percent');
  const [discountInput, setDiscountInput] = useState('0');
  const [pricingType, setPricingType] = useState<'Retail' | 'Wholesale'>('Retail');
  const [customer, setCustomer] = useState<PosCustomer | null>(null);
  const [walkInCustomer, setWalkInCustomer] = useState<PosCustomer | null>(null);
  const [customerQuery, setCustomerQuery] = useState('');
  const [customerResults, setCustomerResults] = useState<PosCustomer[]>([]);
  const [showQuickAdd, setShowQuickAdd] = useState(false);
  const [barcodeInput, setBarcodeInput] = useState('');
  const [barcodeError, setBarcodeError] = useState('');
  const [barcodeLoading, setBarcodeLoading] = useState(false);
  const [unknownBarcode, setUnknownBarcode] = useState<string | null>(null);
  const productAccess = usePermission('Products');
  const canManageProducts = productAccess.canEdit || productAccess.canCreate;
  const [linkDialogOpen, setLinkDialogOpen] = useState(false);
  const [searchQuery, setSearchQuery] = useState('');
  const [searchResults, setSearchResults] = useState<PosSearchGroup[]>([]);
  const [searchLoading, setSearchLoading] = useState(false);
  const [searchError, setSearchError] = useState('');
  const [expandedGroups, setExpandedGroups] = useState<Set<number>>(new Set());
  const [showPayment, setShowPayment] = useState(false);
  const [paymentLoading, setPaymentLoading] = useState(false);
  const [showHeld, setShowHeld] = useState(false);
  const [heldBills, setHeldBills] = useState<SaleInvoiceDto[]>([]);
  const [completedInvoice, setCompletedInvoice] = useState<SaleInvoiceDto | null>(null);
  const [error, setError] = useState('');
  const [info, setInfo] = useState('');

  const barcodeRef = useRef<HTMLInputElement>(null);
  const searchRef = useRef<HTMLInputElement>(null);
  const lastUnitByProductRef = useRef<Map<string, number>>(new Map());

  const debouncedSearch = useDebounce(searchQuery, 250);
  const debouncedCustomer = useDebounce(customerQuery, 300);

  const effectiveBranchId = useMemo(() => {
    if (branchId > 0) return branchId;
    const selectedWarehouse = warehouses.find((w) => w.id === warehouseId);
    return selectedWarehouse?.branchId ?? 0;
  }, [branchId, warehouseId, warehouses]);

  // ── Load warehouses ──
  useEffect(() => {
    if (!hasBranchContext(branchId)) return;
    warehouseService.getAllActive(branchId)
      .then((r) => {
        const rows = Array.isArray(r.data) ? r.data : [];
        setWarehouses(rows);
        if (rows.length > 0) setWarehouseId(rows[0].id);
      })
      .catch(() => setError('Failed to load warehouses.'));
  }, [branchId]);

  // ── Auto-load walk-in customer ──
  useEffect(() => {
    const loadBranchId = effectiveBranchId > 0 ? effectiveBranchId : (branchId > 0 ? branchId : 0);
    if (!hasBranchContext(loadBranchId) || loadBranchId <= 0) return;
    customerService.getWalkIn(loadBranchId)
      .then((r) => {
        const wi: PosCustomer = { id: r.data.id, name: r.data.name, phone: r.data.phone ?? '', email: r.data.email ?? '' };
        setWalkInCustomer(wi);
        setCustomer(wi);   // default selection
      })
      .catch(() => {/* walk-in may not exist yet — that's ok */});
  }, [branchId, effectiveBranchId]);

  // ── Auto-focus barcode ──
  useEffect(() => { setTimeout(() => barcodeRef.current?.focus(), 200); }, []);

  // ── Restaurant tables (flag-gated) ──
  useEffect(() => {
    if (!enableTableManagement || effectiveBranchId <= 0) {
      setFloorTables([]);
      setSelectedTableId(0);
      return;
    }
    let cancelled = false;
    void tableService
      .getFloor(effectiveBranchId)
      .then((rows) => {
        if (!cancelled) setFloorTables(rows);
      })
      .catch(() => {
        if (!cancelled) setFloorTables([]);
      });
    return () => {
      cancelled = true;
    };
  }, [enableTableManagement, effectiveBranchId]);

  useEffect(() => {
    if (!enableTableManagement && orderType === 'Dine-in') {
      setOrderType('Takeaway');
    }
  }, [enableTableManagement, orderType]);

  // ── Product search (grouped with variants) ──
  useEffect(() => {
    setSearchError('');

    if (!debouncedSearch.trim()) {
      setSearchResults([]);
      setExpandedGroups(new Set());
      setSearchLoading(false);
      return;
    }

    let cancelled = false;
    setSearchLoading(true);
    const searchBranchId = effectiveBranchId > 0 ? effectiveBranchId : branchId;
    if (!hasBranchContext(searchBranchId)) {
      setSearchResults([]);
      setExpandedGroups(new Set());
      setSearchLoading(false);
      return;
    }

    posService.searchProductsGrouped(debouncedSearch, searchBranchId, warehouseId || undefined)
      .then((r) => {
        if (cancelled) return;
        setSearchResults(r.data);
        const ids = new Set(r.data.filter(g => g.isVariantEnabled).map(g => g.productId));
        setExpandedGroups(ids);
      })
      .catch(() => {
        if (!cancelled) setSearchResults([]);
      })
      .finally(() => {
        if (!cancelled) setSearchLoading(false);
      });

    return () => { cancelled = true; };
  }, [debouncedSearch, branchId, effectiveBranchId, warehouseId]);

  // Stock/add errors dismiss themselves so the cashier is never left stuck on them.
  useEffect(() => {
    if (!searchError) return;
    const t = setTimeout(() => setSearchError(''), 4000);
    return () => clearTimeout(t);
  }, [searchError]);

  // ── Customer search ──
  useEffect(() => {
    if (!debouncedCustomer.trim()) { setCustomerResults([]); return; }
    const customerBranchId = effectiveBranchId > 0 ? effectiveBranchId : branchId;
    if (!hasBranchContext(customerBranchId)) { setCustomerResults([]); return; }
    posService.searchCustomers(debouncedCustomer, customerBranchId)
      .then((r) => setCustomerResults(r.data))
      .catch(() => setCustomerResults([]));
  }, [debouncedCustomer, branchId, effectiveBranchId]);

  // ── Cart helpers ──
  const addToCart = useCallback(async (
    lookup: PosProductLookup,
    opts?: { unitChosen?: boolean },
  ): Promise<{ success: boolean; error?: string }> => {
    const storageKey = lastUnitStorageKey(lookup.productId, lookup.matchedVariantId ?? null);
    // A scanned barcode or a clicked unit button already says which unit is meant (bottle vs
    // carton), so it wins over the "last unit used" memory. A plain search click uses the memory.
    const preferredUnitId = opts?.unitChosen ? undefined : lastUnitByProductRef.current.get(storageKey);
    let item = lookupToCartItem(lookup, pricingType, preferredUnitId);
    lastUnitByProductRef.current.set(storageKey, item.unitId);

    if (batchTrackingEnabled) {
      item = await attachFifoBatch(item, {
        enabled: true,
        warehouseId,
        branchId: effectiveBranchId > 0 ? effectiveBranchId : branchId,
      });
    }

    // Medical: FIFO batch is picked on scan. Once that batch is fully in the cart, move on to the next
    // batch (new line) instead of piling more quantity onto a batch that does not have it.
    if (batchTrackingEnabled && item.hasBatch && (item.availableBatches?.length ?? 0) > 0) {
      const perUnit = item.conversionFactor > 0 ? item.conversionFactor : 1;
      const pick = item.availableBatches!.find((b) => {
        const inCart = cart.find((c) => c.cartKey === cartKey(item.productId, item.variantId, item.unitId, b.id));
        return ((inCart?.quantity ?? 0) + 1) * perUnit <= b.qty;
      });
      if (!pick) {
        return { success: false, error: `${item.productName}: no more stock in any batch.` };
      }
      if (pick.id !== item.productBatchId) item = applySelectedBatch(item, pick.id);
    }

    const idx = cart.findIndex((c) => c.cartKey === item.cartKey);

    if (idx >= 0) {
      setCart((prev) => {
        const i = prev.findIndex((c) => c.cartKey === item.cartKey);
        if (i < 0) return prev;
        const row = prev[i];
        const updated = [...prev];
        updated[i] = { ...row, quantity: row.quantity + 1, lineTotal: computeLineTotal({ ...row, quantity: row.quantity + 1 }) };
        return updated;
      });
      setBarcodeError('');
      setSearchError('');
      setError('');
      return { success: true };
    }

    const stockErr = stockFeatureEnabled
      ? checkStockForCartLine(
          cart,
          item.productId,
          item.variantId,
          item.variantName,
          item.productName,
          1,
          item.conversionFactor,
          item.stockBase,
          item.allowNegativeStock,
          item.baseUnitName,
        )
      : null;
    if (stockErr) {
      return { success: false, error: stockErr };
    }

    // Near-expiry is line-level only — do not sticky it on the global red banner.
    setCart((prev) => [...prev, item]);
    setBarcodeError('');
    setSearchError('');
    setError('');
    return { success: true };
  }, [pricingType, cart, stockFeatureEnabled, batchTrackingEnabled, warehouseId, effectiveBranchId, branchId]);

  const tryAddFromSearch = useCallback((
    lookup: PosProductLookup,
    closeSearch: () => void,
    opts?: { unitChosen?: boolean },
  ) => {
    void (async () => {
      const result = await addToCart(lookup, opts);
      if (!result.success) {
        setSearchError(result.error ?? 'Cannot add this product.');
        setError(''); // keep stock messages in searchError / amber cart banner only
        // Close the dropdown so the out-of-stock row does not cover the customer/discount/checkout area.
        setSearchResults([]);
        setExpandedGroups(new Set());
        searchRef.current?.focus();
        searchRef.current?.select();
        return;
      }
      setSearchError('');
      setError('');
      closeSearch();
    })();
  }, [addToCart]);

  const updateItemBatch = useCallback((key: string, batchId: number) => {
    setError('');
    setSearchError('');
    setCart((prev) =>
      prev.map((c) => (c.cartKey === key ? applySelectedBatch(c, batchId) : c))
    );
  }, []);

  const updateItemUnit = useCallback((key: string, unitId: number) => {
    setError('');
    setSearchError('');
    setBarcodeError('');
    setCart((prev) =>
      prev.map((c) => {
        if (c.cartKey !== key) return c;
        lastUnitByProductRef.current.set(lastUnitStorageKey(c.productId, c.variantId), unitId);
        return applyUnitToCartItem(c, unitId, pricingType);
      }),
    );
  }, [pricingType]);

  // Recalculate prices when retail/wholesale mode changes
  useEffect(() => {
    setCart((prev) => {
      if (prev.length === 0) return prev;
      return prev.map((c) => {
        if (c.isManualPriceOverride) {
          return { ...c, lineTotal: computeLineTotal(c) };
        }

        if (usesBatchSaleRatePricing(c) && c.productBatchId) {
          const batch = (c.availableBatches ?? []).find((b) => b.id === c.productBatchId);
          return applyBatchSaleRateToCartItem(c, batch?.saleRate ?? batch?.mrp ?? null);
        }

        const unit = c.availableUnits.find((u) => u.unitId === c.unitId);
        const variant =
          c.variantId != null
            ? c.availableVariants.find((v) => v.variantId === c.variantId) ?? null
            : null;
        const baseUnit = c.availableUnits.find((u) => u.isBaseUnit) ?? c.availableUnits[0];
        const unitPrice = resolveSaleUnitPrice(
          pricingType,
          unit,
          variant,
          baseUnit?.sellingPrice ?? c.unitPrice,
          baseUnit?.wholesalePrice ?? c.unitPrice,
        );
        const updated = { ...c, unitPrice, lineTotal: computeLineTotal({ ...c, unitPrice }) };
        return updated;
      });
    });
  }, [pricingType]);

  const updateQuantity = (key: string, qty: number) => {
    setError('');
    setSearchError('');
    if (qty <= 0) { removeFromCart(key); return; }
    setCart((prev) =>
      prev.map((c) => c.cartKey === key ? { ...c, quantity: qty, lineTotal: computeLineTotal({ ...c, quantity: qty }) } : c)
    );
  };

  const updateItemDiscount = (key: string, percent: number) => {
    setCart((prev) => prev.map((c) => c.cartKey === key ? { ...c, discountPercent: percent, discountAmount: 0, lineTotal: computeLineTotal({ ...c, discountPercent: percent, discountAmount: 0 }) } : c));
  };

  const updateItemPrice = (key: string, price: number) => {
    if (price < 0) return;
    setCart((prev) =>
      prev.map((c) => {
        if (c.cartKey !== key) return c;
        const updated = { ...c, unitPrice: price, isManualPriceOverride: true, lineTotal: 0 };
        updated.lineTotal = computeLineTotal(updated);
        return updated;
      }),
    );
  };

  const removeFromCart = (key: string) => {
    setError('');
    setSearchError('');
    setCart((prev) => prev.filter((c) => c.cartKey !== key));
  };

  const clearCart = () => {
    setCart([]);
    setDiscountInput('0');
    setDiscountMode('percent');
    setCustomer(walkInCustomer);
    setCustomerQuery('');
    setActiveTableOrderId(0);
    setLastKitchenOrderId(0);
    setError('');
    setSearchError('');
    setBarcodeError('');
    setInfo('');
    setTimeout(() => barcodeRef.current?.focus(), 50);
  };

  // ── Totals ──
  const subTotal = cart.reduce((s, c) => s + c.quantity * c.unitPrice, 0);
  const totalItemDiscount = cart.reduce((s, c) => {
    const d = c.discountAmount > 0 ? c.discountAmount : (c.quantity * c.unitPrice * c.discountPercent) / 100;
    return s + d;
  }, 0);
  const totalTax = cart.reduce((s, c) => {
    const net = c.quantity * c.unitPrice - (c.discountAmount > 0 ? c.discountAmount : (c.quantity * c.unitPrice * c.discountPercent) / 100);
    return s + (net * c.taxPercent) / 100;
  }, 0);
  const discountRaw = Math.max(0, parseFloat(discountInput) || 0);
  const billDiscount = discountMode === 'percent'
    ? (subTotal * Math.min(100, discountRaw)) / 100
    : Math.min(subTotal, discountRaw);
  const billDiscountPercent = subTotal > 0 ? (billDiscount / subTotal) * 100 : 0;

  const grandTotal = Math.max(0, subTotal - totalItemDiscount - billDiscount + totalTax);

  const cartStockError = useMemo(
    () => (stockFeatureEnabled ? validateCartStock(cart) : null),
    [cart, stockFeatureEnabled],
  );

  const openPayment = useCallback(() => {
    if (cart.length === 0 || !warehouseId) return;
    if (cartStockError) {
      // Live amber cartStockError banner already shows this — avoid sticky red duplicate.
      return;
    }
    if (enableWaiter && !waiterId) {
      setError('Select a waiter before checkout.');
      return;
    }
    setError('');
    setShowPayment(true);
  }, [cart.length, warehouseId, cartStockError, enableWaiter, waiterId]);

  // ── Keyboard shortcuts ──
  useEffect(() => {
    const handler = (e: KeyboardEvent) => {
      if (e.key === 'F2') { e.preventDefault(); barcodeRef.current?.focus(); barcodeRef.current?.select(); }
      if (e.key === 'F3') { e.preventDefault(); searchRef.current?.focus(); searchRef.current?.select(); }
      if (e.key === 'F4') { e.preventDefault(); openPayment(); }
    };
    window.addEventListener('keydown', handler);
    return () => window.removeEventListener('keydown', handler);
  }, [openPayment]);

  // ── Barcode scan ──
  // Scanners type very fast and press Enter after every code, so the input is never disabled: each code is cleared
  // at once and looked up through a queue (one at a time), always using the latest cart.
  const barcodeQueueRef = useRef<Promise<void>>(Promise.resolve());
  const barcodePendingRef = useRef(0);
  const addToCartRef = useRef(addToCart);
  addToCartRef.current = addToCart;

  const processBarcode = async (code: string) => {
    try {
      const res = await posService.getProductByBarcode(
        code,
        effectiveBranchId > 0 ? effectiveBranchId : branchId,
        warehouseId ?? undefined,
      );
      const result = await addToCartRef.current(res.data, { unitChosen: true });
      if (!result.success) {
        setBarcodeError(result.error ?? 'Cannot add this product.');
      } else {
        setBarcodeError('');
      }
    } catch (err) {
      const status = (err as { response?: { status?: number } })?.response?.status;
      setBarcodeError(`No product found for "${code}"`);
      setUnknownBarcode(status === 404 || status === undefined ? code : null);
    }
    // Let React apply the cart update so the next queued scan sees it.
    await new Promise<void>((resolve) => window.setTimeout(resolve, 80));
  };

  const handleBarcodeSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    const code = barcodeInput.trim();
    if (!code) return;
    if (!warehouseId) { setBarcodeError('Select a warehouse first.'); return; }
    setBarcodeInput('');
    setBarcodeError('');
    setUnknownBarcode(null);
    barcodePendingRef.current += 1;
    setBarcodeLoading(true);
    barcodeQueueRef.current = barcodeQueueRef.current
      .then(() => processBarcode(code))
      .finally(() => {
        barcodePendingRef.current = Math.max(0, barcodePendingRef.current - 1);
        if (barcodePendingRef.current === 0) setBarcodeLoading(false);
        barcodeRef.current?.focus();
      });
  };

  // ── Payment ──
  const handlePaymentConfirm = async (method: 'Cash' | 'Card' | 'Mixed' | 'Credit', paid: number, cash: number, card: number) => {
    if (!warehouseId || effectiveBranchId <= 0) return;

    const stockErr = stockFeatureEnabled ? validateCartStock(cart) : null;
    if (stockErr) {
      // Amber cartStockError banner is the source of truth; don't sticky into red error.
      setShowPayment(false);
      return;
    }

    const missingVariant = variantFeatureEnabled
      ? cart.find((c) => c.availableVariants.length > 0 && (c.variantId == null || c.variantId <= 0))
      : undefined;
    if (missingVariant) {
      setError(`"${missingVariant.productName}" requires a variant selection.`);
      setShowPayment(false);
      return;
    }

    setPaymentLoading(true);
    try {
      const isCreditSale = method === 'Credit';
      let tableOrderId: number | null = activeTableOrderId > 0 ? activeTableOrderId : null;
      if (
        isRestaurantMode &&
        enableTableManagement &&
        orderType === 'Dine-in' &&
        selectedTableId > 0 &&
        !tableOrderId
      ) {
        try {
          const order = await tableService.getOrder(selectedTableId, effectiveBranchId);
          tableOrderId = order.id;
        } catch {
          const order = await tableService.open(selectedTableId, undefined, effectiveBranchId);
          tableOrderId = order.id;
          await tableService.addItems(
            order.id,
            cart.map((c) => ({
              productId: c.productId,
              variantId: c.variantId,
              unitId: c.unitId,
              qty: c.quantity,
              unitPrice: c.unitPrice,
              discountAmount: c.discountAmount,
              taxPercent: c.taxPercent,
              itemNote: c.itemNote,
            })),
            effectiveBranchId
          );
        }
      }

      const res = await posService.createInvoice({
        customerId: customer?.id ?? null, warehouseId, pricingType,
        paymentMethod: isCreditSale ? 'Cash' : method,
        paidAmount: paid, cashAmount: cash, cardAmount: card,
        isCreditSale,
        discountAmount: billDiscount,
        notes: isRestaurantMode ? `Order Type: ${orderType}` : undefined,
        cashierName: user?.fullName ?? user?.username ?? undefined,
        waiterId: enableWaiter && waiterId > 0 ? waiterId : null,
        waiterName: enableWaiter && waiterName ? waiterName : null,
        businessId, branchId: effectiveBranchId,
        tableOrderId,
        kitchenOrderId: lastKitchenOrderId > 0 ? lastKitchenOrderId : null,
        items: cart.map((c) => ({ productId: c.productId, variantId: c.variantId, unitId: c.unitId, quantity: c.quantity, conversionFactor: c.conversionFactor, unitPrice: c.unitPrice, discountPercent: c.discountPercent, discountAmount: c.discountAmount, taxPercent: c.taxPercent, itemNote: c.itemNote ?? undefined, productBatchId: c.productBatchId ?? undefined }))
      });
      setCompletedInvoice(res.data);
      setShowPayment(false);
      clearCart();
      setSelectedTableId(0);
      void maybePrintKotForSale(res.data.id, effectiveBranchId, kotPrintEnabled);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to save invoice. Please try again.'));
      setShowPayment(false);
    } finally {
      setPaymentLoading(false);
    }
  };

  const handleSendToKitchen = async () => {
    if (!enableKitchenOrder || cart.length === 0 || effectiveBranchId <= 0) return;
    if (enableTableManagement && orderType === 'Dine-in' && !selectedTableId) {
      setError('Select a table for dine-in before sending to kitchen.');
      return;
    }
    setKitchenBusy(true);
    setError('');
    setInfo('');
    try {
      // Dine-in: addItems fires kitchen once — avoid duplicate KOT.
      if (enableTableManagement && orderType === 'Dine-in' && selectedTableId > 0) {
        let order;
        try {
          order = await tableService.getOrder(selectedTableId, effectiveBranchId);
        } catch {
          order = await tableService.open(selectedTableId, undefined, effectiveBranchId);
        }
        const updated = await tableService.addItems(
          order.id,
          cart.map((c) => ({
            productId: c.productId,
            variantId: c.variantId,
            unitId: c.unitId,
            qty: c.quantity,
            unitPrice: c.unitPrice,
            discountAmount: c.discountAmount,
            taxPercent: c.taxPercent,
            itemNote: c.itemNote,
          })),
          effectiveBranchId
        );
        setActiveTableOrderId(updated.id);
        if (updated.firedKitchenOrderId) {
          setLastKitchenOrderId(updated.firedKitchenOrderId);
          if (kotPrintEnabled) {
            await maybePrintKot(updated.firedKitchenOrderId, effectiveBranchId, true);
          }
          setInfo(`Sent to kitchen (#${updated.firedKitchenOrderId}).`);
        } else {
          setInfo('Items added to table. No kitchen items to fire.');
        }
        return;
      }

      const result = await fireKitchenFromCart({
        businessId,
        branchId: effectiveBranchId,
        tableOrderId: null,
        kotPrintEnabled,
        items: cart.map((c) => ({
          productId: c.productId,
          qty: c.quantity,
          notes: c.itemNote,
        })),
      });
      if (result.ok) {
        if (result.kitchenOrderId) setLastKitchenOrderId(result.kitchenOrderId);
        setInfo(result.message);
      } else setError(result.message);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to send to kitchen.'));
    } finally {
      setKitchenBusy(false);
    }
  };

  // ── Hold Bill ──
  const handleHoldBill = async () => {
    if (cart.length === 0 || !warehouseId || effectiveBranchId <= 0) return;
    if (stockFeatureEnabled) {
      const stockErr = validateCartStock(cart);
      if (stockErr) {
        // Amber cartStockError banner already visible — don't sticky red error.
        return;
      }
    }
    const note = window.prompt('Hold note (optional):') ?? undefined;
    try {
      await posService.holdBill({ heldNote: note, customerId: customer?.id ?? null, warehouseId, pricingType, discountAmount: billDiscount, businessId, branchId: effectiveBranchId, items: cart.map((c) => ({ productId: c.productId, variantId: c.variantId, unitId: c.unitId, quantity: c.quantity, conversionFactor: c.conversionFactor, unitPrice: c.unitPrice, discountPercent: c.discountPercent, discountAmount: c.discountAmount, taxPercent: c.taxPercent, itemNote: c.itemNote ?? undefined, productBatchId: c.productBatchId ?? undefined })) });
      clearCart();
    } catch { setError('Failed to hold bill.'); }
  };

  const handleResumeBill = (bill: SaleInvoiceDto) => {
    setCart(bill.items.map((i) => ({
      cartKey: cartKey(i.productId, i.variantId, i.unitId),
      productId: i.productId, productName: i.productName, productCode: i.productCode, barcode: '',
      variantId: i.variantId, variantName: i.variantName, variantSize: i.variantSize, variantColor: i.variantColor,
      unitId: i.unitId, unitName: i.unitName, conversionFactor: i.conversionFactor ?? 1, quantity: i.quantity, unitPrice: i.unitPrice,
      discountPercent: i.discountPercent, discountAmount: i.discountAmount, taxPercent: i.taxPercent,
      lineTotal: i.lineTotal, itemNote: i.itemNote, availableUnits: [], availableVariants: [],
      stockBase: 0, allowNegativeStock: true, baseUnitName: 'base unit',
    })));
    setWarehouseId(bill.warehouseId);
    setDiscountMode('amount');
    setDiscountInput(String(bill.discountAmount > 0 ? bill.discountAmount : 0));
    setShowHeld(false);
    barcodeRef.current?.focus();
  };

  const loadHeldBills = async () => {
    try { const r = await posService.getHeldBills(effectiveBranchId > 0 ? effectiveBranchId : branchId); setHeldBills(r.data); setShowHeld(true); }
    catch { setError('Failed to load held bills.'); }
  };

  const cancelHeldBill = async (id: number) => {
    try { await posService.cancelHeldBill(id, effectiveBranchId > 0 ? effectiveBranchId : branchId); setHeldBills((prev) => prev.filter((b) => b.id !== id)); }
    catch { setError('Failed to cancel bill.'); }
  };

  // ─── Render ───────────────────────────────────────────────────────────────

  return (
    <>
      {/* True fullscreen — h-screen, no Layout wrapper */}
      <div className="flex flex-col h-screen overflow-hidden bg-gray-50">

        {/* ══ Slim top bar ══ */}
        <div className="flex flex-wrap items-center justify-between gap-2 px-3 sm:px-4 py-2 bg-white border-b border-gray-200 flex-shrink-0">
          <div className="flex flex-wrap items-center gap-2 sm:gap-3 min-w-0">
            <Link to="/" className="flex items-center gap-1.5 text-gray-400 hover:text-gray-700 transition text-sm">
              ← Back
            </Link>
            <div className="w-px h-4 bg-gray-200" />
            <span className="font-bold text-gray-800">POS Billing</span>
            {cart.length > 0 && (
              <span className="px-2 py-0.5 bg-blue-100 text-blue-700 rounded-full text-xs font-semibold">
                {cart.length} item{cart.length !== 1 ? 's' : ''}
              </span>
            )}
            <span className={`px-2 py-0.5 rounded-full text-xs font-semibold ${pricingType === 'Retail' ? 'bg-green-100 text-green-700' : 'bg-purple-100 text-purple-700'}`}>
              {pricingType}
            </span>
            {isRestaurantMode && (
              <span className="px-2 py-0.5 rounded-full text-xs font-semibold bg-orange-100 text-orange-800">Restaurant</span>
            )}
            {posMode.isMedicalMode && (
              <span className="px-2 py-0.5 rounded-full text-xs font-semibold bg-teal-100 text-teal-800">Medical</span>
            )}
          </div>
          <div className="flex items-center gap-2">
            <span className="hidden md:flex items-center gap-1 text-xs text-gray-400 bg-gray-100 px-2 py-1 rounded">
              <kbd className="font-mono font-semibold">F2</kbd> Scan ·
              <kbd className="font-mono font-semibold">F3</kbd> Search ·
              <kbd className="font-mono font-semibold">F4</kbd> Pay
            </span>
            <button onClick={loadHeldBills} className="px-3 py-1.5 text-xs font-semibold text-amber-700 bg-amber-50 hover:bg-amber-100 border border-amber-200 rounded-lg transition">
              ⏸ Held Bills
            </button>
            {cart.length > 0 && (
              <button onClick={clearCart} className="px-3 py-1.5 text-xs font-semibold text-red-600 bg-red-50 hover:bg-red-100 border border-red-200 rounded-lg transition">
                ✕ Clear
              </button>
            )}
          </div>
        </div>

        {/* ══ Main split: LEFT 70% + RIGHT 30% ══ */}
        <div className="flex flex-1 flex-col overflow-y-auto lg:flex-row lg:overflow-hidden">

        {/* ══ LEFT: Cart (70% on desktop, stacked on tablet/mobile) ══ */}
        <div className="flex flex-col bg-white border-b border-gray-200 lg:border-b-0 lg:border-r w-full lg:w-[70%] lg:flex-none min-w-0 min-h-[45vh] lg:min-h-0">

          {/* Error / info banners */}
          {error && (
            <div className="mx-4 mt-3 px-4 py-2.5 bg-red-50 border border-red-200 text-red-700 rounded-lg text-sm flex items-start justify-between">
              <span className="whitespace-pre-line">{error}</span>
              <button title="Dismiss" aria-label="Dismiss" onClick={() => setError('')} className="text-red-400 hover:text-red-600 ml-3 text-lg leading-none shrink-0">×</button>
            </div>
          )}
          {info && (
            <div className="mx-4 mt-3 px-4 py-2.5 bg-emerald-50 border border-emerald-200 text-emerald-800 rounded-lg text-sm flex items-start justify-between">
              <span className="whitespace-pre-line">{info}</span>
              <button title="Dismiss" aria-label="Dismiss" onClick={() => setInfo('')} className="text-emerald-500 hover:text-emerald-700 ml-3 text-lg leading-none shrink-0">×</button>
            </div>
          )}

          {cartStockError && (
            <div className="mx-4 mt-3 px-4 py-2.5 bg-amber-50 border border-amber-200 text-amber-800 rounded-lg text-sm">
              <span className="whitespace-pre-line">{cartStockError}</span>
            </div>
          )}

          {/* Cart table */}
          <div className="flex-1 overflow-auto">
            {cart.length === 0 ? (
              <div className="flex flex-col items-center justify-center h-full text-gray-400">
                <div className="w-20 h-20 bg-gray-100 rounded-full flex items-center justify-center text-4xl mb-4">🛒</div>
                <p className="text-lg font-semibold text-gray-500">Cart is empty</p>
                <p className="text-sm mt-1">Scan a barcode or search for a product</p>
                <p className="text-xs mt-3 text-gray-300 bg-gray-100 px-3 py-1.5 rounded-full">Press F2 to focus barcode input</p>
              </div>
            ) : (
              <table className="w-full min-w-[640px] text-sm">
                <thead className="sticky top-0 z-10 bg-gray-50 border-b border-gray-200">
                  <tr className="text-xs font-semibold text-gray-500 uppercase tracking-wide">
                    <th className="text-left px-4 py-2.5 w-8">#</th>
                    <th className="text-left px-4 py-2.5">Product</th>
                    <th className="text-center px-4 py-2.5 w-36">Qty</th>
                    <th className="text-right px-4 py-2.5 w-28">Price</th>
                    <th className="text-right px-4 py-2.5 w-20">Disc</th>
                    <th className="text-right px-4 py-2.5 w-24">Total</th>
                    <th className="w-10" />
                  </tr>
                </thead>
                <tbody className="divide-y divide-gray-100">
                  {cart.map((item, idx) => (
                    <CartRow
                      key={item.cartKey}
                      item={item}
                      idx={idx}
                      batchTracking={batchTrackingEnabled}
                      showExpiry={enableExpiryTracking}
                      showMrp={enableMrp}
                      onUpdateQty={updateQuantity}
                      onUpdateUnit={updateItemUnit}
                      onUpdateDiscount={updateItemDiscount}
                      onUpdatePrice={updateItemPrice}
                      onUpdateBatch={updateItemBatch}
                      onRemove={removeFromCart}
                    />
                  ))}
                </tbody>
              </table>
            )}
          </div>

          {/* Footer totals */}
          <div className="border-t border-gray-200 bg-gray-50 px-3 sm:px-5 py-3">
            <div className="flex flex-wrap items-center justify-end gap-x-6 gap-y-1 text-sm">
              <span className="text-gray-500">Subtotal: <span className="font-semibold text-gray-800">{fmt(subTotal)}</span></span>
              {totalItemDiscount > 0 && <span className="text-red-500">Item Disc: <span className="font-semibold">−{fmt(totalItemDiscount)}</span></span>}
              {billDiscount > 0 && <span className="text-orange-500">Bill Disc<span className="ml-1 text-orange-400">({discountMode === 'percent' ? `${discountRaw}%` : `${billDiscountPercent.toFixed(1)}%`})</span>: <span className="font-semibold">−{fmt(billDiscount)}</span></span>}
              {totalTax > 0 && <span className="text-gray-500">Tax: <span className="font-semibold">+{fmt(totalTax)}</span></span>}
              <div className="flex items-center gap-2 ml-2 pl-4 border-l border-gray-300">
                <span className="text-gray-600 font-medium">Grand Total</span>
                <span className="text-2xl font-black text-blue-600 tabular-nums">{fmt(grandTotal)}</span>
              </div>
            </div>
          </div>
        </div>

        {/* ══ RIGHT: Controls (30%) — top-to-bottom, actions pinned at bottom ══ */}
        <div className="flex flex-col bg-white w-full lg:w-[30%] lg:flex-none lg:overflow-hidden min-w-0" style={{ alignItems: 'stretch' }}>

          {/* ── Barcode scanner ── */}
          <div className="px-4 pt-3 pb-2 border-b border-gray-100">
            <p className="text-[11px] font-semibold text-gray-400 uppercase tracking-wide mb-1">
              Barcode <span className="font-normal normal-case text-gray-300">[F2]</span>
            </p>
            <form onSubmit={handleBarcodeSubmit} className="flex gap-2 rounded-xl border border-blue-100 bg-blue-50/60 p-2">
              <div className="relative min-w-0 flex-1">
                <svg
                  className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-blue-500"
                  fill="none"
                  stroke="currentColor"
                  viewBox="0 0 24 24"
                >
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M4 6v12M8 6v12M12 6v12M16 6v12M20 6v12" />
                </svg>
                <input
                  ref={barcodeRef}
                  type="text"
                  value={barcodeInput}
                  onChange={(e) => setBarcodeInput(e.target.value)}
                  placeholder="Scan or type barcode…"
                  autoComplete="off"
                  className="w-full pl-9 pr-3 py-2 border border-gray-300 bg-white rounded-lg text-sm text-gray-800 placeholder-gray-400 focus:outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100 transition"
                />
              </div>
              <button
                type="submit"
                disabled={!barcodeInput.trim()}
                className="shrink-0 px-4 py-2 bg-blue-600 hover:bg-blue-700 disabled:opacity-40 text-white rounded-lg text-sm font-bold transition"
              >
                {barcodeLoading ? (
                  <span className="inline-block h-3.5 w-3.5 animate-spin rounded-full border-2 border-white/40 border-t-white align-middle" />
                ) : (
                  '→'
                )}
              </button>
            </form>
            {barcodeError && (
              <p className="mt-1 text-red-500 text-xs">⚠ {barcodeError}</p>
            )}
            {barcodeError && unknownBarcode && canManageProducts && (
              <button
                type="button"
                onClick={() => setLinkDialogOpen(true)}
                className="mt-1.5 w-full rounded-lg border border-blue-200 bg-blue-50 px-3 py-2 text-xs font-semibold text-blue-700 hover:bg-blue-100 transition"
              >
                Link to a product / create new
              </button>
            )}
            <BarcodeLinkDialog
              open={linkDialogOpen && unknownBarcode !== null}
              barcode={unknownBarcode ?? ''}
              branchId={effectiveBranchId > 0 ? effectiveBranchId : branchId}
              onClose={() => {
                setLinkDialogOpen(false);
                barcodeRef.current?.focus();
              }}
              onResolved={() => {
                const code = unknownBarcode;
                setLinkDialogOpen(false);
                setUnknownBarcode(null);
                setBarcodeError('');
                if (!code) return;
                // The barcode now exists: look it up again so the cart gets the exact unit/variant it was linked to.
                barcodeQueueRef.current = barcodeQueueRef.current.then(() => processBarcode(code));
              }}
            />
          </div>

          {/* ── Product search ── */}
          <div className="px-4 py-2 border-b border-gray-100 relative">
            <p className="text-[11px] font-semibold text-gray-400 uppercase tracking-wide mb-1">
              Search <span className="font-normal normal-case text-gray-300">[F3]</span>
            </p>
            <div className="relative">
              <input
                ref={searchRef}
                type="text"
                value={searchQuery}
                onChange={(e) => {
                  setSearchQuery(e.target.value);
                  setSearchError('');
                }}
                placeholder="Name / code / SKU…"
                autoComplete="off"
                className="w-full px-3 py-2 border border-gray-300 rounded-lg text-sm text-gray-800 placeholder-gray-400 focus:outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100 transition"
              />
              {searchLoading && (
                <span className="absolute right-3 top-1/2 -translate-y-1/2 text-gray-400 text-xs animate-pulse">…</span>
              )}
            </div>
            {searchError && (
              <div className="mt-1 flex items-start gap-2">
                <p className="flex-1 min-w-0 text-red-500 text-xs whitespace-pre-line break-words">⚠ {searchError}</p>
                <button title="Dismiss message"
                  type="button"
                  onClick={() => setSearchError('')}
                  aria-label="Dismiss message"
                  className="shrink-0 px-2 py-0.5 text-xs text-gray-400 hover:text-gray-600 rounded hover:bg-gray-100"
                >
                  ✕
                </button>
              </div>
            )}

            {/* ── Grouped search dropdown ── */}
            {searchResults.length > 0 && (
              <div className="absolute left-0 right-0 z-30 mt-1 bg-white border border-gray-200 rounded-xl shadow-xl overflow-hidden"
                   style={{ top: '100%', maxHeight: '60vh', overflowY: 'auto' }}>
                {searchResults.map((group) => {
                  const isExpanded = expandedGroups.has(group.productId);
                  const closeSearch = () => { setSearchQuery(''); setSearchResults([]); setExpandedGroups(new Set()); barcodeRef.current?.focus(); };

                  return (
                    <div key={group.productId} className="border-b border-gray-100 last:border-0">
                      {/* Product header row */}
                      <div
                        className={`flex items-center gap-2 px-3 py-2 cursor-pointer transition ${group.isVariantEnabled ? 'hover:bg-gray-50' : 'hover:bg-blue-50'}`}
                        onClick={() => {
                          if (group.isVariantEnabled) {
                            setExpandedGroups(prev => {
                              const next = new Set(prev);
                              next.has(group.productId) ? next.delete(group.productId) : next.add(group.productId);
                              return next;
                            });
                          } else {
                            tryAddFromSearch(groupRowToLookup(group, null, pricingType), closeSearch);
                          }
                        }}
                      >
                        <div className="flex-1 min-w-0">
                          <p className="text-sm font-semibold text-gray-800 truncate">{group.productName}</p>
                          <div className="flex items-center gap-2 mt-0.5">
                            {group.categoryName && <span className="text-[10px] text-gray-400">{group.categoryName}</span>}
                            {group.brandName    && <span className="text-[10px] text-gray-400">· {group.brandName}</span>}
                            <span className="text-[10px] text-gray-400">· {group.productCode}</span>
                          </div>
                        </div>
                        <div className="flex items-center gap-2 flex-shrink-0">
                          {!group.isVariantEnabled && (
                            <>
                              <span className="text-xs font-bold text-blue-600">
                                {fmt(pricingType === 'Wholesale' ? group.wholesalePrice : group.retailPrice)}
                              </span>
                              <StockBadge qty={group.stock} />
                            </>
                          )}
                          {group.isVariantEnabled && (
                            <div className="flex items-center gap-1">
                              <span className="text-[10px] text-gray-400">{group.variants.length} variants</span>
                              <span className="text-gray-400 text-xs">{isExpanded ? '▲' : '▼'}</span>
                            </div>
                          )}
                        </div>
                      </div>
                      {!group.isVariantEnabled && group.units.length > 1 && (
                        <div
                          className="flex flex-wrap gap-1 px-3 pb-2 -mt-1"
                          onClick={(e) => e.stopPropagation()}
                        >
                          {group.units.map((u) => (
                            <button
                              key={u.unitId}
                              type="button"
                              onClick={() => {
                                const lookup = groupRowToLookup(group, null, pricingType);
                                tryAddFromSearch(
                                  {
                                    ...lookup,
                                    matchedUnitId: u.unitId,
                                    matchedUnitName: u.unitName,
                                    matchedUnitConversionFactor: u.conversionFactor,
                                    retailPrice: u.sellingPrice,
                                    wholesalePrice: u.wholesalePrice,
                                  },
                                  closeSearch,
                                  { unitChosen: true },
                                );
                              }}
                              className="px-2 py-0.5 rounded-md text-[11px] font-semibold border border-gray-200 bg-white text-gray-600 hover:border-blue-400 hover:bg-blue-50 hover:text-blue-700 transition"
                            >
                              {u.unitName}
                            </button>
                          ))}
                        </div>
                      )}

                      {/* Variant rows — shown when expanded */}
                      {group.isVariantEnabled && isExpanded && (
                        <div className="bg-gray-50 border-t border-gray-100">
                          {group.variants.length === 0 ? (
                            <p className="px-6 py-2 text-xs text-gray-400 italic">No active variants</p>
                          ) : (
                            group.variants.map((v) => (
                              <button
                                key={v.variantId}
                                onClick={() => {
                                  tryAddFromSearch(groupRowToLookup(group, v, pricingType), closeSearch);
                                }}
                                className="w-full flex items-center gap-2 px-6 py-2 hover:bg-blue-50 transition text-left border-b border-gray-100 last:border-0"
                              >
                                <span className="text-xs text-gray-500 mr-1">└</span>
                                <div className="flex-1 min-w-0">
                                  <p className="text-sm font-medium text-gray-800 truncate">{v.variantName}</p>
                                  <div className="flex items-center gap-2 mt-0.5">
                                    {v.size  && <span className="text-[10px] text-gray-400">Size: {v.size}</span>}
                                    {v.color && <span className="text-[10px] text-gray-400">Color: {v.color}</span>}
                                    {v.sku   && <span className="text-[10px] text-gray-400">SKU: {v.sku}</span>}
                                  </div>
                                </div>
                                <div className="flex items-center gap-2 flex-shrink-0">
                                  <span className="text-xs font-bold text-blue-600">
                                    {fmt(pricingType === 'Wholesale' ? v.wholesalePrice : v.retailPrice)}
                                  </span>
                                  <StockBadge qty={v.stock} />
                                </div>
                              </button>
                            ))
                          )}
                        </div>
                      )}
                    </div>
                  );
                })}
              </div>
            )}
          </div>

          {/* ── Warehouse + Pricing (single row each) ── */}
          <div className="px-4 py-2 border-b border-gray-100 space-y-2">
            {stockFeatureEnabled && (
              <div className="flex items-center gap-2">
                <label className="text-[11px] font-semibold text-gray-400 uppercase tracking-wide w-20 flex-shrink-0">
                  Warehouse<span className="text-red-400">*</span>
                </label>
                <select
                  value={warehouseId}
                  onChange={(e) => setWarehouseId(Number(e.target.value))}
                  className="flex-1 px-2 py-1.5 border border-gray-300 rounded-lg text-sm text-gray-800 focus:outline-none focus:border-blue-500 transition bg-white"
                >
                  <option value={0}>Select…</option>
                  {warehouses.map((w) => <option key={w.id} value={w.id}>{w.name}</option>)}
                </select>
              </div>
            )}
            <div className="flex items-center gap-2">
              <label className="text-[11px] font-semibold text-gray-400 uppercase tracking-wide w-20 flex-shrink-0">Pricing</label>
              <div className="flex flex-1 gap-1">
                {(['Retail', 'Wholesale'] as const).map((pt) => (
                  <button key={pt} onClick={() => setPricingType(pt)}
                    className={`flex-1 py-1.5 rounded-lg text-xs font-semibold transition border ${pricingType === pt ? 'bg-blue-600 border-blue-600 text-white' : 'bg-white border-gray-200 text-gray-600 hover:border-blue-300'}`}>
                    {pt}
                  </button>
                ))}
              </div>
            </div>
          </div>

          {/* ── Customer ── */}
          <div className="px-4 py-2 border-b border-gray-100">
            <div className="flex items-center justify-between mb-1.5">
              <p className="text-[11px] font-semibold text-gray-400 uppercase tracking-wide">Customer</p>
              <button
                onClick={() => setShowQuickAdd(true)}
                className="text-[10px] font-semibold text-blue-600 hover:text-blue-800 bg-blue-50 hover:bg-blue-100 px-2 py-0.5 rounded-md transition"
              >
                + New
              </button>
            </div>

            {/* Selected customer card */}
            <div className="flex items-center gap-2 bg-blue-50 border border-blue-200 rounded-lg px-3 py-1.5 mb-1.5">
              <div className={`w-6 h-6 rounded-full flex items-center justify-center text-white text-xs font-bold flex-shrink-0 ${customer?.id === walkInCustomer?.id ? 'bg-gray-400' : 'bg-blue-600'}`}>
                {(customer?.name ?? 'W').charAt(0).toUpperCase()}
              </div>
              <div className="flex-1 min-w-0">
                <p className="text-sm font-semibold text-gray-800 truncate leading-tight">
                  {customer?.name ?? 'Walk-in Customer'}
                  {customer?.id === walkInCustomer?.id && (
                    <span className="ml-1.5 text-[10px] font-semibold text-gray-400">(default)</span>
                  )}
                </p>
                {customer?.phone && customer.phone !== '' && (
                  <p className="text-xs text-gray-400 leading-tight">{customer.phone}</p>
                )}
              </div>
              {customer && customer.id !== walkInCustomer?.id && (
                <button
                  onClick={() => { setCustomer(walkInCustomer); setCustomerQuery(''); }}
                  title="Reset to walk-in"
                  className="text-gray-300 hover:text-red-500 text-lg leading-none transition"
                >×</button>
              )}
            </div>

            {/* Search to change */}
            <div className="relative">
              <input
                type="text"
                value={customerQuery}
                onChange={(e) => setCustomerQuery(e.target.value)}
                placeholder="Search to change customer…"
                className="w-full px-3 py-1.5 border border-gray-200 rounded-lg text-xs text-gray-700 placeholder-gray-400 focus:outline-none focus:border-blue-400 transition"
              />
              {customerResults.length > 0 && (
                <div className="absolute left-0 right-0 top-full mt-1 border border-gray-200 rounded-xl overflow-hidden bg-white shadow-lg z-10 max-h-36 overflow-y-auto">
                  {customerResults.map((c) => (
                    <button key={c.id} onClick={() => { setCustomer(c); setCustomerQuery(''); setCustomerResults([]); }}
                      className="w-full text-left px-3 py-2 hover:bg-blue-50 transition border-b border-gray-100 last:border-0">
                      <p className="text-sm font-medium text-gray-800">{c.name}</p>
                      {c.phone && <p className="text-xs text-gray-400">{c.phone}</p>}
                    </button>
                  ))}
                </div>
              )}
            </div>
          </div>

          {/* ── Bill Discount — % and Amount toggle ── */}
          <div className="px-4 py-2 border-b border-gray-100">
            <div className="flex items-center justify-between mb-1.5">
              <p className="text-[11px] font-semibold text-gray-400 uppercase tracking-wide">Bill Discount</p>
              {/* Toggle: Percent / Amount */}
              <div className="flex border border-gray-200 rounded-lg overflow-hidden text-xs">
                <button
                  onClick={() => { setDiscountMode('percent'); setDiscountInput('0'); }}
                  className={`px-3 py-1 font-semibold transition ${discountMode === 'percent' ? 'bg-blue-600 text-white' : 'bg-white text-gray-500 hover:bg-gray-50'}`}
                >
                  %
                </button>
                <button
                  onClick={() => { setDiscountMode('amount'); setDiscountInput('0'); }}
                  className={`px-3 py-1 font-semibold transition border-l border-gray-200 ${discountMode === 'amount' ? 'bg-blue-600 text-white' : 'bg-white text-gray-500 hover:bg-gray-50'}`}
                >
                  Amt
                </button>
              </div>
            </div>

            {/* Quick preset % buttons */}
            <div className="flex gap-1 mb-1.5">
              {[0, 5, 10, 15, 20].map((d) => {
                const active = discountMode === 'percent' && parseFloat(discountInput) === d;
                return (
                  <button key={d}
                    onClick={() => { setDiscountMode('percent'); setDiscountInput(String(d)); }}
                    className={`flex-1 py-1 rounded-md text-xs font-semibold transition border ${active ? 'bg-blue-600 border-blue-600 text-white' : 'bg-white border-gray-200 text-gray-500 hover:border-blue-300 hover:text-blue-600'}`}>
                    {d === 0 ? '—' : `${d}%`}
                  </button>
                );
              })}
            </div>

            {/* Input field + derived value */}
            <div className="flex items-center gap-2">
              <div className="flex-1 relative">
                <input
                  type="number"
                  value={discountInput}
                  min={0}
                  max={discountMode === 'percent' ? 100 : undefined}
                  onChange={(e) => setDiscountInput(e.target.value)}
                  className="w-full px-3 py-2 pr-9 border border-gray-300 rounded-lg text-sm text-gray-800 focus:outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100 transition"
                />
                <span className="absolute right-3 top-1/2 -translate-y-1/2 text-xs font-semibold text-gray-400 pointer-events-none">
                  {discountMode === 'percent' ? '%' : 'Rs'}
                </span>
              </div>
              {/* Show derived value */}
              <div className="text-right w-20 flex-shrink-0">
                {billDiscount > 0 && discountMode === 'percent' && (
                  <p className="text-xs font-semibold text-orange-500 tabular-nums">−{fmt(billDiscount)}</p>
                )}
                {billDiscount > 0 && discountMode === 'amount' && subTotal > 0 && (
                  <p className="text-xs font-semibold text-orange-500 tabular-nums">{billDiscountPercent.toFixed(1)}%</p>
                )}
                {billDiscount <= 0 && <p className="text-xs text-gray-300">No disc.</p>}
              </div>
            </div>
          </div>

          {/* ── Summary totals ── */}
          <div className="px-4 py-2 border-b border-gray-100 space-y-1 text-sm">
            <div className="flex justify-between text-gray-500 text-xs">
              <span>Subtotal</span>
              <span className="tabular-nums">{fmt(subTotal)}</span>
            </div>
            {totalItemDiscount > 0 && (
              <div className="flex justify-between text-red-500 text-xs">
                <span>Item Discounts</span>
                <span className="tabular-nums">−{fmt(totalItemDiscount)}</span>
              </div>
            )}
            {billDiscount > 0 && (
              <div className="flex justify-between text-orange-500 text-xs">
                <span>Bill Discount {discountMode === 'percent' ? `(${discountRaw}%)` : `(${billDiscountPercent.toFixed(1)}%)`}</span>
                <span className="tabular-nums">−{fmt(billDiscount)}</span>
              </div>
            )}
            {totalTax > 0 && (
              <div className="flex justify-between text-gray-500 text-xs">
                <span>Tax</span>
                <span className="tabular-nums">+{fmt(totalTax)}</span>
              </div>
            )}
            <div className="flex justify-between items-center pt-1.5 border-t border-gray-200">
              <span className="font-bold text-gray-700 text-sm">Grand Total</span>
              <span className="text-xl font-black text-blue-600 tabular-nums">{fmt(grandTotal)}</span>
            </div>
          </div>

          {/* ── Restaurant controls (flag-gated) ── */}
          {isRestaurantMode && (
            <div className="px-4 py-2 border-t border-gray-100 space-y-2">
              <p className="text-[11px] font-semibold text-gray-400 uppercase tracking-wide">Order type</p>
              <div className="flex flex-wrap gap-1">
                {(enableTableManagement
                  ? (['Dine-in', 'Takeaway', 'Delivery'] as const)
                  : (['Takeaway', 'Delivery'] as const)
                ).map((t) => (
                  <button
                    key={t}
                    type="button"
                    onClick={() => setOrderType(t)}
                    className={`rounded-md px-2.5 py-1 text-xs font-semibold border transition ${
                      orderType === t
                        ? 'bg-orange-600 border-orange-600 text-white'
                        : 'bg-white border-gray-200 text-gray-600 hover:border-orange-300'
                    }`}
                  >
                    {t}
                  </button>
                ))}
              </div>
              {enableTableManagement && (
                <div className="space-y-1">
                  <div className="flex items-center justify-between">
                    <p className="text-[11px] font-semibold text-gray-400 uppercase tracking-wide">Table</p>
                    <Link to="/tables" className="text-[11px] text-blue-600 hover:underline">Floor</Link>
                  </div>
                  <select
                    value={selectedTableId || ''}
                    onChange={(e) => setSelectedTableId(Number(e.target.value) || 0)}
                    disabled={orderType !== 'Dine-in'}
                    className="w-full rounded-lg border border-gray-300 px-2 py-1.5 text-sm disabled:bg-gray-50 disabled:text-gray-400"
                  >
                    <option value="">Select table…</option>
                    {floorTables.map((t) => (
                      <option key={t.id} value={t.id}>
                        {t.name || `T-${t.tableNumber}`} · {t.status}
                      </option>
                    ))}
                  </select>
                </div>
              )}
              {enableWaiter && (
                <div className="space-y-1">
                  <p className="text-[11px] font-semibold text-gray-400 uppercase tracking-wide">Waiter</p>
                  <WaiterSelect
                    branchId={effectiveBranchId}
                    value={waiterId}
                    onChange={(id, name) => {
                      setWaiterId(id)
                      setWaiterName(name)
                    }}
                  />
                </div>
              )}
            </div>
          )}

          {/* ── Action buttons — pushed to the bottom ── */}
          <div className="mt-auto px-4 py-3 space-y-2 border-t border-gray-100">
            <button
              onClick={openPayment}
              disabled={cart.length === 0 || !warehouseId || !!cartStockError}
              title={cartStockError ?? undefined}
              className="w-full py-3.5 rounded-xl bg-blue-600 hover:bg-blue-700 active:bg-blue-800 disabled:opacity-40 disabled:cursor-not-allowed text-white font-bold text-base shadow-sm transition flex items-center justify-center gap-2"
            >
              💳 Checkout
              <kbd className="text-xs font-normal bg-blue-500 px-1.5 py-0.5 rounded opacity-80">[F4]</kbd>
            </button>
            {enableKitchenOrder && (
              <button
                type="button"
                onClick={() => void handleSendToKitchen()}
                disabled={cart.length === 0 || kitchenBusy || (orderType === 'Dine-in' && enableTableManagement && !selectedTableId)}
                className="w-full py-2.5 rounded-xl border border-orange-300 bg-orange-50 hover:bg-orange-100 disabled:opacity-40 text-orange-800 font-bold text-sm transition"
              >
                {kitchenBusy ? 'Sending…' : 'Send to Kitchen'}
              </button>
            )}
            <div className="flex gap-2">
              <button onClick={handleHoldBill} disabled={cart.length === 0 || !warehouseId || !!cartStockError}
                title={cartStockError ?? undefined}
                className="flex-1 py-2 rounded-lg border border-amber-200 bg-amber-50 hover:bg-amber-100 disabled:opacity-40 text-amber-700 font-semibold text-sm transition">
                ⏸ Hold Order
              </button>
              <button onClick={clearCart} disabled={cart.length === 0}
                className="flex-1 py-2 rounded-lg border border-red-200 bg-red-50 hover:bg-red-100 disabled:opacity-40 text-red-600 font-semibold text-sm transition">
                ✕ Cancel
              </button>
            </div>
          </div>
        </div>  {/* end right panel */}
        </div>  {/* end split row */}
      </div>    {/* end h-screen */}

      {/* ══ Modals ══ */}
      {showPayment && (
        <PaymentModal grandTotal={grandTotal} hasCustomer={!!customer?.id && customer.id !== walkInCustomer?.id} onClose={() => setShowPayment(false)} onConfirm={handlePaymentConfirm} loading={paymentLoading} />
      )}
      {showHeld && (
        <HeldBillsModal bills={heldBills} onResume={handleResumeBill} onCancel={cancelHeldBill} onClose={() => setShowHeld(false)} />
      )}
      {completedInvoice && (
        <ReceiptPrintModal
          invoice={completedInvoice}
          autoPrint
          onClose={() => setCompletedInvoice(null)}
          onNewSale={() => { setCompletedInvoice(null); barcodeRef.current?.focus(); }}
        />
      )}
      {showQuickAdd && (
        <QuickAddCustomerModal
          branchId={effectiveBranchId > 0 ? effectiveBranchId : branchId}
          onClose={() => setShowQuickAdd(false)}
          onCreated={(c) => {
            const pc: PosCustomer = { id: c.id, name: c.name, phone: c.phone ?? '', email: c.email ?? '' };
            setCustomer(pc);
            setShowQuickAdd(false);
            barcodeRef.current?.focus();
          }}
        />
      )}
    </>
  );
};

// ─── Stock Badge ──────────────────────────────────────────────────────────────

const StockBadge: React.FC<{ qty: number }> = ({ qty }) => {
  if (qty <= 0) return <span className="text-[10px] font-semibold px-1.5 py-0.5 rounded-full bg-red-100 text-red-600">Out</span>;
  if (qty <= 5) return <span className="text-[10px] font-semibold px-1.5 py-0.5 rounded-full bg-amber-100 text-amber-700">{qty}</span>;
  return <span className="text-[10px] font-semibold px-1.5 py-0.5 rounded-full bg-green-100 text-green-700">{qty}</span>;
};

// ─── Cart Row ─────────────────────────────────────────────────────────────────

interface CartRowProps {
  item: CartItem;
  idx: number;
  batchTracking?: boolean;
  showExpiry?: boolean;
  showMrp?: boolean;
  onUpdateQty: (key: string, qty: number) => void;
  onUpdateUnit: (key: string, unitId: number) => void;
  onUpdateDiscount: (key: string, percent: number) => void;
  onUpdatePrice: (key: string, price: number) => void;
  onUpdateBatch?: (key: string, batchId: number) => void;
  onRemove: (key: string) => void;
}

const CartRow: React.FC<CartRowProps> = React.memo(({ item, idx, batchTracking, showExpiry, showMrp, onUpdateQty, onUpdateUnit, onUpdateDiscount, onUpdatePrice, onUpdateBatch, onRemove }) => {
  const { unitFeatureEnabled, variantFeatureEnabled } = useProductFeatureSettings();
  const { fmt } = useBusinessCurrency();
  const [editingQty, setEditingQty] = useState(false);
  const [editingDisc, setEditingDisc] = useState(false);
  const [qtyInput, setQtyInput] = useState(String(item.quantity));
  const [discInput, setDiscInput] = useState(String(item.discountPercent));
  const qtyRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    if (!editingQty) setQtyInput(String(item.quantity));
  }, [item.quantity, editingQty]);

  const handleQtyClick = () => {
    setEditingQty(true);
    setQtyInput(String(item.quantity));
    setTimeout(() => { qtyRef.current?.focus(); qtyRef.current?.select(); }, 0);
  };

  const commitQty = () => {
    const v = parseFloat(qtyInput);
    if (!isNaN(v)) onUpdateQty(item.cartKey, v);
    setEditingQty(false);
  };

  const commitDisc = () => {
    const v = parseFloat(discInput);
    if (!isNaN(v) && v >= 0 && v <= 100) onUpdateDiscount(item.cartKey, v);
    setEditingDisc(false);
  };

  const variantLabel = item.variantName ?? [item.variantSize, item.variantColor].filter(Boolean).join(' / ');
  const showSingleUnit = item.availableUnits.length <= 1;

  return (
    <tr className="hover:bg-blue-50/40 transition group align-top">
      <td className="px-4 py-3 text-gray-400 text-xs">{idx + 1}</td>
      <td className="px-4 py-3 min-w-[180px]">
        <p className="font-semibold text-gray-800 text-sm leading-tight">{item.productName}</p>
        {variantLabel && variantFeatureEnabled && <p className="text-xs text-purple-600 mt-0.5">{variantLabel}</p>}
        {showSingleUnit && item.unitName && (
          <p className="text-xs text-gray-500 mt-0.5">{item.unitName}</p>
        )}
        {unitFeatureEnabled && (
          <UnitSelector
            units={item.availableUnits}
            selectedUnitId={item.unitId}
            onSelect={(unitId) => onUpdateUnit(item.cartKey, unitId)}
          />
        )}
        {batchTracking && item.hasBatch && (item.availableBatches?.length ?? 0) > 0 && (
          <div className="mt-1.5 space-y-1">
            <select
              value={item.productBatchId ?? ''}
              onChange={(e) => onUpdateBatch?.(item.cartKey, Number(e.target.value))}
              className="w-full max-w-[220px] rounded border border-slate-300 bg-white px-1.5 py-1 text-xs text-slate-700"
              title="Select batch (FIFO default)"
            >
              {(item.availableBatches ?? []).map((b) => {
                const showRate = usesBatchSaleRatePricing(item) && (b.saleRate ?? 0) > 0;
                const rateLabel = showRate
                  ? resolveBatchUnitPrice(b.saleRate, item.conversionFactor)
                  : null;
                return (
                  <option key={b.id} value={b.id}>
                    {b.batchNo}
                    {showExpiry && b.expiryDate ? ` · exp ${String(b.expiryDate).slice(0, 10)}` : ''}
                    {` · qty ${b.qty}`}
                    {rateLabel != null ? ` · rate ${rateLabel.toFixed(2)}` : ''}
                    {b.isNearExpiry ? ' · near expiry' : ''}
                  </option>
                );
              })}
            </select>
            <div className="flex flex-wrap gap-2 text-[10px] text-slate-500">
              {showExpiry && item.expiryDate && (
                <span>Exp {String(item.expiryDate).slice(0, 10)}</span>
              )}
              {showMrp && item.mrp != null && item.mrp > 0 && (
                <span>MRP {item.mrp.toFixed(2)}</span>
              )}
            </div>
            {item.batchWarning && (
              <p className="text-[10px] font-medium text-amber-700">{item.batchWarning}</p>
            )}
          </div>
        )}
      </td>

      <td className="px-4 py-3">
        <div className="flex items-center justify-center gap-1">
          <button title="Decrease quantity" aria-label="Decrease quantity"
            type="button"
            onClick={() => onUpdateQty(item.cartKey, item.quantity - 1)}
            className="w-7 h-7 flex items-center justify-center bg-gray-100 hover:bg-gray-200 text-gray-600 rounded-md text-sm font-bold transition"
          >
            −
          </button>
          {editingQty ? (
            <input
              ref={qtyRef}
              type="number"
              value={qtyInput}
              onChange={(e) => setQtyInput(e.target.value)}
              onBlur={commitQty}
              onKeyDown={(e) => {
                if (e.key === 'Enter') commitQty();
                if (e.key === 'Escape') setEditingQty(false);
              }}
              className="w-14 text-center border-2 border-blue-400 rounded-lg text-sm py-0.5 text-gray-800 focus:outline-none bg-white tabular-nums"
            />
          ) : (
            <span
              onClick={handleQtyClick}
              className="min-w-[2.5rem] text-center font-bold text-gray-700 text-sm cursor-pointer hover:bg-gray-100 rounded py-0.5 tabular-nums"
            >
              {item.quantity}
            </span>
          )}
          <button title="Increase quantity" aria-label="Increase quantity"
            type="button"
            onClick={() => onUpdateQty(item.cartKey, item.quantity + 1)}
            className="w-7 h-7 flex items-center justify-center bg-gray-100 hover:bg-gray-200 text-gray-600 rounded-md text-sm font-bold transition"
          >
            +
          </button>
        </div>
      </td>

      <td className="px-4 py-3 text-right">
        <input
          type="number"
          min={0}
          step="0.01"
          value={item.unitPrice}
          onChange={(e) => {
            const v = parseFloat(e.target.value);
            if (!isNaN(v) && v >= 0) onUpdatePrice(item.cartKey, v);
          }}
          className={`w-full max-w-[6.5rem] ml-auto text-right rounded-md border px-2 py-1.5 text-sm tabular-nums focus:outline-none focus:ring-2 focus:ring-blue-400 ${
            item.isManualPriceOverride
              ? 'border-amber-300 bg-amber-50 text-gray-900'
              : 'border-gray-200 bg-white text-gray-800'
          }`}
          title="Selling price (editable)"
        />
      </td>

      <td className="px-4 py-3 text-right">
        {editingDisc ? (
          <input
            type="number"
            value={discInput}
            onChange={(e) => setDiscInput(e.target.value)}
            onBlur={commitDisc}
            onKeyDown={(e) => {
              if (e.key === 'Enter') commitDisc();
              if (e.key === 'Escape') setEditingDisc(false);
            }}
            autoFocus
            className="w-14 text-right border-2 border-orange-400 rounded-lg text-sm py-0.5 px-1 text-gray-800 focus:outline-none bg-white ml-auto block"
          />
        ) : (
          <span
            onClick={() => { setEditingDisc(true); setDiscInput(String(item.discountPercent)); }}
            className={`cursor-pointer text-sm px-1.5 py-0.5 rounded hover:bg-gray-100 tabular-nums inline-block ${
              item.discountPercent > 0 ? 'text-orange-600 font-semibold' : 'text-gray-300 hover:text-gray-500'
            }`}
          >
            {item.discountPercent > 0 ? `${item.discountPercent}%` : '—'}
          </span>
        )}
      </td>

      <td className="px-4 py-3 text-right font-bold text-gray-800 text-sm tabular-nums">{fmt(item.lineTotal)}</td>

      <td className="px-2 py-3 text-right">
        <button title="Remove item" aria-label="Remove item"
          type="button"
          onClick={() => onRemove(item.cartKey)}
          className="opacity-0 group-hover:opacity-100 w-7 h-7 flex items-center justify-center text-red-400 hover:text-red-600 hover:bg-red-50 rounded-lg transition text-base"
        >
          ×
        </button>
      </td>
    </tr>
  );
});

CartRow.displayName = 'CartRow';

// ─── Quick Add Customer Modal ─────────────────────────────────────────────────

interface QuickAddCustomerModalProps {
  branchId: number;
  onClose: () => void;
  onCreated: (customer: CustomerDetail) => void;
}

const QuickAddCustomerModal: React.FC<QuickAddCustomerModalProps> = ({ branchId, onClose, onCreated }) => {
  const [name, setName] = useState('');
  const [phone, setPhone] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const nameRef = useRef<HTMLInputElement>(null);

  useEffect(() => { setTimeout(() => nameRef.current?.focus(), 100); }, []);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!name.trim()) { setError('Name is required.'); return; }
    setSaving(true);
    setError('');
    try {
      const res = await customerService.quickCreate({ name: name.trim(), phone: phone.trim() || undefined, branchId });
      onCreated(res.data);
    } catch (err: any) {
      setError(err.response?.data?.message ?? 'Failed to create customer.');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-[60] flex items-center justify-center bg-black/50 backdrop-blur-sm p-4">
      <div className="bg-white rounded-2xl shadow-2xl w-full max-w-sm">
        <div className="flex items-center justify-between px-5 py-4 border-b border-gray-100">
          <div>
            <h3 className="font-bold text-gray-800">New Customer</h3>
            <p className="text-xs text-gray-400">Quick add from POS</p>
          </div>
          <button title="Close" aria-label="Close" onClick={onClose} className="text-gray-400 hover:text-gray-600 text-2xl leading-none">×</button>
        </div>
        <form onSubmit={handleSubmit} className="px-5 py-4 space-y-4">
          {error && <p className="text-sm text-red-600 bg-red-50 border border-red-100 px-3 py-2 rounded-lg">{error}</p>}
          <div>
            <label className="block text-xs font-semibold text-gray-600 mb-1.5">Full Name <span className="text-red-400">*</span></label>
            <input ref={nameRef} type="text" value={name} onChange={e => setName(e.target.value)} required
              placeholder="Customer name"
              className="w-full px-3 py-2.5 border border-gray-300 rounded-lg text-sm focus:outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100" />
          </div>
          <div>
            <label className="block text-xs font-semibold text-gray-600 mb-1.5">Phone <span className="text-gray-400 font-normal">(optional)</span></label>
            <input type="tel" value={phone} onChange={e => setPhone(e.target.value)}
              placeholder="03001234567"
              className="w-full px-3 py-2.5 border border-gray-300 rounded-lg text-sm focus:outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100" />
          </div>
          <div className="flex gap-3 pt-1">
            <button type="button" onClick={onClose}
              className="flex-1 py-2.5 text-sm font-semibold text-gray-600 border border-gray-200 rounded-lg hover:bg-gray-50 transition">
              Cancel
            </button>
            <button type="submit" disabled={saving}
              className="flex-1 py-2.5 text-sm font-semibold text-white bg-blue-600 hover:bg-blue-700 disabled:opacity-50 rounded-lg transition shadow-sm">
              {saving ? 'Saving…' : 'Add & Select'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};

export default POSBillingPage;
