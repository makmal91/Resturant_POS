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

const bh = (branchId: number) => ({ headers: { 'X-Branch-Id': String(branchId) } });

export const productRecipeService = {
  getProductTypes: async (): Promise<ProductTypeDto[]> => {
    const res = await apiClient.get<ProductTypeDto[]>('/product-recipes/product-types');
    return Array.isArray(res.data) ? res.data : [];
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
