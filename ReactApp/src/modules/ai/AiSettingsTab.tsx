import React, { useCallback, useEffect, useState } from 'react';
import DataTable, { type Column } from '../../components/DataTable';
import { useServerSideTable } from '../../hooks/useServerSideTable';
import { getApiErrorMessage } from '../../services/api';
import type { PagedListParams } from '../shared/pagedList';
import {
  AI_SETTINGS_CHANGED_EVENT,
  aiService,
  type AiSettings,
  type AiUsageRow,
  type AiUsageSummary,
} from './aiService';
import UsageMeter from './UsageMeter';

const NUMBER_FIELDS = [
  { key: 'monthlyQuestionLimit', label: 'Monthly question limit', step: '1' },
  { key: 'dailyLimit', label: 'Daily question limit', step: '1' },
  { key: 'monthlyCostLimitUsd', label: 'Monthly cost limit (USD)', step: 'any' },
  { key: 'maxInputTokens', label: 'Max input tokens per question', step: '1' },
  { key: 'maxOutputTokens', label: 'Max output tokens per question', step: '1' },
  { key: 'warningPercent', label: 'Warning at (%)', step: '1' },
  { key: 'inputPricePerMillionUsd', label: 'Input price per 1M tokens (USD)', step: 'any' },
  { key: 'outputPricePerMillionUsd', label: 'Output price per 1M tokens (USD)', step: 'any' },
  { key: 'usdPkrRate', label: 'USD to PKR rate (0 = hide PKR)', step: 'any' },
] as const;

type NumberKey = (typeof NUMBER_FIELDS)[number]['key'];

interface FormState extends Record<NumberKey, string> {
  isEnabled: boolean;
  model: string;
  timeZoneId: string;
  apiKey: string;
  clearApiKey: boolean;
}

const toForm = (settings: AiSettings): FormState => ({
  ...(Object.fromEntries(NUMBER_FIELDS.map((f) => [f.key, String(settings[f.key])])) as Record<NumberKey, string>),
  isEnabled: settings.isEnabled,
  model: settings.model,
  timeZoneId: settings.timeZoneId,
  apiKey: '',
  clearApiKey: false,
});

const inputClass =
  'mt-1 w-full min-h-[40px] rounded-lg border border-gray-300 px-3 py-2 text-base focus:border-blue-500 focus:outline-none sm:text-sm';

// Single questions cost fractions of a cent, so small amounts need more decimals.
const usd = (value: number) => `$${value.toFixed(value === 0 || value >= 1 ? 2 : 6)}`;

