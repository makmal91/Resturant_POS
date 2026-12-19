import React, { useCallback, useEffect, useMemo, useState } from 'react';
import DataTable, { type Action, type Column } from '../../components/DataTable';
import { FormButton, FormInput, FormSelect, FormTextarea } from '../../components/forms';
import { useBranchWriteAccess } from '../../hooks/useBranchWriteAccess';
import { usePermission } from '../../hooks/usePermission';
import { hasBranchContext } from '../../types/permissions';
import { getApiErrorMessage } from '../../services/api';
import {
  medicineMasterService,
  type MedicineMasterItem,
  type MedicineMasterKind,
  type SaveMedicineMasterPayload,
} from './medicineMasterService';

export interface MedicineMasterPageProps {
  kind: MedicineMasterKind;
  title: string;
  subtitle: string;
  entityLabel: string;
  permissionModule: string;
  showDescription?: boolean;
}

const emptyForm = (branchId: number): SaveMedicineMasterPayload => ({
  name: '',
  description: '',
  isActive: true,
  branchId,
});

const MedicineMasterPage: React.FC<MedicineMasterPageProps> = ({
  kind,
  title,
  subtitle,
  entityLabel,
  permissionModule,
  showDescription = false,
}) => {
  const { selectedBranchId, canWriteInView, getWriteBlockMessage } = useBranchWriteAccess();
  const { canCreate, canEdit, canDelete } = usePermission(permissionModule);
  const hasBranchSelection = hasBranchContext(selectedBranchId);
  const branchId = hasBranchSelection && selectedBranchId !== null ? selectedBranchId : 0;

  const canAdd = canWriteInView && canCreate;
  const canModify = canWriteInView && canEdit;
  const canRemove = canWriteInView && canDelete;

  const [items, setItems] = useState<MedicineMasterItem[]>([]);
  const [loading, setLoading] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');
  const [searchTerm, setSearchTerm] = useState('');
  const [currentPage, setCurrentPage] = useState(1);
  const [pageSize, setPageSize] = useState(25);
  const [totalRecords, setTotalRecords] = useState(0);
  const [totalPages, setTotalPages] = useState(0);
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editing, setEditing] = useState<MedicineMasterItem | null>(null);
  const [formData, setFormData] = useState<SaveMedicineMasterPayload>(emptyForm(0));

  const loadItems = useCallback(async () => {
    if (branchId <= 0) {
      setItems([]);
      setTotalRecords(0);
      setTotalPages(0);
      return;
    }

    setLoading(true);
    setError('');
    try {
      const result = await medicineMasterService.list(
        kind,
        branchId,
        currentPage,
        pageSize,
        searchTerm.trim() || undefined
      );
      setItems(result.items);
      setTotalRecords(result.totalRecords);
      setTotalPages(result.totalPages);
    } catch (err) {
      setItems([]);
      setTotalRecords(0);
      setTotalPages(0);
      setError(getApiErrorMessage(err, `Failed to load ${entityLabel.toLowerCase()} records.`));
    } finally {
      setLoading(false);
    }
  }, [branchId, kind, currentPage, pageSize, searchTerm, entityLabel]);

  useEffect(() => {
    const timer = setTimeout(() => {
      void loadItems();
    }, searchTerm ? 300 : 0);
    return () => clearTimeout(timer);
  }, [loadItems, searchTerm]);

  useEffect(() => {
    setCurrentPage(1);
  }, [selectedBranchId, pageSize]);

  const openCreate = () => {
    const block = getWriteBlockMessage();
    if (!canAdd || block) {
      setError(block ?? `You do not have permission to create ${entityLabel.toLowerCase()} records.`);
      return;
    }
    setEditing(null);
    setFormData(emptyForm(branchId));
    setIsModalOpen(true);
  };

  const openEdit = (item: MedicineMasterItem) => {
    const block = getWriteBlockMessage();
    if (!canModify || block) {
      setError(block ?? `You do not have permission to edit ${entityLabel.toLowerCase()} records.`);
      return;
    }
    setEditing(item);
    setFormData({
      name: item.name,
      description: item.description ?? '',
      isActive: item.isActive,
      branchId,
    });
    setIsModalOpen(true);
  };

  const handleDelete = async (item: MedicineMasterItem) => {
    const block = getWriteBlockMessage();
    if (!canRemove || block) {
      setError(block ?? `You do not have permission to delete ${entityLabel.toLowerCase()} records.`);
      return;
    }
    if (!window.confirm(`Delete ${entityLabel} "${item.name}"?`)) return;

    setSubmitting(true);
    setError('');
    try {
      await medicineMasterService.remove(kind, item.id, branchId);
      setSuccess(`${entityLabel} deleted successfully.`);
      await loadItems();
    } catch (err) {
      setError(getApiErrorMessage(err, `Failed to delete ${entityLabel.toLowerCase()}.`));
    } finally {
      setSubmitting(false);
    }
  };

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!String(formData.name).trim()) {
      setError('Name is required.');
      return;
    }

    setSubmitting(true);
    setError('');
    try {
      const payload: SaveMedicineMasterPayload = {
        name: String(formData.name).trim(),
        description: String(formData.description ?? '').trim(),
        isActive: Boolean(formData.isActive),
        branchId,
      };

      if (editing) {
        await medicineMasterService.update(kind, editing.id, branchId, payload);
        setSuccess(`${entityLabel} updated successfully.`);
      } else {
        await medicineMasterService.create(kind, branchId, payload);
        setSuccess(`${entityLabel} created successfully.`);
      }

      setIsModalOpen(false);
      setEditing(null);
      await loadItems();
    } catch (err) {
      setError(getApiErrorMessage(err, `Failed to save ${entityLabel.toLowerCase()}.`));
    } finally {
      setSubmitting(false);
    }
  };

  const columns: Column<MedicineMasterItem>[] = useMemo(() => {
    const cols: Column<MedicineMasterItem>[] = [
      { key: 'name', header: 'Name', sortable: true },
    ];
    if (showDescription) {
      cols.push({
        key: 'description',
        header: 'Description',
        render: (value) => String(value ?? '—'),
      });
    }
    cols.push({
      key: 'isActive',
      header: 'Status',
      render: (value) => (
        <span
          className={`inline-flex rounded-full px-2 py-1 text-xs font-medium ${
            Boolean(value) ? 'bg-green-100 text-green-700' : 'bg-gray-100 text-gray-700'
          }`}
        >
          {Boolean(value) ? 'Active' : 'Inactive'}
        </span>
      ),
    });
    return cols;
  }, [showDescription]);

  const actions: Action<MedicineMasterItem>[] = [];
  if (canModify) {
    actions.push({ label: 'Edit', onClick: openEdit, variant: 'primary' });
  }
  if (canRemove) {
    actions.push({
      label: 'Delete',
      onClick: (item) => {
        void handleDelete(item);
      },
      variant: 'danger',
    });
  }

  return (
    <div>
      <div className="mb-8 flex items-start justify-between">
        <div>
          <h1 className="mb-2 text-3xl font-bold text-gray-900">{title}</h1>
          <p className="text-gray-600">{subtitle}</p>
        </div>
        <button
          type="button"
          onClick={openCreate}
          disabled={!canAdd || branchId <= 0 || submitting}
          className="inline-flex items-center rounded-md bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-60"
        >
          Add {entityLabel}
        </button>
      </div>

      {!hasBranchSelection && (
        <div className="mb-4 rounded-lg border border-gray-200 bg-gray-50 px-4 py-3 text-sm text-gray-700">
          Select a branch from the header to manage {entityLabel.toLowerCase()} records.
        </div>
      )}

      {error && (
        <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">{error}</div>
      )}
      {success && (
        <div className="mb-4 rounded-lg border border-green-200 bg-green-50 px-4 py-3 text-sm text-green-700">{success}</div>
      )}

      <DataTable
        data={items}
        columns={columns}
        actions={actions}
        loading={loading}
        searchable={hasBranchSelection}
        searchPlaceholder={`Search ${entityLabel.toLowerCase()}...`}
        searchTerm={searchTerm}
        onSearchChange={(value) => {
          setSearchTerm(value);
          setCurrentPage(1);
        }}
        pagination
        serverSide
        pageSize={pageSize}
        pageSizeOptions={[10, 25, 50]}
        onPageSizeChange={(size) => {
          setPageSize(size);
          setCurrentPage(1);
        }}
        totalRecords={totalRecords}
        totalPages={totalPages}
        currentPage={currentPage}
        onPageChange={setCurrentPage}
        emptyMessage={
          hasBranchSelection
            ? `No ${entityLabel.toLowerCase()} records found.`
            : 'Select a branch to continue.'
        }
      />

      {isModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4">
          <div className="w-full max-w-lg rounded-xl bg-white shadow-xl">
            <div className="border-b border-gray-200 px-6 py-4">
              <h3 className="text-lg font-semibold text-gray-900">
                {editing ? `Edit ${entityLabel}` : `Add ${entityLabel}`}
              </h3>
            </div>
            <form onSubmit={handleSubmit} className="space-y-4 px-6 py-5">
              <FormInput
                label="Name"
                name="name"
                value={formData.name}
                onChange={(e) => setFormData((prev) => ({ ...prev, name: e.target.value }))}
                required
              />
              {showDescription && (
                <FormTextarea
                  label="Description"
                  name="description"
                  value={String(formData.description ?? '')}
                  onChange={(e) => setFormData((prev) => ({ ...prev, description: e.target.value }))}
                  rows={3}
                />
              )}
              <FormSelect
                label="Status"
                name="isActive"
                value={formData.isActive ? 'true' : 'false'}
                onChange={(e) =>
                  setFormData((prev) => ({ ...prev, isActive: e.target.value === 'true' }))
                }
                options={[
                  { label: 'Active', value: 'true' },
                  { label: 'Inactive', value: 'false' },
                ]}
              />
              <div className="flex justify-end gap-3 pt-2">
                <FormButton
                  type="button"
                  label="Cancel"
                  variant="secondary"
                  onClick={() => setIsModalOpen(false)}
                  disabled={submitting}
                />
                <FormButton
                  type="submit"
                  label={editing ? 'Update' : 'Create'}
                  variant="primary"
                  loading={submitting}
                />
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};

export default MedicineMasterPage;
