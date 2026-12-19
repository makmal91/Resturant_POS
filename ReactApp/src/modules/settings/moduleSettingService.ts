import apiClient from '../../services/api';

export type ModuleSettingsMap = Record<string, string>;

export interface UpdateModuleSettingPayload {
  moduleKey: string;
  settingKey: string;
  value: string;
  branchId?: number | null;
}

const branchHeaders = (branchId?: number | null) =>
  branchId && branchId > 0 ? { headers: { 'X-Branch-Id': String(branchId) } } : {};

export const moduleSettingService = {
  getAll: async (moduleKey: string, branchId?: number | null): Promise<ModuleSettingsMap> => {
    const response = await apiClient.get<ModuleSettingsMap>(`/modulesettings/${encodeURIComponent(moduleKey)}`, {
      params: branchId && branchId > 0 ? { branchId } : undefined,
      ...branchHeaders(branchId),
    });
    return response.data ?? {};
  },

  update: async (payload: UpdateModuleSettingPayload): Promise<void> => {
    await apiClient.post(
      '/modulesettings/update',
      {
        moduleKey: payload.moduleKey,
        settingKey: payload.settingKey,
        value: payload.value,
        branchId: payload.branchId && payload.branchId > 0 ? payload.branchId : null,
      },
      branchHeaders(payload.branchId)
    );
  },
};

export const isSettingEnabled = (settings: ModuleSettingsMap, key: string): boolean =>
  String(settings[key] ?? '').trim().toLowerCase() === 'true';
