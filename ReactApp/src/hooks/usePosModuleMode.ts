import { useModuleSettings } from './useModuleSettings';

export interface PosModuleMode {
  /** Neither restaurant nor medical — classic retail POS. */
  isRetailMode: boolean;
  isRestaurantMode: boolean;
  isMedicalMode: boolean;
  enableTableManagement: boolean;
  enableKitchenOrder: boolean;
  enableKotPrint: boolean;
  /** KOT print settings (all require KOT print to be enabled). */
  kotPrintOnSend: boolean;
  kotPrintOnPay: boolean;
  /** Auto-send unsent kitchen items of takeaway/delivery orders when Pay is pressed. */
  kotAutoSendOnPay: boolean;
  autoPrintReceipt: boolean;
  enableWaiter: boolean;
  enableBatchTracking: boolean;
  enableExpiryTracking: boolean;
  enableMrp: boolean;
  loading: boolean;
}

/** Resolves POS UI mode from DB module settings (feature flags). */
export function usePosModuleMode(branchId?: number | null): PosModuleMode {
  const restaurant = useModuleSettings('restaurant', branchId);
  const medical = useModuleSettings('medical', branchId);
  // Loading the product settings also syncs the tax config (EnableTax / TaxInclusive) used by the cart maths.
  useModuleSettings('product', branchId);

  const isRestaurantMode = restaurant.getBool('IsRestaurantEnabled');
  const isMedicalMode = medical.getBool('IsMedicalEnabled');
  const kitchenOn = isRestaurantMode && restaurant.getBool('EnableKitchenOrder');
  const kotPrintOn = kitchenOn && restaurant.getBool('EnableKotPrint');

  return {
    isRetailMode: !isRestaurantMode && !isMedicalMode,
    isRestaurantMode,
    isMedicalMode,
    enableTableManagement: isRestaurantMode && restaurant.getBool('EnableTableManagement'),
    enableKitchenOrder: isRestaurantMode && restaurant.getBool('EnableKitchenOrder'),
    enableKotPrint:
      isRestaurantMode &&
      restaurant.getBool('EnableKitchenOrder') &&
      restaurant.getBool('EnableKotPrint'),
    kotPrintOnSend: kotPrintOn && restaurant.getBool('KotPrintOnSend'),
    kotPrintOnPay: kotPrintOn && restaurant.getBool('KotPrintOnPay'),
    kotAutoSendOnPay: kitchenOn && restaurant.getBool('KotAutoSendOnPay'),
    // Receipts auto-print in restaurant mode unless switched off; other modes are unaffected.
    autoPrintReceipt: !isRestaurantMode || restaurant.getBool('AutoPrintReceipt'),
    enableWaiter: isRestaurantMode && restaurant.getBool('EnableWaiter'),
    enableBatchTracking: isMedicalMode && medical.getBool('EnableBatchTracking'),
    enableExpiryTracking: isMedicalMode && medical.getBool('EnableExpiryTracking'),
    enableMrp: isMedicalMode && medical.getBool('EnableMRP'),
    loading: restaurant.loading || medical.loading,
  };
}
