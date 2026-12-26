import React from 'react';
import type { CartItem } from '../../pos/posService';
import { resolveBatchUnitPrice, usesBatchSaleRatePricing } from '../../pos/posService';
import { POS_INTERACTION } from '../theme';

export interface OrderItemProps {
  item: CartItem;
  priceLabel: string;
  lineTotalLabel: string;
  selected: boolean;
  batchTracking?: boolean;
  showExpiry?: boolean;
  showMrp?: boolean;
  onSelect: () => void;
  onIncrease: () => void;
  onDecrease: () => void;
  onRemove: () => void;
  onUpdateBatch?: (batchId: number) => void;
}

const OrderItem: React.FC<OrderItemProps> = React.memo(
  ({
    item,
    priceLabel,
    lineTotalLabel,
    selected,
    batchTracking,
    showExpiry,
    showMrp,
    onSelect,
    onIncrease,
    onDecrease,
    onRemove,
    onUpdateBatch,
  }) => (
    <div
      role="button"
      tabIndex={0}
      onClick={onSelect}
      onKeyDown={(e) => {
        if (e.key === 'Enter' || e.key === ' ') onSelect();
      }}
      className={`rounded-lg border p-3 cursor-pointer ${POS_INTERACTION.card} ${
        selected
          ? 'border-[#0a3c6d] bg-[#0a3c6d]/5'
          : 'border-gray-200 bg-gray-50 hover:bg-gray-50/80'
      }`}
    >
      <div className="flex items-start justify-between gap-3 mb-3">
        <div className="min-w-0">
          <p className="font-bold text-gray-900 text-sm leading-snug line-clamp-2">{item.productName}</p>
          {item.variantName && <p className="text-xs text-gray-500 mt-0.5">{item.variantName}</p>}
          {batchTracking && (item.availableBatches?.length ?? 0) > 0 ? (
            <div className="mt-1 space-y-0.5" onClick={(e) => e.stopPropagation()}>
              <select
                value={item.productBatchId ?? ''}
                onChange={(e) => onUpdateBatch?.(Number(e.target.value))}
                className="w-full rounded border border-gray-300 bg-white px-1.5 py-1 text-[11px] text-gray-700"
              >
                {(item.availableBatches ?? []).map((b) => {
                  const showRate = usesBatchSaleRatePricing(item) && (b.saleRate ?? 0) > 0;
                  const rateLabel = showRate
                    ? resolveBatchUnitPrice(b.saleRate, item.conversionFactor)
                    : null;
                  return (
                    <option key={b.id} value={b.id}>
                      {b.batchNo}
                      {showExpiry && b.expiryDate ? ` · ${String(b.expiryDate).slice(0, 10)}` : ''}
                      {` · ${b.qty}`}
                      {rateLabel != null ? ` · rate ${rateLabel.toFixed(2)}` : ''}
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
          ) : (
            item.batchNo && (
              <p className={`text-[11px] mt-0.5 ${item.batchWarning ? 'text-amber-700 font-medium' : 'text-slate-500'}`}>
                Batch {item.batchNo}
                {showExpiry && item.expiryDate ? ` · ${String(item.expiryDate).slice(0, 10)}` : ''}
                {showMrp && item.mrp != null && item.mrp > 0 ? ` · MRP ${item.mrp.toFixed(2)}` : ''}
              </p>
            )
          )}
          <p className="text-xs text-gray-500 mt-1 tabular-nums">{priceLabel}</p>
        </div>
        <p className="font-semibold text-sm text-gray-900 tabular-nums shrink-0">{lineTotalLabel}</p>
      </div>

      <div className="flex items-center gap-2" onClick={(e) => e.stopPropagation()}>
        <button title="Decrease quantity"
          type="button"
          onClick={onDecrease}
          className={`min-w-[44px] min-h-[44px] rounded-lg border border-gray-200 bg-white text-gray-700 font-semibold text-lg ${POS_INTERACTION.button}`}
          aria-label="Decrease quantity"
        >
          −
        </button>
        <span className="min-w-[44px] text-center font-bold text-gray-900 tabular-nums">
          {item.quantity}
        </span>
        <button title="Increase quantity"
          type="button"
          onClick={onIncrease}
          className={`min-w-[44px] min-h-[44px] rounded-lg border border-gray-200 bg-white text-gray-700 font-semibold text-lg ${POS_INTERACTION.button}`}
          aria-label="Increase quantity"
        >
          +
        </button>
        <button title="Remove item"
          type="button"
          onClick={onRemove}
          className={`ml-auto min-w-[44px] min-h-[44px] rounded-lg border border-red-200 bg-white text-red-600 text-sm font-medium ${POS_INTERACTION.button}`}
          aria-label="Remove item"
        >
          ✕
        </button>
      </div>
    </div>
  ),
);

OrderItem.displayName = 'OrderItem';

export default OrderItem;
