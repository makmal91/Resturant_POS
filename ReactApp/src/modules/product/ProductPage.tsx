import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import DataTable, { Action, Column } from '../../components/DataTable';
import Badge from '../../components/Badge';
import AuthenticatedImage from '../../components/AuthenticatedImage';
import { getApiErrorMessage } from '../../services/api';
import apiClient from '../../services/api';
import { useModuleCrudAccess } from '../../hooks/useModuleCrudAccess';
import { getPermissionDeniedMessage } from '../../utils/permissionUtils';
import PermissionGate from '../../components/PermissionGate';
import ProductForm from './ProductForm';
import { ProductDetail, ProductListItem, ProductPayload, productService } from './productService';
import { useHasFeature } from '../../hooks/useFeature';
import { useProductFeatureSettings } from '../../hooks/useUnitVariantSettings';
import { FEATURE_KEYS } from '../../types/featurePermissions';
import FeatureWrapper from '../../components/FeatureWrapper';

const fallbackUnits = [
  { id: 1, name: 'Piece', defaultConversionFactor: 1 },
  { id: 2, name: 'Box', defaultConversionFactor: 1 },
  { id: 3, name: 'Pack', defaultConversionFactor: 1 },
  { id: 4, name: 'Kg', defaultConversionFactor: 1 },
  { id: 5, name: 'Gram', defaultConversionFactor: 1 },
  { id: 6, name: 'Liter', defaultConversionFactor: 1 },
  { id: 7, name: 'Meter', defaultConversionFactor: 1 },
];

