import React, { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import { getApiErrorMessage } from '../../services/api';

export interface SmartDropdownOption {
  id: number;
  name: string;
}

export interface SmartDropdownCreatePayload {
  name: string;
  /** For SubCategory: parent Category id */
  dependencyId?: number | null;
}

export interface SmartDropdownProps {
  entityName: string;
  value: number | null | undefined;
  onChange: (id: number | null, option?: SmartDropdownOption) => void;
  options: SmartDropdownOption[];
  allowAddNew?: boolean;
  onCreate?: (payload: SmartDropdownCreatePayload) => Promise<SmartDropdownOption>;
  /** Parent id for dependent dropdowns (e.g. CategoryId for SubCategory). */
  dependencyId?: number | null;
  dependencyRequired?: boolean;
  dependencyLabel?: string;
  dependencyOptions?: SmartDropdownOption[];
  /** When true, dependency in Add modal is prefilled and read-only. */
  lockDependency?: boolean;
  placeholder?: string;
  disabled?: boolean;
  allowClear?: boolean;
  required?: boolean;
  label?: string;
  className?: string;
  /** Server/client search — filters local options by default. */
  onSearch?: (term: string) => void;
  valueLabel?: string;
  emptyMessage?: string;
}

const SmartDropdown: React.FC<SmartDropdownProps> = ({
  entityName,
  value,
  onChange,
  options,
  allowAddNew = true,
  onCreate,
  dependencyId = null,
  dependencyRequired = false,
  dependencyLabel = 'Category',
  dependencyOptions = [],
  lockDependency = true,
  placeholder,
  disabled = false,
  allowClear = true,
  required = false,
  label,
  className = '',
  onSearch,
  emptyMessage,
  valueLabel,
}) => {
  const [open, setOpen] = useState(false);
  const [search, setSearch] = useState('');
  const [modalOpen, setModalOpen] = useState(false);
  const [creating, setCreating] = useState(false);
  const [createError, setCreateError] = useState('');
  const [newName, setNewName] = useState('');
  const [modalDependencyId, setModalDependencyId] = useState<number>(0);
  const [extraOptions, setExtraOptions] = useState<SmartDropdownOption[]>([]);
  const containerRef = useRef<HTMLDivElement>(null);
  const searchRef = useRef<HTMLInputElement>(null);

  const displayLabel = label ?? entityName;
  const placeholderText = placeholder ?? `Select ${entityName}`;
  const dependencyBlocked = dependencyRequired && !(dependencyId && dependencyId > 0);

  const mergedOptions = useMemo(() => {
    const map = new Map<number, SmartDropdownOption>();
    for (const opt of options) map.set(opt.id, opt);
    for (const opt of extraOptions) {
      if (!map.has(opt.id)) map.set(opt.id, opt);
    }
    return Array.from(map.values());
  }, [options, extraOptions]);

  const selected = useMemo(() => {
    const fromList = mergedOptions.find((o) => o.id === Number(value ?? 0));
    if (fromList) return fromList;
    if (value && Number(value) > 0 && valueLabel) {
      return { id: Number(value), name: valueLabel };
    }
    return undefined;
  }, [mergedOptions, value, valueLabel]);

  const filtered = useMemo(() => {
    const term = search.trim().toLowerCase();
    if (!term) return mergedOptions.slice(0, 200);
    return mergedOptions.filter((o) => o.name.toLowerCase().includes(term)).slice(0, 200);
  }, [mergedOptions, search]);

  useEffect(() => {
    if (!onSearch) return;
    const timer = window.setTimeout(() => onSearch(search.trim()), 200);
    return () => window.clearTimeout(timer);
  }, [search, onSearch]);

  useEffect(() => {
    const onDocClick = (event: MouseEvent) => {
      if (!containerRef.current?.contains(event.target as Node)) {
        setOpen(false);
      }
    };
    document.addEventListener('mousedown', onDocClick);
    return () => document.removeEventListener('mousedown', onDocClick);
  }, []);

  useEffect(() => {
    if (open) {
      window.setTimeout(() => searchRef.current?.focus(), 0);
    } else {
      setSearch('');
    }
  }, [open]);

  const openCreateModal = (event?: React.MouseEvent) => {
    event?.preventDefault();
    event?.stopPropagation();
    setOpen(false);
    setCreateError('');
    setNewName(search.trim());
    setModalDependencyId(
      dependencyId && dependencyId > 0
        ? dependencyId
        : dependencyOptions[0]?.id ?? 0
    );
    setModalOpen(true);
  };

  const handleCreate = async (event?: React.SyntheticEvent) => {
    event?.preventDefault();
    event?.stopPropagation();
    if (!onCreate || creating) return;

    const name = newName.trim();
    if (!name) {
      setCreateError(`${entityName} name is required.`);
      return;
    }
    if (dependencyRequired && !(modalDependencyId > 0)) {
      setCreateError(`${dependencyLabel} is required.`);
      return;
    }

    setCreating(true);
    setCreateError('');
    try {
      const created = await onCreate({
        name,
        dependencyId: dependencyRequired ? modalDependencyId : undefined,
      });
      if (!created?.id) {
        setCreateError(`Failed to create ${entityName.toLowerCase()}.`);
        return;
      }
      setExtraOptions((prev) =>
        prev.some((o) => o.id === created.id) ? prev : [...prev, created]
      );
      onChange(created.id, created);
      setModalOpen(false);
      setNewName('');
    } catch (err) {
      setCreateError(getApiErrorMessage(err, `Failed to create ${entityName.toLowerCase()}.`));
    } finally {
      setCreating(false);
    }
  };

  const handleSelect = useCallback(
    (option: SmartDropdownOption | null) => {
      onChange(option?.id ?? null, option ?? undefined);
      setOpen(false);
      setSearch('');
    },
    [onChange]
  );

  const modal = modalOpen
    ? createPortal(
        <div
          className="fixed inset-0 z-[200] flex items-center justify-center bg-black/40 p-4"
          onMouseDown={(e) => {
            e.preventDefault();
            e.stopPropagation();
          }}
          onClick={(e) => {
            e.preventDefault();
            e.stopPropagation();
            if (e.target === e.currentTarget && !creating) {
              setModalOpen(false);
            }
          }}
        >
          <div
            className="w-full max-w-sm rounded-xl bg-white shadow-xl"
            role="dialog"
            aria-modal="true"
            aria-label={`Add New ${entityName}`}
            onMouseDown={(e) => e.stopPropagation()}
            onClick={(e) => e.stopPropagation()}
          >
            <div className="border-b border-gray-100 px-4 py-3">
              <h3 className="text-base font-semibold text-gray-900">Add New {entityName}</h3>
            </div>
            {/* No nested <form> — ProductForm already wraps fields in a form */}
            <div className="space-y-3 px-4 py-4">
              {dependencyRequired ? (
                <div>
                  <label className="mb-1 block text-sm font-medium text-gray-700">
                    {dependencyLabel} *
                  </label>
                  <select
                    value={modalDependencyId}
                    disabled={lockDependency && dependencyId != null && dependencyId > 0}
                    onChange={(e) => setModalDependencyId(Number(e.target.value) || 0)}
                    className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none disabled:bg-gray-50"
                  >
                    <option value={0}>Select {dependencyLabel}</option>
                    {dependencyOptions.map((opt) => (
                      <option key={opt.id} value={opt.id}>
                        {opt.name}
                      </option>
                    ))}
                  </select>
                </div>
              ) : null}
              <div>
                <label className="mb-1 block text-sm font-medium text-gray-700">
                  {entityName} Name *
                </label>
                <input
                  autoFocus
                  type="text"
                  value={newName}
                  onChange={(e) => setNewName(e.target.value)}
                  onKeyDown={(e) => {
                    if (e.key === 'Enter') {
                      e.preventDefault();
                      e.stopPropagation();
                      void handleCreate(e);
                    }
                    if (e.key === 'Escape') {
                      e.preventDefault();
                      e.stopPropagation();
                      if (!creating) setModalOpen(false);
                    }
                  }}
                  className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none"
                  placeholder={`Enter ${entityName.toLowerCase()} name`}
                />
              </div>
              {createError ? (
                <p className="text-sm text-red-600">{createError}</p>
              ) : null}
              <div className="flex justify-end gap-2 pt-1">
                <button
                  type="button"
                  disabled={creating}
                  onClick={(e) => {
                    e.preventDefault();
                    e.stopPropagation();
                    setModalOpen(false);
                  }}
                  className="rounded-lg border border-gray-300 px-3 py-1.5 text-sm text-gray-700 hover:bg-gray-50"
                >
                  Cancel
                </button>
                <button
                  type="button"
                  disabled={creating}
                  onClick={(e) => {
                    void handleCreate(e);
                  }}
                  className="rounded-lg bg-blue-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-blue-700 disabled:opacity-60"
                >
                  {creating ? 'Saving…' : 'Save'}
                </button>
              </div>
            </div>
          </div>
        </div>,
        document.body
      )
    : null;

  return (
    <div className={className} ref={containerRef}>
      {displayLabel ? (
        <label className="mb-1 block text-sm font-medium text-gray-700">
          {displayLabel}
          {required ? <span className="ml-0.5 text-red-500">*</span> : null}
        </label>
      ) : null}

      <div className="relative">
        <button
          type="button"
          disabled={disabled || dependencyBlocked}
          onClick={() => setOpen((prev) => !prev)}
          className={`flex w-full items-center justify-between rounded-lg border px-3 py-2 text-left text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500 ${
            disabled || dependencyBlocked
              ? 'cursor-not-allowed border-gray-200 bg-gray-50 text-gray-400'
              : 'border-gray-300 bg-white text-gray-900 hover:border-gray-400'
          }`}
          title={
            dependencyBlocked
              ? `Select ${dependencyLabel.toLowerCase()} first`
              : undefined
          }
        >
          <span className={`truncate ${selected ? 'text-gray-900' : 'text-gray-400'}`}>
            {dependencyBlocked
              ? `Select ${dependencyLabel.toLowerCase()} first`
              : selected?.name ?? placeholderText}
          </span>
          <span className="ml-2 text-gray-400">▾</span>
        </button>

        {open && !disabled && !dependencyBlocked ? (
          <div className="absolute z-50 mt-1 w-full min-w-[14rem] overflow-hidden rounded-lg border border-gray-200 bg-white shadow-lg">
            <div className="border-b border-gray-100 p-2">
              <input
                ref={searchRef}
                type="text"
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                onKeyDown={(e) => {
                  if (e.key === 'Enter') {
                    e.preventDefault();
                    e.stopPropagation();
                  }
                }}
                placeholder={`Search ${entityName.toLowerCase()}…`}
                className="w-full rounded-md border border-gray-300 px-3 py-1.5 text-sm focus:border-blue-500 focus:outline-none"
              />
            </div>
            <ul className="max-h-52 overflow-y-auto py-1" role="listbox">
              {allowClear && value ? (
                <li>
                  <button
                    type="button"
                    onClick={() => handleSelect(null)}
                    className="w-full px-3 py-2 text-left text-sm text-gray-500 hover:bg-gray-50"
                  >
                    Clear selection
                  </button>
                </li>
              ) : null}
              {filtered.length === 0 ? (
                <li className="px-3 py-3 text-sm text-gray-500">
                  {emptyMessage ?? `No ${entityName.toLowerCase()} found`}
                </li>
              ) : (
                filtered.map((option) => (
                  <li key={option.id}>
                    <button
                      type="button"
                      onClick={() => handleSelect(option)}
                      className={`w-full px-3 py-2 text-left text-sm hover:bg-blue-50 ${
                        option.id === Number(value ?? 0)
                          ? 'bg-blue-50 font-medium text-blue-700'
                          : 'text-gray-800'
                      }`}
                    >
                      {option.name}
                    </button>
                  </li>
                ))
              )}
            </ul>
            {allowAddNew && onCreate ? (
              <div className="border-t border-gray-100">
                <button
                  type="button"
                  onClick={openCreateModal}
                  className="w-full px-3 py-2.5 text-left text-sm font-medium text-blue-600 hover:bg-blue-50"
                >
                  ➕ Add New {entityName}
                </button>
              </div>
            ) : null}
          </div>
        ) : null}
      </div>

      {modal}
    </div>
  );
};

export default SmartDropdown;
