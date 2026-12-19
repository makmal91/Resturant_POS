import apiClient from '../../services/api';

export interface PackingMaterial {
  productId: number;
  productName: string;
  baseUnitName: string;
  quantityPerPack: number;
  totalQuantity: number;
  unitCost: number;
  totalCost: number;
}

export interface PackingListItem {
  id: number;
  packingNo: string;
  productId: number;
  productName: string;
  warehouseId: number;
  warehouseName: string;
  quantity: number;
  baseUnitName: string;
  unitCost: number;
  totalCost: number;
  packingDate: string;
  isCancelled: boolean;
}

export interface PackingDto extends PackingListItem {
  remarks?: string | null;
  materials: PackingMaterial[];
}

export interface PackableProduct {
  id: number;
  productName: string;
  productCode: string;
  baseUnitName: string;
  materials: PackingMaterial[];
}

export interface PackingMaterialUnit {
  id: number;
  unitName: string;
  conversionFactor: number;
  isBaseUnit: boolean;
}

export interface PackingMaterialOption {
  id: number;
  productName: string;
  productCode: string;
  baseUnitName: string;
  /** Cost per base unit. */
  costPrice: number;
  units: PackingMaterialUnit[];
}

export interface SavePackingPayload {
  /** Quantity for ONE pack in the chosen unit; empty = use the product's recipe. */
  materials: { productId: number; quantity: number; unitId: number | null }[];
  businessId: number;
  branchId: number;
  productId: number;
  warehouseId: number;
  quantity: number;
  packingDate: string;
  remarks?: string;
}

export interface PackingListParams {
  page: number;
  pageSize: number;
  search?: string;
  sortBy?: string;
  sortDirection?: 'asc' | 'desc';
}

const bh = (branchId: number) => ({ headers: { 'X-Branch-Id': String(branchId) } });

export const productPackingService = {
  list: async (branchId: number, params: PackingListParams) => {
    const res = await apiClient.get<Record<string, unknown>>('/packing', {
      params: { ...params, branchId },
      ...bh(branchId),
    });
    const d = res.data ?? {};
    return {
      items: (Array.isArray(d.packings) ? d.packings : []) as PackingListItem[],
      totalRecords: Number(d.totalRecords ?? 0),
      totalPages: Number(d.totalPages ?? 0),
      currentPage: Number(d.currentPage ?? 1),
    };
  },

  getPackableProducts: async (branchId: number): Promise<PackableProduct[]> => {
    const res = await apiClient.get<PackableProduct[]>('/packing/products', {
      params: { branchId },
      ...bh(branchId),
    });
    return Array.isArray(res.data) ? res.data : [];
  },

  getMaterialOptions: async (branchId: number): Promise<PackingMaterialOption[]> => {
    const res = await apiClient.get<PackingMaterialOption[]>('/packing/materials', {
      params: { branchId },
      ...bh(branchId),
    });
    return Array.isArray(res.data) ? res.data : [];
  },

  getById: async (id: number, branchId: number): Promise<PackingDto | null> => {
    try {
      const res = await apiClient.get<PackingDto>(`/packing/${id}`, { params: { branchId }, ...bh(branchId) });
      return res.data;
    } catch {
      return null;
    }
  },

  create: async (payload: SavePackingPayload, branchId: number) => {
    const res = await apiClient.post<PackingDto>('/packing', payload, bh(branchId));
    return res.data;
  },

  cancel: async (id: number, branchId: number) => {
    await apiClient.post(`/packing/${id}/cancel`, null, { params: { branchId }, ...bh(branchId) });
  },
};
