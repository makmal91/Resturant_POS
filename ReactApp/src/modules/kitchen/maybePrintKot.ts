import { kitchenService } from './kitchenService';
import { printKitchenKot } from './printKitchenKot';

/** Prints KOT when kitchen ticket exists; silently skips if none / disabled. */
export async function maybePrintKotForSale(
  saleInvoiceId: number,
  branchId: number | undefined,
  kotPrintEnabled: boolean
): Promise<void> {
  if (!kotPrintEnabled || !saleInvoiceId) return;
  try {
    const kot = await kitchenService.getKotBySale(saleInvoiceId, branchId);
    printKitchenKot(kot);
  } catch {
    // No kitchen items for this sale — ignore.
  }
}

export async function maybePrintKot(
  kitchenOrderId: number | null | undefined,
  branchId: number | undefined,
  kotPrintEnabled: boolean
): Promise<void> {
  if (!kotPrintEnabled || !kitchenOrderId) return;
  try {
    const kot = await kitchenService.getKot(kitchenOrderId, branchId);
    printKitchenKot(kot);
  } catch {
    // Ignore print failures.
  }
}

export async function fireKitchenFromCart(args: {
  businessId: number;
  branchId: number;
  tableOrderId?: number | null;
  items: { productId: number; qty: number; notes?: string | null }[];
  kotPrintEnabled: boolean;
}): Promise<{ ok: boolean; message: string; kitchenOrderId?: number }> {
  const result = await kitchenService.fire({
    businessId: args.businessId,
    branchId: args.branchId,
    tableOrderId: args.tableOrderId,
    items: args.items,
  });

  if (!result.fired) {
    return { ok: false, message: result.message ?? 'No kitchen items to send.' };
  }

  if (args.kotPrintEnabled && result.kot) {
    printKitchenKot(result.kot);
  } else if (args.kotPrintEnabled && result.kitchenOrderId) {
    await maybePrintKot(result.kitchenOrderId, args.branchId, true);
  }

  return {
    ok: true,
    message: `Sent to kitchen (${result.ticketNo ?? result.kitchenOrderId}).`,
    kitchenOrderId: result.kitchenOrderId,
  };
}
