import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { useBranchStore } from '../../stores/useBranchStore';
import { useIsMasterUser } from '../../hooks/usePermission';
import { getApiErrorMessage } from '../../services/api';
import {
  isSettingEnabled,
  moduleSettingService,
  type ModuleSettingsMap,
} from './moduleSettingService';
import AiSettingsTab from '../ai/AiSettingsTab';

type ModuleTab = 'restaurant' | 'medical' | 'recipe' | 'product' | 'ai';

interface SettingToggleDef {
  key: string;
  label: string;
}

const RESTAURANT_TOGGLES: SettingToggleDef[] = [
  { key: 'IsRestaurantEnabled', label: 'Enable Restaurant Module' },
  { key: 'EnableTableManagement', label: 'Enable Table Management' },
  { key: 'EnableKitchenOrder', label: 'Enable Kitchen Flow (Send to Kitchen)' },
  { key: 'EnableWaiter', label: 'Enable Waiter' },
  { key: 'EnableSplitBill', label: 'Enable Split Bill' },
  { key: 'EnableKotPrint', label: 'Enable KOT Print' },
  { key: 'KotPrintOnSend', label: 'Print KOT when Send to Kitchen is pressed' },
  { key: 'KotAutoSendOnPay', label: 'Send unsent items to kitchen automatically on Pay (Takeaway, Delivery, Dine-in)' },
  { key: 'KotSplitBySection', label: 'Print a separate KOT slip for each kitchen section (Grill / Hot / Bar)' },
  { key: 'KotPrintOnPay', label: 'Print KOT on Pay (if not printed already)' },
  { key: 'AutoPrintReceipt', label: 'Print receipt automatically after Pay' },
  { key: 'CounterOrderStaysInKitchen', label: 'Takeaway/Delivery: keep paid order on kitchen screen until kitchen marks it Ready' },
];

const MEDICAL_TOGGLES: SettingToggleDef[] = [
  { key: 'IsMedicalEnabled', label: 'Enable Medical Module' },
  { key: 'EnableBatchTracking', label: 'Enable Batch Tracking' },
  { key: 'EnableExpiryTracking', label: 'Enable Expiry Tracking' },
  { key: 'EnableMRP', label: 'Enable MRP' },
  { key: 'EnableCompany', label: 'Enable Company' },
  { key: 'EnableGeneric', label: 'Enable Generic' },
  { key: 'EnableBrand', label: 'Enable Brand' },
  { key: 'EnableRackLocation', label: 'Rack Location' },
  { key: 'EnableOpeningStockOnProductCreate', label: 'Opening Stock on Product Create' },
];

const RECIPE_TOGGLES: SettingToggleDef[] = [
  { key: 'EnableRecipeManagement', label: 'Enable Recipe' },
  { key: 'AllowSaleWithoutRecipe', label: 'Allow Sale Without Recipe (fallback to normal stock)' },
  { key: 'AllowNegativeStock', label: 'Allow Negative Raw Material Stock on Recipe Sale' },
];

const PRODUCT_TOGGLES: SettingToggleDef[] = [
  { key: 'EnableMultiUnit', label: 'Enable Multi Unit' },
  { key: 'EnableVariants', label: 'Enable Variants' },
  { key: 'EnableStockTracking', label: 'Enable Stock Tracking' },
  { key: 'EnablePackages', label: 'Enable Packages / Deals' },
  { key: 'EnablePacking', label: 'Enable Packing (raw materials to packed stock)' },
  { key: 'EnableTax', label: 'Enable Tax (item-wise, from the product\'s Tax Rate)' },
  { key: 'TaxInclusive', label: 'Prices include tax (tax is extracted from the price instead of added on top)' },
];

