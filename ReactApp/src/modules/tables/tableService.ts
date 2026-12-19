import apiClient from '../../services/api';

export type TableFloorStatus = 'Available' | 'Occupied' | 'Reserved' | 'Held' | 'Maintenance';

export interface FloorTable {
  id: number;
  name: string;
  tableNumber: number;
  capacity: number;
  status: TableFloorStatus | string;
  floor: string;
  branchId: number;
  activeOrderId?: number | null;
  itemCount: number;
  orderTotal: number;
  openTime?: string | null;
}

export interface TableOrderItem {
  id: number;
  productId: number;
  productName: string;
  variantId?: number | null;
  variantName?: string | null;
  unitId?: number | null;
  unitName?: string | null;
  qty: number;
  unitPrice: number;
  discountAmount: number;
  taxPercent: number;
  lineTotal: number;
  itemNote?: string | null;
}

export interface TableOrder {
  id: number;
  tableId: number;
  tableName: string;
  status: string;
  openTime: string;
  closeTime?: string | null;
  guestCount?: number | null;
  notes?: string | null;
  subTotal: number;
  items: TableOrderItem[];
  firedKitchenOrderId?: number | null;
}

export interface AddTableItemPayload {
  productId: number;
  variantId?: number | null;
  unitId?: number | null;
  qty: number;
  unitPrice: number;
  discountAmount?: number;
  taxPercent?: number;
  itemNote?: string | null;
}

const branchParams = (branchId?: number) =>
  branchId && branchId > 0 ? { branchId } : undefined;

export const tableService = {
  getFloor: async (branchId?: number) => {
    const res = await apiClient.get<FloorTable[]>('/tables/floor', { params: branchParams(branchId) });
    return res.data ?? [];
  },

  create: async (payload: { name: string; capacity: number; floor?: string; branchId: number }) => {
    const res = await apiClient.post<FloorTable>('/tables', payload);
    return res.data;
  },

  open: async (tableId: number, guestCount?: number, branchId?: number) => {
    const res = await apiClient.post<TableOrder>(
      `/tables/${tableId}/open`,
      { guestCount },
      { params: branchParams(branchId) }
    );
    return res.data;
  },

  getOrder: async (tableId: number, branchId?: number) => {
    const res = await apiClient.get<TableOrder>(`/tables/${tableId}/order`, {
      params: branchParams(branchId),
    });
    return res.data;
  },

  addItems: async (orderId: number, items: AddTableItemPayload[], branchId?: number) => {
    const res = await apiClient.post<TableOrder>(
      `/tables/orders/${orderId}/items`,
      items,
      { params: branchParams(branchId) }
    );
    return res.data;
  },

  hold: async (orderId: number, branchId?: number) => {
    const res = await apiClient.post<TableOrder>(`/tables/orders/${orderId}/hold`, null, {
      params: branchParams(branchId),
    });
    return res.data;
  },

  resume: async (orderId: number, branchId?: number) => {
    const res = await apiClient.post<TableOrder>(`/tables/orders/${orderId}/resume`, null, {
      params: branchParams(branchId),
    });
    return res.data;
  },

  close: async (orderId: number, branchId?: number) => {
    const res = await apiClient.post<TableOrder>(`/tables/orders/${orderId}/close`, null, {
      params: branchParams(branchId),
    });
    return res.data;
  },

  transfer: async (orderId: number, targetTableId: number, branchId?: number) => {
    const res = await apiClient.post<TableOrder>(
      `/tables/orders/${orderId}/transfer`,
      { targetTableId },
      { params: branchParams(branchId) }
    );
    return res.data;
  },

  merge: async (sourceTableId: number, targetTableId: number, branchId?: number) => {
    const res = await apiClient.post<TableOrder>(
      '/tables/merge',
      { sourceTableId, targetTableId },
      { params: branchParams(branchId) }
    );
    return res.data;
  },

  split: async (orderId: number, itemIds: number[], targetTableId?: number, branchId?: number) => {
    const res = await apiClient.post<TableOrder>(
      `/tables/orders/${orderId}/split`,
      { itemIds, targetTableId },
      { params: branchParams(branchId) }
    );
    return res.data;
  },

  reserve: async (tableId: number, branchId?: number) => {
    await apiClient.post(`/tables/${tableId}/reserve`, {}, { params: branchParams(branchId) });
  },

  unreserve: async (tableId: number, branchId?: number) => {
    await apiClient.post(`/tables/${tableId}/unreserve`, null, { params: branchParams(branchId) });
  },
};
