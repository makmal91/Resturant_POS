import apiClient from '../../services/api';

export interface ProductTypeDto {
  id: number;
  name: string;
  code: string;
  allowDirectSale: boolean;
  allowPurchase: boolean;
  isStockItem: boolean;
  isRecipeRequired: boolean;
  isBatchRequired: boolean;
  isService: boolean;
}

export interface ProductRecipeDetailDto {
  id?: number;
  rawMaterialProductId: number;
  rawMaterialName?: string;
  rawMaterialCode?: string;
  quantity: number;
  unitId?: number | null;
  unitName?: string | null;
}

export interface ProductRecipeDto {
  id: number;
  productId: number;
  productName: string;
  name: string;
  isActive: boolean;
  branchId: number;
  details: ProductRecipeDetailDto[];
}

export interface SaveProductRecipePayload {
  productId?: number;
  name: string;
  isActive: boolean;
  businessId: number;
  branchId: number;
  details: { rawMaterialProductId: number; quantity: number; unitId?: number | null }[];
}

export interface RecipeListItem {
  id: number;
  productId: number;
  productName: string;
  productCode: string;
  name: string;
  isActive: boolean;
  lineCount: number;
}

export interface RecipeRawMaterialUnit {
  id: number;
  unitName: string;
  conversionFactor: number;
  isBaseUnit: boolean;
}

export interface RecipeRawMaterial {
  id: number;
  productName: string;
  productCode: string;
  baseUnitName: string;
  units: RecipeRawMaterialUnit[];
}

export interface RecipeListParams {
  page: number;
  pageSize: number;
  search?: string;
  sortBy?: string;
  sortDirection?: 'asc' | 'desc';
}

const bh = (branchId: number) => ({ headers: { 'X-Branch-Id': String(branchId) } });

export const productRecipeService = {
  getProductTypes: async (): Promise<ProductTypeDto[]> => {
    const res = await apiClient.get<ProductTypeDto[]>('/product-recipes/product-types');
    return Array.isArray(res.data) ? res.data : [];
  },

  list: async (branchId: number, params: RecipeListParams) => {
    const res = await apiClient.get<Record<string, unknown>>('/product-recipes', {
      params: { ...params, branchId },
      ...bh(branchId),
    });
    const d = res.data ?? {};
    return {
      items: (Array.isArray(d.recipes) ? d.recipes : []) as RecipeListItem[],
      totalRecords: Number(d.totalRecords ?? 0),
      totalPages: Number(d.totalPages ?? 0),
      currentPage: Number(d.currentPage ?? 1),
    };
  },

  getRawMaterials: async (branchId: number): Promise<RecipeRawMaterial[]> => {
    const res = await apiClient.get<RecipeRawMaterial[]>('/product-recipes/raw-materials', {
      params: { branchId },
      ...bh(branchId),
    });
    return Array.isArray(res.data) ? res.data : [];
  },

  getById: async (id: number, branchId: number): Promise<ProductRecipeDto | null> => {
    try {
      const res = await apiClient.get<ProductRecipeDto>(`/product-recipes/${id}`, {
        params: { branchId },
        ...bh(branchId),
      });
      return res.data;
    } catch {
      return null;
    }
  },

  getByProduct: async (productId: number, branchId: number): Promise<ProductRecipeDto | null> => {
    try {
      const res = await apiClient.get<ProductRecipeDto>(`/product-recipes/by-product/${productId}`, {
        params: { branchId },
        ...bh(branchId),
      });
      return res.data;
    } catch {
      return null;
    }
  },

  create: async (payload: SaveProductRecipePayload & { productId: number }, branchId: number) => {
    const res = await apiClient.post<ProductRecipeDto>('/product-recipes', payload, bh(branchId));
    return res.data;
  },

  update: async (id: number, payload: SaveProductRecipePayload, branchId: number) => {
    const res = await apiClient.put<ProductRecipeDto>(`/product-recipes/${id}`, payload, bh(branchId));
    return res.data;
  },

  remove: async (id: number, branchId: number) => {
    await apiClient.delete(`/product-recipes/${id}`, { params: { branchId }, ...bh(branchId) });
  },
};
