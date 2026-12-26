import api from '../../services/api';
import { extractPagedMeta, type PagedListParams } from '../shared/pagedList';

export type ReturnKind = 'sale' | 'purchase';

export interface ReturnSourceOption {
  id: number;
  invoiceNo: string;
  date: string;
  partyName: string;
  total: number;
}

export interface ReturnSourceLine {
  sourceItemId: number;
  productName: string;
  unitName: string;
  batchNo?: string | null;
  quantity: number;
  returnedQuantity: number;
  returnableQuantity: number;
  unitAmount: number;
}

export interface ReturnSource extends ReturnSourceOption {
  balanceDue: number;
  returnedTotal: number;
  lines: ReturnSourceLine[];
}

export interface ReturnNote {
  id: number;
  returnNo: string;
  sourceNo: string;
  partyName: string;
  returnDate: string;
  totalAmount: number;
  creditAmount: number;
  refundAmount: number;
  refundMethod: string;
  restocked: boolean;
  reason?: string | null;
  createdByName?: string | null;
  items: { productName: string; unitName: string; batchNo?: string | null; quantity: number; baseQuantity: number; baseUnitName: string; amount: number }[];
}

export interface CreateReturnPayload {
  sourceId: number;
  branchId: number;
  refundMethod: 'Cash' | 'Bank';
  restock: boolean;
  reason?: string;
  items: { sourceItemId: number; quantity: number }[];
}

const base = (kind: ReturnKind) => `/${kind}-returns`;

export const returnService = {
  list: async (kind: ReturnKind, branchId: number, params: PagedListParams) => {
    const res = await api.get(base(kind), { params: { ...params, branchId } });
    return { items: (res.data.data ?? []) as ReturnNote[], meta: extractPagedMeta(res.data) };
  },
  searchInvoices: async (kind: ReturnKind, branchId: number, search: string) =>
    (await api.get<ReturnSourceOption[]>(`${base(kind)}/invoices`, { params: { branchId, search } })).data,
  getInvoice: async (kind: ReturnKind, branchId: number, id: number) =>
    (await api.get<ReturnSource>(`${base(kind)}/invoices/${id}`, { params: { branchId } })).data,
  create: async (kind: ReturnKind, payload: CreateReturnPayload) =>
    (await api.post<ReturnNote>(base(kind), payload)).data,
};

/** " (8 Tablet)" after "0.8 Strip"; empty when the line is already in the smallest unit. */
export const inBaseUnit = (item: ReturnNote['items'][number]) =>
  item.baseUnitName && item.baseUnitName !== item.unitName
    ? ` (${Number(item.baseQuantity.toFixed(2))} ${item.baseUnitName})`
    : '';
