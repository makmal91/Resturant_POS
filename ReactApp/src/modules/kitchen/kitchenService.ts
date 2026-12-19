import apiClient from '../../services/api';

export type KitchenStatus = 'Pending' | 'Preparing' | 'Ready';

export interface KitchenBoardItem {
  itemId: number;
  kitchenOrderId: number;
  saleInvoiceId?: number | null;
  tableOrderId?: number | null;
  tableName?: string | null;
  ticketNo: string;
  productId: number;
  productName: string;
  qty: number;
  notes?: string | null;
  status: KitchenStatus | string;
  orderStatus: KitchenStatus | string;
  createdAt: string;
  kitchenSectionId?: number | null;
  kitchenSection: string;
}

export interface KitchenStation {
  kitchenStation: string;
  kitchenSectionId?: number | null;
  items: KitchenBoardItem[];
}

export interface KitchenBoard {
  enabled: boolean;
  kotPrintEnabled: boolean;
  stations: KitchenStation[];
}

export interface KitchenKotLine {
  productName: string;
  qty: number;
  notes?: string | null;
}

export interface KitchenKotSection {
  sectionName: string;
  lines: KitchenKotLine[];
}

export interface KitchenKot {
  kitchenOrderId: number;
  ticketNo: string;
  createdAt: string;
  invoiceNo?: string | null;
  tableName?: string | null;
  waiterName?: string | null;
  sections: KitchenKotSection[];
}

const branchParams = (branchId?: number) =>
  branchId && branchId > 0 ? { branchId } : undefined;

export const kitchenService = {
  getBoard: async (branchId?: number): Promise<KitchenBoard> => {
    const res = await apiClient.get<KitchenBoard>('/kitchen/board', {
      params: branchParams(branchId),
    });
    return res.data;
  },

  updateItemStatus: async (
    itemId: number,
    status: KitchenStatus,
    branchId?: number
  ): Promise<KitchenBoardItem> => {
    const res = await apiClient.put<KitchenBoardItem>(
      `/kitchen/items/${itemId}/status`,
      { status },
      { params: branchParams(branchId) }
    );
    return res.data;
  },

  getKot: async (kitchenOrderId: number, branchId?: number): Promise<KitchenKot> => {
    const res = await apiClient.get<KitchenKot>(`/kitchen/kot/${kitchenOrderId}`, {
      params: branchParams(branchId),
    });
    return res.data;
  },

  getKotBySale: async (saleInvoiceId: number, branchId?: number): Promise<KitchenKot> => {
    const res = await apiClient.get<KitchenKot>(`/kitchen/kot/by-sale/${saleInvoiceId}`, {
      params: branchParams(branchId),
    });
    return res.data;
  },

  fire: async (payload: {
    businessId: number;
    branchId: number;
    tableOrderId?: number | null;
    items: { productId: number; qty: number; notes?: string | null }[];
  }): Promise<{
    fired: boolean;
    kitchenOrderId?: number;
    ticketNo?: string;
    kotPrintEnabled?: boolean;
    kot?: KitchenKot | null;
    message?: string;
  }> => {
    const res = await apiClient.post('/kitchen/fire', payload);
    return res.data;
  },
};