const AiSettingsTab: React.FC = () => {
  const [settings, setSettings] = useState<AiSettings | null>(null);
  const [form, setForm] = useState<FormState | null>(null);
  const [summary, setSummary] = useState<AiUsageSummary | null>(null);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const fetchUsage = useCallback(async (params: PagedListParams) => {
    const result = await aiService.getUsage(params);
    setSummary(result.summary);
    return result;
  }, []);

  const table = useServerSideTable<AiUsageRow>({
    fetcher: fetchUsage,
    defaultSortColumn: 'createdAt',
    defaultSortDirection: 'desc',
  });

  useEffect(() => {
    aiService
      .getSettings()
      .then((data) => {
        setSettings(data);
        setForm(toForm(data));
      })
      .catch((err) => setError(getApiErrorMessage(err, 'Failed to load AI settings.')));
  }, []);

  const set = <K extends keyof FormState>(key: K, value: FormState[K]) => {
    setSuccess('');
    setForm((previous) => (previous ? { ...previous, [key]: value } : previous));
  };

  const save = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!form || saving) return;
    setSaving(true);
    setError('');
    setSuccess('');
    try {
      const data = await aiService.updateSettings({
        ...(Object.fromEntries(
          // An empty box is sent as missing, so the server rejects it instead of saving zero.
          NUMBER_FIELDS.map((f) => [f.key, form[f.key].trim() === '' ? undefined : Number(form[f.key])]),
        ) as Record<NumberKey, number>),
        isEnabled: form.isEnabled,
        model: form.model.trim(),
        timeZoneId: form.timeZoneId.trim(),
        apiKey: form.apiKey.trim() || undefined,
        clearApiKey: form.clearApiKey,
      });
      setSettings(data);
      setForm(toForm(data));
      setSuccess('AI settings saved.');
      window.dispatchEvent(new Event(AI_SETTINGS_CHANGED_EVENT));
      void table.reload();
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to save AI settings.'));
    } finally {
      setSaving(false);
    }
  };

  const columns: Column<AiUsageRow>[] = [
    { key: 'createdAt', header: 'Date', sortable: true, render: (value) => new Date(value).toLocaleString() },
    { key: 'userName', header: 'User', sortable: true },
    { key: 'model', header: 'Model' },
    { key: 'inputTokens', header: 'Input tokens', sortable: true },
    { key: 'outputTokens', header: 'Output tokens', sortable: true },
    {
      key: 'costUsd',
      header: 'Cost',
      sortable: true,
      render: (value, row) => (
        <span>
          {usd(value)}
          {row.costPkr != null && <span className="block text-xs text-gray-500">PKR {row.costPkr}</span>}
        </span>
      ),
    },
    { key: 'status', header: 'Status' },
  ];

  return (
    <div className="space-y-6">
      {success && <div className="rounded-lg border border-green-200 bg-green-50 px-4 py-3 text-sm text-green-800">{success}</div>}
      {error && <div role="alert" className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-800">{error}</div>}

      {settings && !settings.licenseAllowsAi && (
        <div className="rounded-lg border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-800">
          Your license does not include the AI Assistant, so it cannot be turned on.
        </div>
      )}
      {settings?.apiKeyUnreadable && (
        <div className="rounded-lg border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-800">
          The saved API key cannot be read on this server. Enter it again.
        </div>
      )}

      {!form || !settings ? (
        !error && <p className="text-sm text-gray-500">Loading settings...</p>
      ) : (
        <form onSubmit={save} className="space-y-4 rounded-xl border border-gray-200 bg-white p-4 shadow-sm sm:p-5">
          <label className="flex min-h-[40px] items-center gap-3 text-sm font-medium text-gray-900">
            <input
              type="checkbox"
              className="h-5 w-5 shrink-0"
              checked={form.isEnabled}
              disabled={!settings.licenseAllowsAi && !form.isEnabled}
              onChange={(e) => set('isEnabled', e.target.checked)}
            />
            Enable AI Assistant (applies to all branches)
          </label>

          <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
            <div>
              <label htmlFor="ai-key" className="text-sm font-medium text-gray-700">OpenAI API key</label>
              <input
                id="ai-key"
                type="password"
                autoComplete="new-password"
                className={inputClass}
                value={form.apiKey}
                disabled={form.clearApiKey}
                maxLength={500}
                placeholder={settings.hasApiKey ? 'Saved. Leave empty to keep it.' : 'Paste the key'}
                onChange={(e) => set('apiKey', e.target.value)}
              />
              {settings.hasApiKey && (
                <label className="mt-2 flex items-center gap-2 text-sm text-gray-600">
                  <input
                    type="checkbox"
                    checked={form.clearApiKey}
                    onChange={(e) => {
                      set('clearApiKey', e.target.checked);
                      if (e.target.checked) {
                        set('apiKey', '');
                        set('isEnabled', false);
                      }
                    }}
                  />
                  Remove the saved key
                  {settings.apiKeyUpdatedAt && ` (saved ${new Date(`${settings.apiKeyUpdatedAt.replace(/Z$/, '')}Z`).toLocaleDateString()})`}
                </label>
              )}
            </div>
            <div>
              <label htmlFor="ai-model" className="text-sm font-medium text-gray-700">Model</label>
              <input id="ai-model" className={inputClass} value={form.model} maxLength={100} required onChange={(e) => set('model', e.target.value)} />
            </div>
          </div>

          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-3">
            {NUMBER_FIELDS.map((field) => (
              <div key={field.key}>
                <label htmlFor={`ai-${field.key}`} className="text-sm font-medium text-gray-700">{field.label}</label>
                <input
                  id={`ai-${field.key}`}
                  type="number"
                  min={0}
                  step={field.step}
                  required
                  className={inputClass}
                  value={form[field.key]}
                  onChange={(e) => set(field.key, e.target.value)}
                />
              </div>
            ))}
            <div>
              <label htmlFor="ai-timezone" className="text-sm font-medium text-gray-700">Time zone for limit reset</label>
              <input id="ai-timezone" className={inputClass} value={form.timeZoneId} maxLength={100} required onChange={(e) => set('timeZoneId', e.target.value)} />
            </div>
          </div>

          <button type="submit" disabled={saving} className="min-h-[40px] w-full rounded-lg bg-blue-600 px-5 text-sm font-medium text-white hover:bg-blue-700 disabled:opacity-50 sm:w-auto">
            {saving ? 'Saving...' : 'Save AI settings'}
          </button>
        </form>
      )}

      <section className="space-y-3">
        <h2 className="text-lg font-semibold text-gray-900">Usage</h2>
        {summary && settings && (
          <div className="grid grid-cols-1 gap-4 rounded-xl border border-gray-200 bg-white p-4 shadow-sm sm:grid-cols-2">
            <UsageMeter label="Questions this month" used={summary.monthlyQuestions} limit={summary.monthlyQuestionLimit || (settings?.monthlyQuestionLimit ?? 0)} warningPercent={settings?.warningPercent} />
            <div>
              <UsageMeter label="Cost this month" used={summary.monthlyCostUsd} limit={summary.monthlyCostLimitUsd || (settings?.monthlyCostLimitUsd ?? 0)} warningPercent={settings?.warningPercent} format={usd} />
              {summary.monthlyCostPkr != null && <p className="mt-1 text-xs text-gray-500">PKR {summary.monthlyCostPkr.toLocaleString()}</p>}
            </div>
          </div>
        )}
        <DataTable
          data={table.items}
          columns={columns}
          loading={false}
          serverSide
          searchPlaceholder="Search user or model..."
          totalRecords={table.totalRecords}
          totalPages={table.totalPages}
          currentPage={table.currentPage}
          pageSize={table.pageSize}
          onPageChange={table.setCurrentPage}
          searchTerm={table.searchTerm}
          onSearchChange={table.handleSearchChange}
          sortColumn={table.sortColumn}
          sortDirection={table.sortDirection}
          onSortChange={table.handleSortChange}
          pageSizeOptions={[10, 25, 50]}
          onPageSizeChange={table.handlePageSizeChange}
          emptyMessage="No AI questions yet"
        />
      </section>
    </div>
  );
};

export default AiSettingsTab;
