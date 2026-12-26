import React, { useEffect } from 'react';

/** Full screen on phones, a centred card from tablet up; the body scrolls, the buttons stay put. */
const ModalShell: React.FC<{ title: string; onClose: () => void; footer: React.ReactNode; children: React.ReactNode }> = ({
  title,
  onClose,
  footer,
  children,
}) => {
  useEffect(() => {
    const onKey = (event: KeyboardEvent) => event.key === 'Escape' && onClose();
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [onClose]);

  return (
    <div className="fixed inset-0 z-[60] flex items-stretch justify-center bg-black/40 sm:items-center sm:p-4">
      <div role="dialog" aria-modal="true" aria-label={title} className="flex w-full flex-col bg-white shadow-2xl sm:max-h-[90vh] sm:max-w-2xl sm:rounded-2xl">
        <div className="flex items-center justify-between gap-3 border-b border-gray-100 px-4 py-3">
          <h2 className="min-w-0 break-words text-lg font-bold text-gray-800">{title}</h2>
          <button title="Close" type="button" onClick={onClose} aria-label="Close" className="h-11 w-11 shrink-0 rounded-lg text-2xl text-gray-500 hover:bg-gray-100">
            ×
          </button>
        </div>
        <div className="min-h-0 flex-1 space-y-4 overflow-y-auto p-4">{children}</div>
        <div className="border-t border-gray-100 p-4">{footer}</div>
      </div>
    </div>
  );
};

export default ModalShell;
