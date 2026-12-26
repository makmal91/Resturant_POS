import React from 'react';
import { useBusinessCurrency } from '../../hooks/useBusinessCurrency';
import ModalShell from './ModalShell';
import { inBaseUnit, type ReturnKind, type ReturnNote } from './returnService';

const ReturnDetailModal: React.FC<{ kind: ReturnKind; note: ReturnNote; onClose: () => void }> = ({ kind, note, onClose }) => {
  const { fmt } = useBusinessCurrency();
  const isSale = kind === 'sale';

  return (
    <ModalShell
      title={note.returnNo}
      onClose={onClose}
      footer={
        <button type="button" onClick={onClose} className="min-h-[44px] w-full rounded-lg bg-gray-800 text-sm font-semibold text-white">
          Close
        </button>
      }
    >
      <p className="text-sm text-gray-600">
        {isSale ? 'Invoice' : 'Purchase'} {note.sourceNo} · {note.partyName} · {new Date(note.returnDate).toLocaleString()}
        {note.createdByName ? ` · by ${note.createdByName}` : ''}
      </p>
      <ul className="divide-y divide-gray-100 rounded-lg border border-gray-200">
        {note.items.map((item, index) => (
          <li key={index} className="flex items-start justify-between gap-3 p-3 text-sm">
            <span className="min-w-0 break-words">
              {item.productName}
              <span className="block text-xs text-gray-500">
                {item.quantity} {item.unitName}{inBaseUnit(item)}
                {item.batchNo ? ` · Batch ${item.batchNo}` : ''}
              </span>
            </span>
            <span className="shrink-0 font-semibold">{fmt(item.amount)}</span>
          </li>
        ))}
      </ul>
      <dl className="grid grid-cols-2 gap-y-1 text-sm">
        <dt className="text-gray-500">Return value</dt>
        <dd className="text-right font-bold">{fmt(note.totalAmount)}</dd>
        <dt className="text-gray-500">Taken off balance</dt>
        <dd className="text-right">{fmt(note.creditAmount)}</dd>
        <dt className="text-gray-500">
          {isSale ? 'Refunded' : 'Received back'}
          {note.refundAmount > 0 ? ` (${note.refundMethod})` : ''}
        </dt>
        <dd className="text-right">{fmt(note.refundAmount)}</dd>
      </dl>
      {isSale && !note.restocked && <p className="text-sm text-amber-700">Items were not put back in stock.</p>}
      {note.reason && <p className="text-sm text-gray-600">Reason: {note.reason}</p>}
    </ModalShell>
  );
};

export default ReturnDetailModal;
