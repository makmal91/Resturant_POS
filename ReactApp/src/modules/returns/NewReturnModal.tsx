import React, { useEffect, useState } from 'react';
import { useBusinessCurrency } from '../../hooks/useBusinessCurrency';
import { getApiErrorMessage } from '../../services/api';
import ModalShell from './ModalShell';
import {
  returnService,
  type ReturnKind,
  type ReturnNote,
  type ReturnSource,
  type ReturnSourceOption,
} from './returnService';

interface Props {
  kind: ReturnKind;
  branchId: number;
  onClose: () => void;
  onSaved: (note: ReturnNote) => void;
}

const input = 'min-h-[44px] w-full rounded-lg border border-gray-300 px-3 text-base focus:border-blue-500 focus:outline-none sm:text-sm';
const round = (value: number) => Math.round(value * 100) / 100;

const NewReturnModal: React.FC<Props> = ({ kind, branchId, onClose, onSaved }) => {
  const { fmt } = useBusinessCurrency();
  const isSale = kind === 'sale';
  const [search, setSearch] = useState('');
  const [options, setOptions] = useState<ReturnSourceOption[] | null>(null);
  const [source, setSource] = useState<ReturnSource | null>(null);
  const [quantities, setQuantities] = useState<Record<number, string>>({});
  const [refundMethod, setRefundMethod] = useState<'Cash' | 'Bank'>('Cash');
  const [restock, setRestock] = useState(true);
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    if (source) return;
    let current = true;
    const timer = window.setTimeout(() => {
      returnService
        .searchInvoices(kind, branchId, search.trim())
        .then((rows) => current && setOptions(rows))
        .catch((e) => current && setError(getApiErrorMessage(e, 'Failed to search invoices.')));
    }, search ? 300 : 0);
    return () => {
      current = false;
      window.clearTimeout(timer);
    };
  }, [kind, branchId, search, source]);

  const pick = async (option: ReturnSourceOption) => {
    setError('');
    setBusy(true);
    try {
      setSource(await returnService.getInvoice(kind, branchId, option.id));
      setQuantities({});
    } catch (e) {
      setError(getApiErrorMessage(e, 'Failed to load the invoice.'));
    } finally {
      setBusy(false);
    }
  };

  const lines = source?.lines ?? [];
  const chosen = lines
    .map((line) => ({ line, quantity: Number(quantities[line.sourceItemId]) || 0 }))
    .filter((x) => x.quantity !== 0);
  const invalid = chosen.some((x) => x.quantity < 0 || x.quantity > x.line.returnableQuantity);
  // A preview: the server settles the last paisa.
  const everything =
    lines.length > 0 &&
    lines.every((l) => (Number(quantities[l.sourceItemId]) || 0) >= l.returnableQuantity);
  const total = !source
    ? 0
    : everything
      ? round(source.total - source.returnedTotal)
      : round(chosen.reduce((sum, x) => sum + x.quantity * x.line.unitAmount, 0));
  const offBalance = Math.min(source?.balanceDue ?? 0, total);
  const refund = round(total - offBalance);

  const save = async () => {
    if (!source || chosen.length === 0 || invalid) return;
    setBusy(true);
    setError('');
    try {
      onSaved(
        await returnService.create(kind, {
          sourceId: source.id,
          branchId,
          refundMethod,
          restock,
          reason: reason.trim() || undefined,
          items: chosen.map((x) => ({ sourceItemId: x.line.sourceItemId, quantity: x.quantity })),
        }),
      );
    } catch (e) {
      setError(getApiErrorMessage(e, 'Failed to save the return.'));
      setBusy(false);
    }
  };

  return (
    <ModalShell
      title={isSale ? 'New Sale Return' : 'New Purchase Return'}
      onClose={onClose}
      footer={
        <div className="space-y-2">
          {error && <p role="alert" className="text-sm text-red-600">{error}</p>}
          <div className="flex gap-2">
            <button type="button" onClick={onClose} className="min-h-[44px] flex-1 rounded-lg border border-gray-300 text-sm font-semibold text-gray-700">
              Cancel
            </button>
            <button
              type="button"
              onClick={() => void save()}
              disabled={busy || chosen.length === 0 || invalid}
              className="min-h-[44px] flex-1 rounded-lg bg-blue-600 text-sm font-semibold text-white disabled:opacity-50"
            >
              {busy ? 'Please wait…' : 'Save Return'}
            </button>
          </div>
        </div>
      }
    >
      {!source ? (
        <>
          <input
            autoFocus
            className={input}
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder={isSale ? 'Search invoice number or customer…' : 'Search purchase number or supplier…'}
          />
          {options === null ? (
            <p className="text-sm text-gray-500">Loading…</p>
          ) : options.length === 0 ? (
            <p className="text-sm text-gray-500">No invoice found.</p>
          ) : (
            <ul className="divide-y divide-gray-100 rounded-lg border border-gray-200">
              {options.map((option) => (
                <li key={option.id}>
                  <button type="button" disabled={busy} onClick={() => void pick(option)} className="flex min-h-[52px] w-full items-center justify-between gap-3 px-3 py-2 text-left hover:bg-blue-50">
                    <span className="min-w-0 break-words text-sm font-semibold text-gray-800">
                      {option.invoiceNo}
                      <span className="block text-xs font-normal text-gray-500">
                        {option.partyName} · {new Date(option.date).toLocaleDateString()}
                      </span>
                    </span>
                    <span className="shrink-0 text-sm">{fmt(option.total)}</span>
                  </button>
                </li>
              ))}
            </ul>
          )}
        </>
      ) : (
        <>
          <div className="flex flex-wrap items-center justify-between gap-2 text-sm">
            <p className="min-w-0 break-words text-gray-700">
              <strong>{source.invoiceNo}</strong> · {source.partyName} · {fmt(source.total)}
            </p>
            <button type="button" onClick={() => { setSource(null); setError(''); }} className="min-h-[44px] px-2 font-medium text-blue-700 hover:underline">
              Change invoice
            </button>
          </div>
          <button
            type="button"
            onClick={() => setQuantities(Object.fromEntries(lines.map((l) => [l.sourceItemId, String(l.returnableQuantity)])))}
            className="min-h-[36px] text-sm font-medium text-blue-700 hover:underline"
          >
            Return everything
          </button>
          <ul className="divide-y divide-gray-100 rounded-lg border border-gray-200">
            {lines.map((line) => {
              const value = quantities[line.sourceItemId] ?? '';
              const tooMany = Number(value) > line.returnableQuantity || Number(value) < 0;
              return (
                <li key={line.sourceItemId} className="flex flex-col gap-2 p-3 sm:flex-row sm:items-center sm:justify-between">
                  <div className="min-w-0 break-words text-sm">
                    <p className="font-semibold text-gray-800">{line.productName}</p>
                    <p className="text-xs text-gray-500">
                      {isSale ? 'Sold' : 'Bought'} {line.quantity} {line.unitName}
                      {line.returnedQuantity > 0 ? ` · already returned ${line.returnedQuantity}` : ''}
                      {line.batchNo ? ` · Batch ${line.batchNo}` : ''} · {fmt(line.unitAmount)} each
                    </p>
                  </div>
                  <label className="flex shrink-0 items-center gap-2 text-xs text-gray-500">
                    Return
                    <input
                      type="number"
                      inputMode="decimal"
                      min={0}
                      max={line.returnableQuantity}
                      step="any"
                      disabled={line.returnableQuantity <= 0}
                      value={value}
                      onChange={(e) => setQuantities((q) => ({ ...q, [line.sourceItemId]: e.target.value }))}
                      className={`${input} !w-24 text-right disabled:bg-gray-100 ${tooMany ? '!border-red-500' : ''}`}
                      aria-label={`Return quantity for ${line.productName}`}
                    />
                    <span className="min-w-[4.5rem]">of {line.returnableQuantity} {line.unitName}</span>
                  </label>
                </li>
              );
            })}
          </ul>
          <div className="grid gap-3 sm:grid-cols-2">
            {refund > 0 && (
              <label className="text-sm text-gray-600">
                {isSale ? 'Refund from' : 'Money received in'}
                <select className={input} value={refundMethod} onChange={(e) => setRefundMethod(e.target.value as 'Cash' | 'Bank')}>
                  <option value="Cash">Cash</option>
                  <option value="Bank">Bank</option>
                </select>
              </label>
            )}
            <label className="text-sm text-gray-600">
              Reason (optional)
              <input className={input} maxLength={500} value={reason} onChange={(e) => setReason(e.target.value)} />
            </label>
          </div>
          {isSale && (
            <label className="flex min-h-[44px] items-center gap-2 text-sm text-gray-700">
              <input type="checkbox" className="h-5 w-5" checked={restock} onChange={(e) => setRestock(e.target.checked)} />
              Put items back in stock (untick if damaged or expired)
            </label>
          )}
          <dl className="grid grid-cols-2 gap-y-1 rounded-lg bg-gray-50 p-3 text-sm">
            <dt className="text-gray-500">Return value</dt>
            <dd className="text-right font-bold">{fmt(total)}</dd>
            {offBalance > 0 && (
              <>
                <dt className="text-gray-500">{isSale ? 'Off what customer owes' : 'Off what you owe'}</dt>
                <dd className="text-right">{fmt(offBalance)}</dd>
              </>
            )}
            <dt className="text-gray-500">{isSale ? 'Give back to customer' : 'Take back from supplier'}</dt>
            <dd className="text-right font-bold">{fmt(refund)}</dd>
          </dl>
        </>
      )}
    </ModalShell>
  );
};

export default NewReturnModal;
