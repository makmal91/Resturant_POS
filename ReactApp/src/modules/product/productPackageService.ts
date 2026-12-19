import apiClient from '../../services/api';

export interface PackageListItem {
  id: number;
  name: string;
  code: string;
  categoryName: string;
  sellingPrice: number;
  isActive: boolean;
  itemCount: number;
}

export interface PackageItemDto {
  id?: number;
  componentProductId: number;
  componentName?: string;
  componentCode?: string;
  /** Always in the component's base unit. */
  quantity: number;
  baseUnitName?: string;
  componentTracksStock?: boolean;
}

export interface PackageDto {
  id: number;
  name: string;
  code: string;
  description: string;
  categoryId: number;
  categoryName: string;
  sellingPrice: number;
  costPrice: number;
  isActive: boolean;
  branchId: number;
  items: PackageItemDto[];
}

export interface PackageComponentUnit {
  id: number;
  unitName: string;
  conversionFactor: number;
  isBaseUnit: boolean;
}

export interface PackageComponentOption {
  id: number;
  productName: string;
  productCode: string;
  baseUnitName: string;
  sellingPrice: number;
  /** Cost per base unit. */
  costPrice: number;
  units: PackageComponentUnit[];
}

export interface SavePackagePayload {
  name: string;
  code?: string;
  description?: string;
  categoryId: number;
  sellingPrice: number;
  isActive: boolean;
  businessId: number;
  branchId: number;
  items: { componentProductId: number; quantity: number; unitId?: number | null }[];
}

export interface PackageListParams {
  page: number;
  pageSize: number;
  search?: string;
  sortBy?: string;
  sortDirection?: 'asc' | 'desc';
}

const bh = (branchId: number) => ({ headers: { 'X-Branch-Id': String(branchId) } });

export const productPackageService = {
  list: async (branchId: number, params: PackageListParams) => {
    const res = await apiClient.get<Record<string, unknown>>('/product-packages', {
      params: { ...params, branchId },
      ...bh(branchId),
    });
    const d = res.data ?? {};
    return {
      items: (Array.isArray(d.packages) ? d.packages : []) as PackageListItem[],
      totalRecords: Number(d.totalRecords ?? 0),
      totalPages: Number(d.totalPages ?? 0),
      currentPage: Number(d.currentPage ?? 1),
    };
  },

  getComponents: async (branchId: number): Promise<PackageComponentOption[]> => {
    const res = await apiClient.get<PackageComponentOption[]>('/product-packages/components', {
      params: { branchId },
      ...bh(branchId),
    });
    return Array.isArray(res.data) ? res.data : [];
  },

  getById: async (id: number, branchId: number): Promise<PackageDto | null> => {
    try {
      const res = await apiClient.get<PackageDto>(`/product-packages/${id}`, {
        params: { branchId },
        ...bh(branchId),
      });
      return res.data;
    } catch {
      return null;
    }
  },

  create: async (payload: SavePackagePayload, branchId: number) => {
    const res = await apiClient.post<PackageDto>('/product-packages', payload, bh(branchId));
    return res.data;
  },

  update: async (id: number, payload: SavePackagePayload, branchId: number) => {
    const res = await apiClient.put<PackageDto>(`/product-packages/${id}`, payload, bh(branchId));
    return res.data;
  },

  remove: async (id: number, branchId: number) => {
    await apiClient.delete(`/product-packages/${id}`, { params: { branchId }, ...bh(branchId) });
  },
};
