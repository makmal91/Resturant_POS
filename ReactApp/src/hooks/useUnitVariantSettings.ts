import { useMemo } from 'react';
import { FEATURE_KEYS } from '../types/featurePermissions';
import { useHasFeature } from './useFeature';
import { useModuleSettings } from './useModuleSettings';

/**
 * Product ModuleSettings (EnableMultiUnit / EnableVariants / EnableStockTracking)
 * AND role feature permissions.
 * Missing setting keys default to ON so existing installs stay unchanged until toggled off.
 */
export function useProductFeatureSettings(branchId?: number | null) {
  const roleUnit = useHasFeature(FEATURE_KEYS.UNIT);
  const roleVariant = useHasFeature(FEATURE_KEYS.VARIANT);
  const roleStock = useHasFeature(FEATURE_KEYS.STOCK);
  const resolvedBranch =
    branchId != null && branchId > 0 ? branchId : undefined;
  const { settings, getBool, loading } = useModuleSettings('product', resolvedBranch);

  return useMemo(() => {
    const settingsReady = Object.keys(settings).length > 0;
    const multiUnitConfigured =
      !settingsReady || !('EnableMultiUnit' in settings) || getBool('EnableMultiUnit');
    const variantsConfigured =
      !settingsReady || !('EnableVariants' in settings) || getBool('EnableVariants');
    const stockConfigured =
      !settingsReady || !('EnableStockTracking' in settings) || getBool('EnableStockTracking');

    return {
      unitFeatureEnabled: multiUnitConfigured && roleUnit,
      variantFeatureEnabled: variantsConfigured && roleVariant,
      stockFeatureEnabled: stockConfigured && roleStock,
      loading,
    };
  }, [settings, getBool, loading, roleUnit, roleVariant, roleStock]);
}

/** @deprecated Prefer useProductFeatureSettings — kept for existing imports. */
export function useUnitVariantSettings(branchId?: number | null) {
  const { unitFeatureEnabled, variantFeatureEnabled, loading } =
    useProductFeatureSettings(branchId);
  return { unitFeatureEnabled, variantFeatureEnabled, loading };
}

export function useStockTrackingSettings(branchId?: number | null) {
  const { stockFeatureEnabled, loading } = useProductFeatureSettings(branchId);
  return { stockFeatureEnabled, loading };
}