const ProductPage: React.FC = () => {
  const navigate = useNavigate();
  const { selectedBranchId, canAdd, canModify, getWriteBlockMessage } = useModuleCrudAccess('Products');
  const [products, setProducts] = useState<ProductListItem[]>([]);
  const [selectedProduct, setSelectedProduct] = useState<ProductDetail | null>(null);
  const [editingProduct, setEditingProduct] = useState<ProductDetail | null>(null);
  const [categories, setCategories] = useState<Array<{ id: number; name: string }>>([]);
  const [subCategories, setSubCategories] = useState<Array<{ id: number; name: string; categoryId: number }>>([]);
  const [brands, setBrands] = useState<Array<{ id: number; name: string }>>([]);
  const [units, setUnits] = useState<Array<{ id: number; name: string; defaultConversionFactor?: number }>>(fallbackUnits);
  const [isFormOpen, setIsFormOpen] = useState(false);
  const [formSessionKey, setFormSessionKey] = useState(0);
  const [loading, setLoading] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [currentPage, setCurrentPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [totalPages, setTotalPages] = useState(0);
  const [totalRecords, setTotalRecords] = useState(0);
  const [searchTerm, setSearchTerm] = useState('');
  const [categoryFilter, setCategoryFilter] = useState<number | null>(null);
  const [subCategoryFilter, setSubCategoryFilter] = useState<number | null>(null);
  const [brandFilter, setBrandFilter] = useState<number | null>(null);
  const [statusFilter, setStatusFilter] = useState<boolean | null>(null);
  const [notification, setNotification] = useState<{ type: 'success' | 'error'; message: string } | null>(null);

  const { unitFeatureEnabled, variantFeatureEnabled, stockFeatureEnabled } =
    useProductFeatureSettings(
      selectedBranchId && selectedBranchId > 0 ? selectedBranchId : undefined
    );
  const barcodeFeatureEnabled = useHasFeature(FEATURE_KEYS.BARCODE);

  const branchId = selectedBranchId && selectedBranchId > 0 ? selectedBranchId : 0;

  const showNotification = useCallback((type: 'success' | 'error', message: string) => {
    setNotification({ type, message });
    window.setTimeout(() => setNotification(null), 4000);
  }, []);

  const loadMasters = useCallback(async () => {
    if (branchId <= 0) {
      setCategories([]);
      setSubCategories([]);
      setBrands([]);
      setUnits(fallbackUnits);
      return;
    }

    try {
      const requests: Promise<unknown>[] = [
        apiClient.get('/categories', { params: { branchId, pageSize: 500 }, headers: { 'X-Branch-Id': String(branchId) } }),
        apiClient.get('/subcategories', { params: { branchId, pageSize: 500 }, headers: { 'X-Branch-Id': String(branchId) } }),
        apiClient.get('/brands', { params: { branchId, pageSize: 500 }, headers: { 'X-Branch-Id': String(branchId) } }),
      ];

      if (unitFeatureEnabled) {
        requests.push(
          apiClient.get('/units', { params: { branchId }, headers: { 'X-Branch-Id': String(branchId) } }).catch(() => null),
        );
      }

      const [categoryResponse, subCategoryResponse, brandResponse, unitResponse] = await Promise.all(requests);

      setCategories(
        (Array.isArray(categoryResponse.data?.categories) ? categoryResponse.data.categories : [])
          .map((item: any) => ({ id: Number(item.id ?? 0), name: String(item.name ?? '') }))
          .filter((item: { id: number; name: string }) => item.id > 0)
      );
      setSubCategories(
        (Array.isArray(subCategoryResponse.data?.subCategories) ? subCategoryResponse.data.subCategories : [])
          .map((item: any) => ({ id: Number(item.id ?? 0), name: String(item.name ?? ''), categoryId: Number(item.categoryId ?? 0) }))
          .filter((item: { id: number; name: string; categoryId: number }) => item.id > 0)
      );
      setBrands(
        (Array.isArray(brandResponse.data?.brands) ? brandResponse.data.brands : [])
          .map((item: any) => ({ id: Number(item.id ?? 0), name: String(item.name ?? '') }))
          .filter((item: { id: number; name: string }) => item.id > 0)
      );
      let rawUnits: unknown[] = [];
      if (unitFeatureEnabled && unitResponse) {
        const unitData = (unitResponse as { data?: unknown }).data;
        if (Array.isArray(unitData)) {
          rawUnits = unitData;
        } else if (unitData && typeof unitData === 'object') {
          const record = unitData as Record<string, unknown>;
          if (Array.isArray(record.units)) rawUnits = record.units;
          else if (Array.isArray(record.items)) rawUnits = record.items;
        }
      }

      const normalizedUnits = rawUnits
        .map((item: any) => ({
          id: Number(item.id ?? item.Id ?? 0),
          name: String(item.name ?? item.Name ?? item.unitName ?? item.UnitName ?? ''),
          defaultConversionFactor: Number(
            item.defaultConversionFactor ?? item.DefaultConversionFactor
            ?? item.conversionFactor ?? item.ConversionFactor ?? 1),
        }))
        .filter((item: { id: number; name: string }) => item.id > 0 && item.name);
      setUnits(unitFeatureEnabled && normalizedUnits.length > 0 ? normalizedUnits : fallbackUnits);
    } catch (error) {
      showNotification('error', getApiErrorMessage(error, 'Failed to load product master data.'));
      setUnits(fallbackUnits);
    }
  }, [branchId, showNotification, unitFeatureEnabled]);

  const loadProducts = useCallback(async (options?: {
    page?: number;
    search?: string;
    categoryId?: number | null;
    subCategoryId?: number | null;
    brandId?: number | null;
    status?: boolean | null;
  }) => {
    if (branchId <= 0) {
      setProducts([]);
      setTotalPages(0);
      setTotalRecords(0);
      return;
    }

    const activePage = options?.page ?? currentPage;
    const activeSearch = options?.search !== undefined ? options.search : searchTerm;
    const activeCategoryId = options?.categoryId !== undefined ? options.categoryId : categoryFilter;
    const activeSubCategoryId = options?.subCategoryId !== undefined ? options.subCategoryId : subCategoryFilter;
    const activeBrandId = options?.brandId !== undefined ? options.brandId : brandFilter;
    const activeStatus = options?.status !== undefined ? options.status : statusFilter;

    setLoading(true);
    try {
      const response = await productService.getAll(branchId, activePage, pageSize, {
        search: activeSearch.trim() || undefined,
        categoryId: activeCategoryId,
        subCategoryId: activeSubCategoryId,
        brandId: activeBrandId,
        status: activeStatus,
        sortBy: 'id',
        sortDirection: 'desc',
      });
      setProducts(Array.isArray(response.data.products) ? response.data.products : []);
      setTotalPages(Number(response.data.totalPages ?? 0));
      setTotalRecords(Number(response.data.totalRecords ?? 0));
    } catch (error) {
      setProducts([]);
      showNotification('error', getApiErrorMessage(error, 'Failed to load products.'));
    } finally {
      setLoading(false);
    }
  }, [branchId, currentPage, pageSize, searchTerm, categoryFilter, subCategoryFilter, brandFilter, statusFilter, showNotification]);

  useEffect(() => {
    void loadMasters();
  }, [loadMasters]);

  useEffect(() => {
    const timer = window.setTimeout(() => void loadProducts(), searchTerm ? 300 : 0);
    return () => window.clearTimeout(timer);
  }, [loadProducts, searchTerm]);

  useEffect(() => {
    setCurrentPage(1);
  }, [branchId, categoryFilter, subCategoryFilter, brandFilter, statusFilter, pageSize]);

  const handleSearchChange = (value: string) => {
    setSearchTerm(value);
    setCurrentPage(1);
  };

  const handlePageSizeChange = (nextPageSize: number) => {
    setPageSize(nextPageSize);
    setCurrentPage(1);
  };

  const openCreate = () => {
    const blockMessage = getWriteBlockMessage();
    if (branchId <= 0) {
      showNotification('error', 'Select a branch to create products.');
      return;
    }
    if (!canAdd || blockMessage) {
      showNotification('error', blockMessage ?? getPermissionDeniedMessage('create', 'Products'));
      return;
    }
    setEditingProduct(null);
    setFormSessionKey((key) => key + 1);
    void loadMasters();
    setIsFormOpen(true);
  };

  const openEdit = async (item: ProductListItem) => {
    const blockMessage = getWriteBlockMessage();
    if (!canModify || blockMessage) {
      showNotification('error', blockMessage ?? getPermissionDeniedMessage('edit', 'Products'));
      return;
    }
    try {
      await loadMasters();
      const response = await productService.getById(item.id, item.branchId);
      const raw = response.data as ProductDetail & Record<string, unknown>;
      setEditingProduct({
        ...raw,
        companyId: Number(raw.companyId ?? raw.CompanyId ?? 0) || null,
        companyName: String(raw.companyName ?? raw.CompanyName ?? '') || null,
        genericId: Number(raw.genericId ?? raw.GenericId ?? 0) || null,
        genericName: String(raw.genericName ?? raw.GenericName ?? '') || null,
        mrp:
          raw.mrp != null || raw.MRP != null
            ? Number(raw.mrp ?? raw.MRP)
            : null,
        hasBatch: Boolean(raw.hasBatch ?? raw.HasBatch ?? false),
        hasExpiry: Boolean(raw.hasExpiry ?? raw.HasExpiry ?? false),
      });
      setFormSessionKey((key) => key + 1);
      setIsFormOpen(true);
    } catch (error) {
      showNotification('error', getApiErrorMessage(error, 'Failed to load product details.'));
    }
  };

  const openDetail = async (item: ProductListItem) => {
    try {
      const response = await productService.getById(item.id, item.branchId);
      setSelectedProduct(response.data);
    } catch (error) {
      showNotification('error', getApiErrorMessage(error, 'Failed to load product details.'));
    }
  };

  const handleSubmit = async (payload: ProductPayload, primaryImageFile: File | null, imageFiles: File[]) => {
    setSubmitting(true);
    try {
      const response = editingProduct
        ? await productService.update(editingProduct.id, payload, branchId)
        : await productService.create(payload, branchId);

      if (primaryImageFile) {
        await productService.uploadImages(response.data.id, branchId, [primaryImageFile], true);
      }

      if (imageFiles.length > 0) {
        await productService.uploadImages(
          response.data.id,
          branchId,
          imageFiles,
          !primaryImageFile && response.data.images.length === 0
        );
      }

      setIsFormOpen(false);
      setEditingProduct(null);
      await loadMasters();
      if (!editingProduct) {
        setCurrentPage(1);
        setSearchTerm('');
        setCategoryFilter(null);
        setSubCategoryFilter(null);
        setBrandFilter(null);
        setStatusFilter(null);
        await loadProducts({
          page: 1,
          search: '',
          categoryId: null,
          subCategoryId: null,
          brandId: null,
          status: null,
        });
      } else {
        await loadProducts();
      }
      showNotification('success', editingProduct ? 'Product updated successfully.' : 'Product created successfully.');
    } catch (error) {
      showNotification('error', getApiErrorMessage(error, 'Failed to save product.'));
      throw error;
    } finally {
      setSubmitting(false);
    }
  };

  const filteredSubCategoryOptions = useMemo(
    () => (categoryFilter ? subCategories.filter((item) => item.categoryId === categoryFilter) : subCategories),
    [categoryFilter, subCategories]
  );

  const columns: Column<ProductListItem>[] = useMemo(() => [
    {
      key: 'productName',
      header: 'Product Name',
      render: (_value, product) => (
        <div>
          <div className="font-medium text-gray-900">{product.productName}</div>
          <div className="text-xs text-gray-500">
            {product.productCode}{product.sku ? ` | ${product.sku}` : ''}
          </div>
        </div>
      ),
    },
    {
      key: 'categoryName',
      header: 'Category',
      render: (value) => String(value || '-'),
    },
    {
      key: 'brandName',
      header: 'Brand',
      render: (value) => String(value || '-'),
    },
    {
      key: 'sellingPrice',
      header: 'Selling Price',
      render: (value) => Number(value ?? 0).toFixed(2),
    },
    {
      key: 'status',
      header: 'Status',
      render: (value) => (
        <Badge variant={value ? 'success' : 'danger'} size="sm" dot>
          {value ? 'Active' : 'Inactive'}
        </Badge>
      ),
    },
  ], []);

  const actions: Action<ProductListItem>[] = useMemo(() => {
    const items: Action<ProductListItem>[] = [
      {
        label: 'View',
        onClick: (product) => void openDetail(product),
        variant: 'secondary',
      },
    ];

    if (canModify) {
      items.push({
        label: 'Edit',
        onClick: (product) => void openEdit(product),
        variant: 'primary',
      });
    }

    if (barcodeFeatureEnabled) {
      items.push({
        label: 'Print',
        onClick: (product) => navigate(`/barcodes?productId=${product.id}`),
        variant: 'secondary',
      });
    }

    return items;
  }, [barcodeFeatureEnabled, canModify, navigate]);

  const emptyMessage = branchId <= 0
    ? 'Select a branch to load products.'
    : searchTerm
      ? 'No products match your search.'
      : 'No products found.';

  return (
    <div>
      {notification && (
        <div className={`mb-6 rounded-md px-4 py-3 text-sm font-medium ${notification.type === 'success' ? 'bg-green-50 text-green-800' : 'bg-red-50 text-red-800'}`}>
          {notification.message}
        </div>
      )}

      <div className="mb-8 flex flex-col gap-4 md:flex-row md:items-end md:justify-between">
        <div>
          <h1 className="mb-2 text-3xl font-bold text-gray-900">Products</h1>
          <p className="text-gray-600">Manage product catalog, units, variants, barcodes, pricing, discounts, and images.</p>
        </div>
        <PermissionGate module="Products" action="create">
          <button
            onClick={openCreate}
            disabled={!canAdd}
            className="rounded-md bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-60"
          >
            Add Product
          </button>
        </PermissionGate>
      </div>

      {branchId <= 0 && (
        <div className="mb-6 rounded-md border border-gray-200 bg-gray-50 px-4 py-3 text-sm text-gray-700">
          Select a branch from the header to load products.
        </div>
      )}

      <div className="mb-6 grid grid-cols-1 gap-3 rounded-lg border border-gray-200 bg-white p-4 md:grid-cols-4">
        <select value={categoryFilter ?? 0} onChange={(event) => { setCategoryFilter(Number(event.target.value) || null); setSubCategoryFilter(null); }} className="rounded-lg border border-gray-300 px-3 py-2 text-sm">
          <option value={0}>All Categories</option>
          {categories.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
        </select>
        <select value={subCategoryFilter ?? 0} onChange={(event) => setSubCategoryFilter(Number(event.target.value) || null)} className="rounded-lg border border-gray-300 px-3 py-2 text-sm">
          <option value={0}>All SubCategories</option>
          {filteredSubCategoryOptions.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
        </select>
        <select value={brandFilter ?? 0} onChange={(event) => setBrandFilter(Number(event.target.value) || null)} className="rounded-lg border border-gray-300 px-3 py-2 text-sm">
          <option value={0}>All Brands</option>
          {brands.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
        </select>
        <select value={statusFilter === null ? '' : statusFilter ? 'active' : 'inactive'} onChange={(event) => setStatusFilter(event.target.value === '' ? null : event.target.value === 'active')} className="rounded-lg border border-gray-300 px-3 py-2 text-sm">
          <option value="">All Statuses</option>
          <option value="active">Active</option>
          <option value="inactive">Inactive</option>
        </select>
      </div>

      <DataTable
        data={products}
        columns={columns}
        actions={actions}
        loading={loading}
        searchable
        searchPlaceholder="Search by name, code, SKU, or barcode..."
        pagination
        pageSize={pageSize}
        pageSizeOptions={[5, 10, 25, 50]}
        onPageSizeChange={handlePageSizeChange}
        emptyMessage={emptyMessage}
        serverSide
        totalRecords={totalRecords}
        totalPages={totalPages}
        currentPage={currentPage}
        onPageChange={setCurrentPage}
        searchTerm={searchTerm}
        onSearchChange={handleSearchChange}
      />

      {isFormOpen && (
        <SlideOver title={editingProduct ? 'Edit Product' : 'Create Product'} onClose={() => setIsFormOpen(false)}>
          <ProductForm
            key={formSessionKey}
            initialData={editingProduct}
            branchId={branchId}
            categories={categories}
            subCategories={subCategories}
            brands={brands}
            unitOptions={units}
            isSubmitting={submitting}
            onCancel={() => setIsFormOpen(false)}
            onSubmit={handleSubmit}
            onMasterCreated={loadMasters}
          />
        </SlideOver>
      )}

      {selectedProduct && (
        <SlideOver title="Product Detail" onClose={() => setSelectedProduct(null)}>
          <ProductDetailView product={selectedProduct} />
        </SlideOver>
      )}
    </div>
  );
};

const SlideOver: React.FC<{ title: string; onClose: () => void; children: React.ReactNode }> = ({ title, onClose, children }) => (
  <>
    <div className="fixed inset-0 z-40 bg-black/50" onClick={onClose} />
    <div className="fixed inset-y-0 right-0 z-50 flex h-full w-full max-w-5xl flex-col overflow-hidden border-l border-gray-200 bg-white shadow-2xl">
      <div className="flex items-center justify-between border-b border-gray-200 px-6 py-4">
        <h2 className="text-xl font-semibold text-gray-900">{title}</h2>
        <button onClick={onClose} className="rounded-lg p-2 text-gray-400 hover:bg-gray-100 hover:text-gray-600">Close</button>
      </div>
      <div className="min-h-0 flex-1 overflow-hidden">{children}</div>
    </div>
  </>
);

const ProductDetailView: React.FC<{ product: ProductDetail }> = ({ product }) => {
  const { unitFeatureEnabled, variantFeatureEnabled, stockFeatureEnabled } =
    useProductFeatureSettings();

  return (
  <div className="h-full space-y-6 overflow-y-auto px-6 py-5">
    <section>
      <h3 className="mb-3 text-sm font-semibold uppercase tracking-wide text-gray-500">Basic Info</h3>
      <div className="grid grid-cols-1 gap-3 text-sm md:grid-cols-3">
        <Info label="Name" value={product.productName} />
        <Info label="Code" value={product.productCode} />
        <Info label="SKU" value={product.sku || '-'} />
        <Info label="Category" value={product.categoryName} />
        <Info label="SubCategory" value={product.subCategoryName || '-'} />
        <Info label="Brand" value={product.brandName || '-'} />
        {(product.companyName || product.genericName || (product.mrp != null && product.mrp > 0)) && (
          <>
            {product.companyName ? <Info label="Company" value={product.companyName} /> : null}
            {product.genericName ? <Info label="Generic" value={product.genericName} /> : null}
            {product.mrp != null && product.mrp > 0 ? (
              <Info label="MRP" value={product.mrp.toFixed(2)} />
            ) : null}
          </>
        )}
        {(product.hasBatch || product.hasExpiry) && (
          <>
            {product.hasBatch ? <Info label="Batch Tracking" value="Yes" /> : null}
            {product.hasExpiry ? <Info label="Expiry Tracking" value="Yes" /> : null}
          </>
        )}
      </div>
      <p className="mt-3 text-sm text-gray-600">{product.description || 'No description provided.'}</p>
    </section>

    <section className="grid grid-cols-1 gap-3 md:grid-cols-3">
      <Info label="Cost Price" value={product.costPrice.toFixed(2)} />
      <Info label="Selling Price" value={product.sellingPrice.toFixed(2)} />
      <Info label="Wholesale Price" value={product.wholesalePrice.toFixed(2)} />
      <Info label="Discount" value={product.isDiscountAllowed ? `${product.discountType} ${product.discountValue}` : 'Not allowed'} />
      {variantFeatureEnabled && (
        <Info label="Variants" value={product.isVariantEnabled ? 'Enabled' : 'Disabled'} />
      )}
      <Info label="Status" value={product.status ? 'Active' : 'Inactive'} />
    </section>

    {stockFeatureEnabled && (
    <FeatureWrapper feature={FEATURE_KEYS.STOCK}>
    <section>
      <h3 className="mb-3 text-sm font-semibold uppercase tracking-wide text-gray-500">Stock Settings</h3>
      <div className="grid grid-cols-1 gap-3 text-sm md:grid-cols-3">
        <Info label="Opening Stock Qty" value={(product.openingStock ?? 0).toString()} />
        <Info label="Opening Stock Total" value={((product.openingStock ?? 0) * product.costPrice).toFixed(2)} />
        <Info label="Opening Mode" value={product.openingStockVariantWise ? 'Variant-wise' : 'Product-level'} />
        <Info label="Opening Applied" value={product.hasOpeningStockApplied ? 'Yes' : 'No'} />
        <Info label="Allow Negative Stock" value={product.allowNegativeStock ? 'Yes' : 'No'} />
        <Info label="Low Stock Alert" value={product.enableLowStockAlert ? `Enabled (≤ ${product.lowStockAlertLevel ?? 0})` : 'Disabled'} />
      </div>
      {product.openingStockVariantWise && (product.openingStockByVariant?.length ?? 0) > 0 && (
        <div className="mt-4 overflow-x-auto rounded-lg border border-gray-200">
          <table className="min-w-[480px] w-full divide-y divide-gray-200 text-sm">
            <thead className="bg-gray-50">
              <tr>
                {['Variant', 'Quantity', 'Unit Cost', 'Total'].map((header) => (
                  <th key={header} className="px-3 py-2 text-left text-xs font-semibold uppercase tracking-wide text-gray-500">{header}</th>
                ))}
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100 bg-white">
              {product.openingStockByVariant!.map((line) => (
                <tr key={line.variantName}>
                  <td className="px-3 py-2">{line.variantName}</td>
                  <td className="px-3 py-2">{line.quantity}</td>
                  <td className="px-3 py-2">{(line.unitPrice ?? product.costPrice).toFixed(2)}</td>
                  <td className="px-3 py-2">{(line.totalAmount ?? line.quantity * (line.unitPrice ?? product.costPrice)).toFixed(2)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
    </FeatureWrapper>
    )}

    {unitFeatureEnabled && (
      <section>
        <h3 className="mb-3 text-sm font-semibold uppercase tracking-wide text-gray-500">Units &amp; Pricing</h3>
        {product.units.length === 0 ? (
          <p className="text-sm text-gray-500">No units added.</p>
        ) : (
          <div className="overflow-x-auto rounded-lg border border-gray-200">
            <table className="w-full min-w-[460px] divide-y divide-gray-200 text-sm">
              <thead className="bg-gray-50">
                <tr>
                  {['Unit', 'Factor', 'Purchase', 'Sale', 'Wholesale'].map((header, index) => (
                    <th
                      key={header}
                      className={`whitespace-nowrap px-3 py-2 text-xs font-semibold uppercase tracking-wide text-gray-500 ${index === 0 ? 'text-left' : 'text-right'}`}
                    >
                      {header}
                    </th>
                  ))}
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100 bg-white">
                {product.units.map((unit) => (
                  <tr key={unit.id ?? unit.unitName}>
                    <td className="px-3 py-2 text-gray-900">
                      <span className="font-medium">{unit.unitName}</span>
                      {unit.isBaseUnit && (
                        <span className="ml-2 rounded-full bg-blue-50 px-2 py-0.5 text-xs font-medium text-blue-700">Base</span>
                      )}
                      {unit.isDefaultSaleUnit && (
                        <span className="ml-1 rounded-full bg-emerald-50 px-2 py-0.5 text-xs font-medium text-emerald-700">Default</span>
                      )}
                    </td>
                    <td className="px-3 py-2 text-right tabular-nums text-gray-700">{unit.conversionFactor}</td>
                    <td className="px-3 py-2 text-right tabular-nums text-gray-700">{formatUnitPrice(unit.costPrice)}</td>
                    <td className="px-3 py-2 text-right tabular-nums text-gray-700">{formatUnitPrice(unit.sellingPrice)}</td>
                    <td className="px-3 py-2 text-right tabular-nums text-gray-700">{formatUnitPrice(unit.wholesalePrice)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    )}
    {variantFeatureEnabled && (
      <DetailList title="Variants" rows={product.variants.map((variant) => `${variant.variantName}${variant.size ? ` | ${variant.size}` : ''}${variant.color ? ` | ${variant.color}` : ''} | +${variant.additionalPrice}`)} />
    )}
    <FeatureWrapper feature={FEATURE_KEYS.BARCODE}>
      <DetailList title="Barcodes" rows={product.barcodes.map((barcode) => `${barcode.barcodeValue}${barcode.isPrimary ? ' | Primary' : ''}`)} />
    </FeatureWrapper>

    <section>
      <h3 className="mb-3 text-sm font-semibold uppercase tracking-wide text-gray-500">Images</h3>
      {product.images.length === 0 ? (
        <p className="text-sm text-gray-500">No images uploaded.</p>
      ) : (
        <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
          {product.images.map((image) => (
            <AuthenticatedImage
              key={image.id}
              endpoint={productService.getImageEndpoint(product.id, image.id)}
              params={{ branchId: product.branchId }}
              alt={image.fileName}
              className="h-32 w-full rounded-lg border border-gray-200 object-cover"
              fallback={<div className="flex h-32 items-center justify-center rounded-lg bg-gray-100 text-xs text-gray-500">Image</div>}
            />
          ))}
        </div>
      )}
    </section>
  </div>
  );
};

const formatUnitPrice = (value?: number | null): string =>
  value == null ? '—' : Number(value).toFixed(2);

const Info: React.FC<{ label: string; value: string }> = ({ label, value }) => (
  <div className="rounded-lg border border-gray-200 bg-gray-50 px-3 py-2">
    <div className="text-xs font-medium uppercase tracking-wide text-gray-500">{label}</div>
    <div className="mt-1 text-sm font-medium text-gray-900">{value}</div>
  </div>
);

const DetailList: React.FC<{ title: string; rows: string[] }> = ({ title, rows }) => (
  <section>
    <h3 className="mb-3 text-sm font-semibold uppercase tracking-wide text-gray-500">{title}</h3>
    {rows.length === 0 ? (
      <p className="text-sm text-gray-500">No {title.toLowerCase()} added.</p>
    ) : (
      <ul className="space-y-2 text-sm text-gray-700">
        {rows.map((row, index) => <li key={`${title}-${index}`} className="rounded-lg border border-gray-200 px-3 py-2">{row}</li>)}
      </ul>
    )}
  </section>
);

export default ProductPage;
