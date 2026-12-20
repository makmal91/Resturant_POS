import { useCallback, useEffect, useState } from 'react';
import { getApiErrorMessage } from '../services/api';
import { setKotPrintConfig } from '../modules/kitchen/kotPrintConfig';
import { setTaxConfig } from '../modules/pos/taxConfig';
import {
  isSettingEnabled,
  moduleSettingService,
  type ModuleSettingsMap,
} from '../modules/settings/moduleSettingService';

export function useModuleSettings(moduleKey: string, branchId?: number | null) {
  const [settings, setSettings] = useState<ModuleSettingsMap>({});
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const reload = useCallback(async () => {
    if (!moduleKey) {
      setSettings({});
      setLoading(false);
      return;
    }

    setLoading(true);
    setError('');
    try {
      const data = await moduleSettingService.getAll(moduleKey, branchId);
      setSettings(data);
      if (moduleKey === 'restaurant') {
        setKotPrintConfig({ splitBySection: isSettingEnabled(data, 'KotSplitBySection') });
      }
      if (moduleKey === 'product') {
        setTaxConfig({
          enabled: isSettingEnabled(data, 'EnableTax'),
          inclusive: isSettingEnabled(data, 'EnableTax') && isSettingEnabled(data, 'TaxInclusive'),
        });
      }
    } catch (err) {
      setSettings({});
      setError(getApiErrorMessage(err, 'Failed to load module settings.'));
    } finally {
      setLoading(false);
    }
  }, [moduleKey, branchId]);

  useEffect(() => {
    void reload();
  }, [reload]);

  const getBool = useCallback(
    (settingKey: string) => isSettingEnabled(settings, settingKey),
    [settings]
  );

  return { settings, loading, error, reload, getBool };
}
