import React, { useCallback, useEffect, useRef, useState } from 'react';
import { productService, type BarcodeLookupResult } from '../../modules/product/productService';
import BarcodeLinkDialog from './BarcodeLinkDialog';
import { usePermission } from '../../hooks/usePermission';

interface BarcodeScanBarProps {
  branchId: number;
  disabled?: boolean;
  /** Called with the resolved product (+ linked variant/unit) after a scan, or after linking/creating one. */
  /** May return a promise; the next queued scan waits for it so quick repeated scans count correctly. */
  /** Return false when nothing was added (e.g. the form showed a message instead). */
  onResolved: (match: BarcodeLookupResult) => void | boolean | Promise<void | boolean>;
  className?: string;
}

const wait = (ms: number) => new Promise<void>((resolve) => window.setTimeout(resolve, ms));

/**
 * Scan (or type) a barcode and resolve it to a product.
 * Unknown barcode → dialog to link it to an existing product or create a new one,
 * so the same product is never duplicated just because a new barcode (e.g. carton) was scanned.
 *
 * Scanners type very fast and send Enter after every code, so the input is never disabled:
 * each code is cleared from the box immediately and looked up through a queue, one at a time.
 */
const BarcodeScanBar: React.FC<BarcodeScanBarProps> = ({
  branchId,
  disabled = false,
  onResolved,
  className = '',
}) => {
  const inputRef = useRef<HTMLInputElement>(null);
  const [value, setValue] = useState('');
  const [pending, setPending] = useState(0);
  const [error, setError] = useState('');
  const [unknownCode, setUnknownCode] = useState<string | null>(null);
  // Linking/creating a product needs Products rights; without them an unknown barcode is just an error.
  const productAccess = usePermission('Products');
  const canManageProducts = productAccess.canEdit || productAccess.canCreate;
  const canManageProductsRef = useRef(canManageProducts);
  canManageProductsRef.current = canManageProducts;
  const [lastAdded, setLastAdded] = useState('');
  const lastAddedTimer = useRef<number>();

  useEffect(() => () => window.clearTimeout(lastAddedTimer.current), []);

  const flashAdded = useCallback((text: string) => {
    setLastAdded(text);
    window.clearTimeout(lastAddedTimer.current);
    lastAddedTimer.current = window.setTimeout(() => setLastAdded(''), 3500);
  }, []);

  const queueRef = useRef<Promise<void>>(Promise.resolve());
  const dialogDoneRef = useRef<(() => void) | null>(null);
  // Always call the latest handler (it closes over the current rows of the parent form).
  const onResolvedRef = useRef(onResolved);
  onResolvedRef.current = onResolved;

  const focusInput = useCallback(() => window.setTimeout(() => inputRef.current?.focus(), 30), []);

  const closeDialog = useCallback(() => {
    setUnknownCode(null);
    dialogDoneRef.current?.();
    dialogDoneRef.current = null;
    focusInput();
  }, [focusInput]);

  const processCode = useCallback(
    async (code: string) => {
      try {
        const res = await productService.findByBarcode(code, branchId);
        const added = await onResolvedRef.current(res.data);
        if (added !== false) flashAdded(res.data.productName);
        // Let React apply the update so the next queued scan sees the new rows.
        await wait(80);
      } catch (err) {
        const status = (err as { response?: { status?: number } })?.response?.status;
        if (status === 404 && !canManageProductsRef.current) {
          setError(`No product found for "${code}".`);
        } else if (status === 404) {
          setUnknownCode(code);
          // Hold the queue until the user links/creates the product or cancels.
          await new Promise<void>((resolve) => {
            dialogDoneRef.current = resolve;
          });
          await wait(80);
        } else {
          setError(`Could not look up barcode "${code}". Please try again.`);
        }
      }
    },
    [branchId, flashAdded],
  );

  const submit = () => {
    const code = value.trim();
    if (!code || disabled) return;
    if (branchId <= 0) {
      setError('Select a branch first.');
      return;
    }
    setValue('');
    setError('');
    setPending((n) => n + 1);
    queueRef.current = queueRef.current
      .then(() => processCode(code))
      .finally(() => setPending((n) => Math.max(0, n - 1)));
  };

  return (
    <div className={`rounded-xl border border-blue-100 bg-blue-50/60 p-2.5 sm:p-3 ${className}`}>
      <div className="flex w-full items-center gap-2">
        <div className="relative min-w-0 flex-1">
          <svg
            className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-blue-500"
            fill="none"
            stroke="currentColor"
            viewBox="0 0 24 24"
          >
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M4 6v12M8 6v12M12 6v12M16 6v12M20 6v12" />
          </svg>
          <input
            ref={inputRef}
            type="text"
            inputMode="text"
            autoComplete="off"
            value={value}
            disabled={disabled}
            onChange={(e) => {
              setValue(e.target.value);
              if (error) setError('');
            }}
            onKeyDown={(e) => {
              if (e.key === 'Enter') {
                e.preventDefault();
                e.stopPropagation();
                submit();
              }
            }}
            placeholder="Scan or type barcode, then press Enter"
            aria-label="Scan barcode"
            className="h-11 w-full rounded-lg border border-gray-300 bg-white pl-9 pr-3 text-sm text-gray-900 placeholder-gray-400 focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100 disabled:bg-gray-50 disabled:text-gray-400 sm:h-10"
          />
        </div>
        <button
          type="button"
          onClick={() => {
            submit();
            focusInput();
          }}
          disabled={disabled || !value.trim()}
          className="h-11 shrink-0 rounded-lg bg-blue-600 px-4 text-sm font-medium text-white transition-colors hover:bg-blue-700 disabled:cursor-not-allowed disabled:bg-gray-300 sm:h-10"
        >
          {pending > 0 ? (
            <span className="inline-flex items-center gap-1.5">
              <span className="h-3.5 w-3.5 animate-spin rounded-full border-2 border-white/40 border-t-white" />
              {pending}
            </span>
          ) : (
            'Add'
          )}
        </button>
      </div>
      <div className="mt-1.5 min-h-[1rem] text-xs" aria-live="polite">
        {error ? (
          <p className="font-medium text-red-600">{error}</p>
        ) : lastAdded ? (
          <p className="flex items-center gap-1 truncate font-medium text-emerald-700">
            <span aria-hidden>✓</span>
            <span className="truncate">Added {lastAdded}</span>
          </p>
        ) : (
          <p className="text-gray-500">
            {canManageProducts
              ? 'Unknown barcode? You can link it to an existing product or create a new one.'
              : 'Scan or type a barcode, then press Enter.'}
          </p>
        )}
      </div>

      <BarcodeLinkDialog
        open={unknownCode !== null}
        barcode={unknownCode ?? ''}
        branchId={branchId}
        onClose={closeDialog}
        onResolved={(match) => {
          const result = onResolvedRef.current(match);
          void Promise.resolve(result).finally(closeDialog);
        }}
      />
    </div>
  );
};

export default BarcodeScanBar;
