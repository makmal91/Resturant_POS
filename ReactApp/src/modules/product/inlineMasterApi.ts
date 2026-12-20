import apiClient from '../../services/api';
import type { SmartDropdownOption } from '../../components/forms/SmartDropdown';

const branchHeaders = (branchId: number) => ({
  headers: { 'X-Branch-Id': String(branchId) },
});

const pickIdName = (row: Record<string, unknown>, fallbackName?: string): SmartDropdownOption | null => {
  const id = Number(row.id ?? row.Id ?? 0);
  const name = String(row.name ?? row.Name ?? fallbackName ?? '').trim();
  if (id <= 0 || !name) return null;
  return { id, name };
};

export const inlineMasterApi = {
  createCategory: async (branchId: number, name: string): Promise<SmartDropdownOption> => {
    const res = await apiClient.post(
      '/categories',
      {
        name: name.trim(),
        code: '',
        description: '',
        displayOrder: 0,
        imageUrl: '',
        icon: '',
        color: '',
        status: true,
        categoryType: 'Sale',
        branchId,
      },
      branchHeaders(branchId)
    );
    const data = res.data as Record<string, unknown>;
    return pickIdName(data, name.trim()) ?? { id: Number(data.id ?? data.Id ?? 0), name: name.trim() };
  },

  createSubCategory: async (
    branchId: number,
    name: string,
    categoryId: number
  ): Promise<SmartDropdownOption> => {
    const res = await apiClient.post(
      '/subcategories',
      {
        name: name.trim(),
        code: '',
        description: '',
        displayOrder: 0,
        status: true,
        icon: '',
        categoryId,
        branchId,
      },
      branchHeaders(branchId)
    );
    const data = res.data as Record<string, unknown>;
    const picked = pickIdName(data, name.trim());
    if (picked) return picked;
    const id = Number(data.id ?? data.Id ?? 0);
    if (id <= 0) throw new Error('SubCategory was created but id was not returned.');
    return { id, name: name.trim() };
  },

  createBrand: async (branchId: number, name: string): Promise<SmartDropdownOption> => {
    const res = await apiClient.post(
      '/brands',
      {
        name: name.trim(),
        description: '',
        status: true,
        branchId,
      },
      branchHeaders(branchId)
    );
    const data = res.data as Record<string, unknown>;
    return pickIdName(data, name.trim()) ?? { id: Number(data.id ?? data.Id ?? 0), name: name.trim() };
  },

  createCompany: async (branchId: number, name: string): Promise<SmartDropdownOption> => {
    const res = await apiClient.post(
      '/medicine-companies',
      { name: name.trim(), isActive: true, branchId },
      branchHeaders(branchId)
    );
    const data = res.data as Record<string, unknown>;
    return pickIdName(data, name.trim()) ?? { id: Number(data.id ?? data.Id ?? 0), name: name.trim() };
  },

  /** Quick-add a Unit Master entry (name + default factor); returns it ready to select. */
  createUnit: async (
    branchId: number,
    name: string,
    defaultConversionFactor = 1
  ): Promise<SmartDropdownOption & { defaultConversionFactor: number }> => {
    const factor = defaultConversionFactor > 0 ? defaultConversionFactor : 1;
    const res = await apiClient.post(
      '/units',
      {
        name: name.trim(),
        code: '',
        defaultConversionFactor: factor,
        status: true,
        isActive: true,
        branchId,
      },
      branchHeaders(branchId)
    );
    const data = res.data as Record<string, unknown>;
    const picked = pickIdName(data, name.trim());
    if (!picked) throw new Error('Unit was created but its id was not returned.');
    return { ...picked, defaultConversionFactor: factor };
  },

  createGeneric: async (branchId: number, name: string): Promise<SmartDropdownOption> => {
    const res = await apiClient.post(
      '/medicine-generics',
      { name: name.trim(), description: '', isActive: true, branchId },
      branchHeaders(branchId)
    );
    const data = res.data as Record<string, unknown>;
    return pickIdName(data, name.trim()) ?? { id: Number(data.id ?? data.Id ?? 0), name: name.trim() };
  },
};
