import { useModuleSettings } from './useModuleSettings';

export interface PosModuleMode {
  /** Neither restaurant nor medical — classic retail POS. */
  isRetailMode: boolean;
  isRestaurantMode: boolean;
  isMedicalMode: boolean;
  enableTableManagement: boolean;
  enableKitchenOrder: boolean;
  enableKotPrint: boolean;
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

  const isRestaurantMode = restaurant.getBool('IsRestaurantEnabled');
  const isMedicalMode = medical.getBool('IsMedicalEnabled');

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
    enableWaiter: isRestaurantMode && restaurant.getBool('EnableWaiter'),
    enableBatchTracking: isMedicalMode && medical.getBool('EnableBatchTracking'),
    enableExpiryTracking: isMedicalMode && medical.getBool('EnableExpiryTracking'),
    enableMrp: isMedicalMode && medical.getBool('EnableMRP'),
    loading: restaurant.loading || medical.loading,
  };
}
