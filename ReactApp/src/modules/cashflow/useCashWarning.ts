import { useCallback } from 'react';
import { useConfirmDialog } from '../../contexts/ConfirmDialogContext';
import { useBusinessCurrency } from '../../hooks/useBusinessCurrency';
import apiClient from '../../services/api';

export interface MoneyOut {
  branchId: number;
  account: 'cash' | 'bank';
  /** What this save takes out on top of anything already posted for the same record. */
  amount: number;
  date?: string;
}

export function useCashWarning() {
  const { showConfirm } = useConfirmDialog();
  const { fmt } = useBusinessCurrency();

  /** Warning text when the account cannot cover the payment, otherwise null. */
  const shortfallMessage = useCallback(
    async ({ branchId, account, amount, date }: MoneyOut) => {
      if (!(amount > 0) || branchId <= 0) return null;
      try {
        const res = await apiClient.get<{ balance: number }>('/available-balance', {
          params: { branchId, account, ...(date ? { date: date.slice(0, 10) } : {}) },
          headers: { 'X-Branch-Id': String(branchId) },
        });
        const balance = Number(res.data.balance);
        if (amount <= balance + 0.005) return null;
        const name = account === 'bank' ? 'Bank' : 'Cash';
        return `${name} balance is ${fmt(balance)}. This payment of ${fmt(amount)} will take it to ${fmt(balance - amount)}.`;
      } catch {
        // Advisory only: a failed lookup must not stop the payment.
        return null;
      }
    },
    [fmt],
  );

  /** Runs `proceed` straight away, or after the user accepts the shortfall warning. */
  const withCashWarning = useCallback(
    async (moneyOut: MoneyOut | null, proceed: () => Promise<void>) => {
      const message = moneyOut ? await shortfallMessage(moneyOut) : null;
      if (!message) {
        await proceed();
        return;
      }
      showConfirm({
        title: 'Not enough balance',
        message: `${message} Save anyway?`,
        confirmLabel: 'Save anyway',
        onConfirm: proceed,
      });
    },
    [shortfallMessage, showConfirm],
  );

  return { shortfallMessage, withCashWarning };
}