const ModuleSettingsPage: React.FC = () => {
  const selectedBranchId = useBranchStore((state) => state.selectedBranchId);
  const branchId =
    selectedBranchId !== null && selectedBranchId > 0 ? selectedBranchId : undefined;
  const canEdit = useIsMasterUser();

  const [activeTab, setActiveTab] = useState<ModuleTab>('restaurant');
  const [settings, setSettings] = useState<ModuleSettingsMap>({});
  const [loading, setLoading] = useState(true);
  const [savingKey, setSavingKey] = useState<string | null>(null);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const toggles = useMemo(() => {
    if (activeTab === 'restaurant') return RESTAURANT_TOGGLES;
    if (activeTab === 'medical') return MEDICAL_TOGGLES;
    if (activeTab === 'product') return PRODUCT_TOGGLES;
    return RECIPE_TOGGLES;
  }, [activeTab]);

  // The AI tab has its own API, data and save button.
  const isAiTab = activeTab === 'ai';

  const loadSettings = useCallback(async () => {
    if (activeTab === 'ai') return;
    setLoading(true);
    setError('');
    try {
      const data = await moduleSettingService.getAll(activeTab, branchId);
      setSettings(data);
    } catch (err) {
      setSettings({});
      setError(getApiErrorMessage(err, 'Failed to load module settings.'));
    } finally {
      setLoading(false);
    }
  }, [activeTab, branchId]);

  useEffect(() => {
    void loadSettings();
  }, [loadSettings]);

  useEffect(() => {
    if (!success) return;
    const timer = window.setTimeout(() => setSuccess(''), 4000);
    return () => window.clearTimeout(timer);
  }, [success]);

  const handleToggle = async (settingKey: string, enabled: boolean) => {
    if (!canEdit || savingKey) return;

    const previous = settings[settingKey];
    const nextValue = enabled ? 'true' : 'false';
    setSettings((prev) => ({ ...prev, [settingKey]: nextValue }));
    setSavingKey(settingKey);
    setError('');
    setSuccess('');

    try {
      await moduleSettingService.update({
        moduleKey: activeTab,
        settingKey,
        value: nextValue,
        branchId,
      });
      setSuccess('Setting updated successfully.');
    } catch (err) {
      setSettings((prev) => ({ ...prev, [settingKey]: previous ?? 'false' }));
      setError(getApiErrorMessage(err, 'Failed to update setting.'));
    } finally {
      setSavingKey(null);
    }
  };

  return (
    <div className="p-0 sm:p-2 lg:p-6">
      <div className="mb-6">
        <h1 className="text-2xl font-bold text-gray-900">Module Settings</h1>
        <p className="mt-1 text-sm text-gray-600">
          {isAiTab
            ? 'AI Assistant settings are shared by all branches.'
            : `Configure feature toggles per module${branchId ? ' for the selected branch' : ' (global defaults)'}.`}
        </p>
      </div>

      <div className="mb-6 flex w-fit max-w-full flex-wrap overflow-hidden rounded-lg border border-gray-300 bg-white">
        {([
          { id: 'restaurant' as const, label: 'Restaurant' },
          { id: 'medical' as const, label: 'Medical' },
          { id: 'product' as const, label: 'Product' },
          { id: 'recipe' as const, label: 'Recipe' },
          // Only System Admin may see or change AI settings (the API enforces this too).
          ...(canEdit ? [{ id: 'ai' as const, label: 'AI Assistant' }] : []),
        ]).map((tab) => (
          <button
            key={tab.id}
            type="button"
            onClick={() => setActiveTab(tab.id)}
            className={`min-h-[40px] shrink-0 whitespace-nowrap px-3 text-sm font-medium transition sm:px-4 ${
              activeTab === tab.id
                ? 'bg-blue-600 text-white'
                : 'bg-white text-gray-700 hover:bg-gray-50'
            }`}
          >
            {tab.label}
          </button>
        ))}
      </div>

      {isAiTab && canEdit && <AiSettingsTab />}

      {!isAiTab && success && (
        <div className="mb-4 rounded-lg border border-green-200 bg-green-50 px-4 py-3 text-sm text-green-800">
          {success}
        </div>
      )}
      {!isAiTab && error && (
        <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-800">
          {error}
        </div>
      )}

      {!canEdit && (
        <div className="mb-4 rounded-lg border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-800">
          Only System Admin can change module settings. You have read-only access.
        </div>
      )}

      <div className={`rounded-xl border border-gray-200 bg-white p-5 shadow-sm ${isAiTab ? 'hidden' : ''}`}>
        {loading ? (
          <p className="text-sm text-gray-500">Loading settings...</p>
        ) : (
          <ul className="divide-y divide-gray-100">
            {toggles.map((toggle) => {
              const enabled = isSettingEnabled(settings, toggle.key);
              const busy = savingKey === toggle.key;
              return (
                <li key={toggle.key} className="flex items-center justify-between gap-4 py-3">
                  <div>
                    <p className="text-sm font-medium text-gray-900">{toggle.label}</p>
                    <p className="text-xs text-gray-500">{toggle.key}</p>
                  </div>
                  <label className={`relative inline-flex items-center ${canEdit ? 'cursor-pointer' : 'cursor-not-allowed opacity-70'}`}>
                    <input
                      type="checkbox"
                      className="sr-only peer"
                      checked={enabled}
                      disabled={!canEdit || busy}
                      onChange={(e) => void handleToggle(toggle.key, e.target.checked)}
                    />
                    <div className="w-11 h-6 bg-gray-200 rounded-full peer peer-focus:outline-none peer-focus:ring-2 peer-focus:ring-blue-300 peer-checked:bg-blue-600 after:content-[''] after:absolute after:top-[2px] after:left-[2px] after:bg-white after:border-gray-300 after:border after:rounded-full after:h-5 after:w-5 after:transition-all peer-checked:after:translate-x-full peer-checked:after:border-white" />
                  </label>
                </li>
              );
            })}
          </ul>
        )}
      </div>
    </div>
  );
};

export default ModuleSettingsPage;
