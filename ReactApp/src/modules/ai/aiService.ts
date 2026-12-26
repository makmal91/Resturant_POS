import api from '../../services/api';
import type { PagedListMeta, PagedListParams } from '../shared/pagedList';
import { extractPagedMeta } from '../shared/pagedList';

/** One question may take several provider calls, so it needs far longer than the default timeout. */
const ASK_TIMEOUT_MS = 180000;

/** Fired after the settings are saved so the header button and panel refresh. */
export const AI_SETTINGS_CHANGED_EVENT = 'ai:settings-changed';

export interface AiStatus {
  canUse: boolean;
  isAvailable: boolean;
  code?: string | null;
  message?: string | null;
  messageRomanUrdu?: string | null;
  isWarning: boolean;
  monthlyUsed: number;
  monthlyLimit: number;
  dailyUsed: number;
  dailyLimit: number;
  supportWebsite?: string | null;
  supportPhones?: string[];
}

/** An earlier question of this chat, sent along so that follow-ups make sense. */
export interface AiChatTurn {
  question: string;
  answer: string;
  data?: string;
}

export interface AiAnswer {
  /** The figures behind the answer, shown as cards. */
  results?: { name: string; result: AiFunctionResult }[];
  succeeded: boolean;
  answer?: string | null;
  code?: string | null;
  message?: string | null;
  messageRomanUrdu?: string | null;
}

export interface AiFunctionInfo {
  name: string;
  label: string;
  labelRomanUrdu: string;
  parameters: { name: string; description: string; required: boolean }[];
}

export interface AiFunctionResult {
  status: string;
  data?: Record<string, unknown> | null;
  message?: string | null;
  messageRomanUrdu?: string | null;
}

export interface AiSettingsValues {
  isEnabled: boolean;
  model: string;
  monthlyQuestionLimit: number;
  dailyLimit: number;
  monthlyCostLimitUsd: number;
  maxInputTokens: number;
  maxOutputTokens: number;
  warningPercent: number;
  inputPricePerMillionUsd: number;
  outputPricePerMillionUsd: number;
  usdPkrRate: number;
  timeZoneId: string;
}

export interface AiSettings extends AiSettingsValues {
  licenseAllowsAi: boolean;
  hasApiKey: boolean;
  apiKeyUnreadable: boolean;
  apiKeyUpdatedAt?: string | null;
}

export interface AiSettingsUpdate extends AiSettingsValues {
  apiKey?: string;
  clearApiKey?: boolean;
}

export interface AiUsageRow {
  id: number;
  createdAt: string;
  userName: string;
  model: string;
  inputTokens: number;
  outputTokens: number;
  costUsd: number;
  costPkr?: number | null;
  status: string;
}

export interface AiUsageSummary {
  monthlyQuestions: number;
  monthlyQuestionLimit: number;
  monthlyCostUsd: number;
  monthlyCostLimitUsd: number;
  monthlyCostPkr?: number | null;
}

export const aiService = {
  getStatus: async (): Promise<AiStatus> => (await api.get<AiStatus>('/ai/status')).data,

  getFunctions: async (): Promise<AiFunctionInfo[]> => (await api.get<AiFunctionInfo[]>('/ai/functions')).data,

  runFunction: async (name: string, args?: Record<string, string>): Promise<AiFunctionResult> => {
    // 400 and 403 carry a readable result, so they are not treated as failures here.
    const response = await api.post<AiFunctionResult>(
      `/ai/functions/${encodeURIComponent(name)}`,
      { arguments: args },
      { validateStatus: (status) => status === 200 || status === 400 || status === 403 },
    );
    return response.data;
  },

  ask: async (question: string, history: AiChatTurn[]): Promise<AiAnswer> => {
    const response = await api.post<AiAnswer>(
      '/ai/ask',
      { question, history },
      { timeout: ASK_TIMEOUT_MS, validateStatus: (status) => status === 200 || status === 403 },
    );
    return response.data;
  },

  getSettings: async (): Promise<AiSettings> => (await api.get<AiSettings>('/ai/settings')).data,

  updateSettings: async (dto: AiSettingsUpdate): Promise<AiSettings> =>
    (await api.put<AiSettings>('/ai/settings', dto)).data,

  getUsage: async (
    params: PagedListParams,
  ): Promise<{ items: AiUsageRow[]; meta: PagedListMeta; summary: AiUsageSummary }> => {
    const { data } = await api.get<Record<string, unknown>>('/ai/usage', { params });
    return {
      items: (data.data ?? []) as AiUsageRow[],
      meta: extractPagedMeta(data),
      summary: data as unknown as AiUsageSummary,
    };
  },
};
