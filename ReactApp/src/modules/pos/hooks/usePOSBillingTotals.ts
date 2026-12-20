import { useMemo } from 'react';
import type { CartItem } from '../posService';
import { calcLineTax, getTaxConfig } from '../taxConfig';

export interface UsePOSBillingTotalsOptions {
  cart: CartItem[];
  discountMode: 'percent' | 'amount';
  discountInput: string;
}

export function usePOSBillingTotals({ cart, discountMode, discountInput }: UsePOSBillingTotalsOptions) {
  const inclusive = getTaxConfig().inclusive;
  return useMemo(() => {
    const subTotal = cart.reduce((s, c) => s + c.quantity * c.unitPrice, 0);
    const totalItemDiscount = cart.reduce((s, c) => {
      const d =
        c.discountAmount > 0
          ? c.discountAmount
          : (c.quantity * c.unitPrice * c.discountPercent) / 100;
      return s + d;
    }, 0);
    const totalTax = cart.reduce((s, c) => {
      const net =
        c.quantity * c.unitPrice -
        (c.discountAmount > 0
          ? c.discountAmount
          : (c.quantity * c.unitPrice * c.discountPercent) / 100);
      return s + calcLineTax(net, c.taxPercent, inclusive).tax;
    }, 0);
    const discountRaw = Math.max(0, parseFloat(discountInput) || 0);
    const billDiscount =
      discountMode === 'percent'
        ? (subTotal * Math.min(100, discountRaw)) / 100
        : Math.min(subTotal, discountRaw);
    const grandTotal = Math.max(0, subTotal - totalItemDiscount - billDiscount + (inclusive ? 0 : totalTax));

    return { subTotal, totalItemDiscount, totalTax, billDiscount, grandTotal };
  }, [cart, discountMode, discountInput, inclusive]);
}
