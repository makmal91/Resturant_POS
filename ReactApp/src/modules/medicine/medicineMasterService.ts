import apiClient from '../../services/api';

export interface MedicineMasterItem {
  id: number;
  name: string;
  description?: string | null;
  isActive: boolean;
  branchId: number;
  branchName: string;
}

export interface MedicineMasterListResponse {
  items: MedicineMasterItem[];
  totalRecords: number;
  totalPages: number;
  currentPage: number;
  pageSize: number;
}

export interface SaveMedicineMasterPayload {
  name: string;
  description?: string;
  isActive: boolean;
  branchId: number;
}

export type MedicineMasterKind = 'company' | 'generic';

const endpoints: Record<MedicineMasterKind, string> = {
  company: '/medicine-companies',
  generic: '/medicine-generics',
};

const branchConfig = (branchId: number) => ({
  headers: { 'X-Branch-Id': String(branchId) },
});

const normalize = (row: Record<string, unknown>, fallbackBranchId: number): MedicineMasterItem => ({
  id: Number(row.id ?? row.Id ?? 0),
  name: String(row.name ?? row.Name ?? ''),
  description: (row.description ?? row.Description ?? null) as string | null,
  isActive: Boolean(row.isActive ?? row.IsActive ?? true),
  branchId: Number(row.branchId ?? row.BranchId ?? fallbackBranchId),
  branchName: String(row.branchName ?? row.BranchName ?? ''),
});

export const medicineMasterService = {
  list: async (
    kind: MedicineMasterKind,
    branchId: number,
    page = 1,
    pageSize = 25,
    search?: string,
    isActive?: boolean | null
  ): Promise<MedicineMasterListResponse> => {
    const res = await apiClient.get(endpoints[kind], {
      params: {
        branchId,
        page,
        pageSize,
        ...(search ? { search } : {}),
        ...(isActive !== null && isActive !== undefined ? { isActive } : {}),
      },
      ...branchConfig(branchId),
    });
    const data = res.data as Record<string, unknown>;
    const rows = Array.isArray(data.items) ? data.items : Array.isArray(data.Items) ? data.Items : [];
    return {
      items: rows
        .map((row) => normalize(row as Record<string, unknown>, branchId))
        .filter((item) => item.id > 0),
      totalRecords: Number(data.totalRecords ?? data.TotalRecords ?? 0),
      totalPages: Number(data.totalPages ?? data.TotalPages ?? 0),
      currentPage: Number(data.currentPage ?? data.CurrentPage ?? page),
      pageSize: Number(data.pageSize ?? data.PageSize ?? pageSize),
    };
  },

  /** Active options for product form dropdowns (capped). */
  listActiveOptions: async (
    kind: MedicineMasterKind,
    branchId: number,
    search?: string
  ): Promise<Array<{ id: number; name: string }>> => {
    const result = await medicineMasterService.list(kind, branchId, 1, 100, search, true);
    return result.items.map((item) => ({ id: item.id, name: item.name }));
  },

  getById: async (kind: MedicineMasterKind, id: number, branchId: number) => {
    const res = await apiClient.get(`${endpoints[kind]}/${id}`, {
      params: { branchId },
      ...branchConfig(branchId),
    });
    return normalize(res.data as Record<string, unknown>, branchId);
  },

  create: (kind: MedicineMasterKind, branchId: number, payload: SaveMedicineMasterPayload) =>
    apiClient.post(endpoints[kind], { ...payload, branchId }, branchConfig(branchId)),

  update: (kind: MedicineMasterKind, id: number, branchId: number, payload: SaveMedicineMasterPayload) =>
    apiClient.put(`${endpoints[kind]}/${id}`, { ...payload, branchId }, branchConfig(branchId)),

  remove: (kind: MedicineMasterKind, id: number, branchId: number) =>
    apiClient.delete(`${endpoints[kind]}/${id}`, {
      params: { branchId },
      ...branchConfig(branchId),
    }),
};
