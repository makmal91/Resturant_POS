import apiClient from '../../services/api';
import {
  applyBatchSaleRateToCartItem,
  cartKey,
  type CartItem,
  type ProductBatchOption,
} from '../pos/posService';

export interface ProductBatch {
  id: number;
  productId: number;
  variantId?: number | null;
  warehouseId: number;
  batchNo: string;
  expiryDate?: string | null;
  purchaseRate: number;
  saleRate: number;
  qty: number;
  isExpired: boolean;
  isNearExpiry: boolean;
  warning?: string | null;
}

export const productBatchService = {
  list: async (params: {
    productId: number;
    variantId?: number | null;
    warehouseId?: number | null;
    branchId?: number;
    includeExpired?: boolean;
  }): Promise<ProductBatch[]> => {
    const res = await apiClient.get<ProductBatch[]>('/product-batches', {
      params: {
        productId: params.productId,
        variantId: params.variantId ?? undefined,
        warehouseId: params.warehouseId ?? undefined,
        branchId: params.branchId,
        includeExpired: params.includeExpired ?? false,
      },
    });
    return res.data ?? [];
  },
};

function toBatchOptions(batches: ProductBatch[]): ProductBatchOption[] {
  return batches.map((b) => ({
    id: b.id,
    batchNo: b.batchNo,
    expiryDate: b.expiryDate,
    qty: b.qty,
    isNearExpiry: b.isNearExpiry,
    warning: b.warning,
    saleRate: b.saleRate > 0 ? b.saleRate : null,
    mrp: b.saleRate > 0 ? b.saleRate : null,
  }));
}

/** Auto-picks FIFO batch for POS cart when batch tracking + product HasBatch. */
export async function attachFifoBatch(
  item: CartItem,
  opts: { enabled: boolean; warehouseId?: number; branchId?: number }
): Promise<CartItem> {
  if (!opts.enabled || !item.hasBatch || !opts.warehouseId || opts.warehouseId <= 0) return item;

  try {
    const batches = await productBatchService.list({
      productId: item.productId,
      variantId: item.variantId,
      warehouseId: opts.warehouseId,
      branchId: opts.branchId,
    });

    const options = toBatchOptions(batches);
    const fifo = options[0];
    if (!fifo) {
      return {
        ...item,
        availableBatches: [],
        productBatchId: null,
        batchNo: null,
        batchWarning: 'No batch stock',
        mrp: null,
      };
    }

    let next: CartItem = {
      ...item,
      productBatchId: fifo.id,
      batchNo: fifo.batchNo,
      expiryDate: fifo.expiryDate ?? null,
      batchWarning: fifo.warning ?? null,
      mrp: fifo.mrp ?? null,
      availableBatches: options,
      cartKey: cartKey(item.productId, item.variantId, item.unitId, fifo.id),
    };

    next = applyBatchSaleRateToCartItem(next, fifo.saleRate ?? null);
    return next;
  } catch {
    return item;
  }
}

export function applySelectedBatch(item: CartItem, batchId: number): CartItem {
  const batch = (item.availableBatches ?? []).find((b) => b.id === batchId);
  if (!batch) return item;

  let next: CartItem = {
    ...item,
    productBatchId: batch.id,
    batchNo: batch.batchNo,
    expiryDate: batch.expiryDate ?? null,
    batchWarning: batch.warning ?? null,
    mrp: batch.mrp ?? null,
    cartKey: cartKey(item.productId, item.variantId, item.unitId, batch.id),
  };

  next = applyBatchSaleRateToCartItem(next, batch.saleRate ?? null);
  return next;
}
