import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { useAuth } from '../../contexts/AuthContext';
import { useBranchWriteAccess } from '../../hooks/useBranchWriteAccess';
import { useModuleSettings } from '../../hooks/useModuleSettings';
import { getApiErrorMessage } from '../../services/api';
import { hasBranchContext } from '../../types/permissions';
import { productService, type ProductListItem } from './productService';
import {
  productRecipeService,
  type ProductRecipeDetailDto,
  type ProductRecipeDto,
} from './productRecipeService';

const RecipeManagementPage: React.FC = () => {
  const { user } = useAuth();
  const { selectedBranchId } = useBranchWriteAccess();
  const branchId = hasBranchContext(selectedBranchId) && selectedBranchId !== null ? selectedBranchId : 0;
  const businessId = (user as { businessId?: number })?.businessId ?? 1;
  const recipeSettings = useModuleSettings('recipe', branchId > 0 ? branchId : undefined);
  const recipeEnabled = recipeSettings.getBool('EnableRecipeManagement');

  const [searchParams] = useSearchParams();
  const presetProductId = Number(searchParams.get('productId') || 0) || 0;

  const [products, setProducts] = useState<ProductListItem[]>([]);
  const [rawMaterials, setRawMaterials] = useState<ProductListItem[]>([]);
  const [productId, setProductId] = useState(presetProductId);
  const [recipe, setRecipe] = useState<ProductRecipeDto | null>(null);
  const [name, setName] = useState('');
  const [details, setDetails] = useState<ProductRecipeDetailDto[]>([]);
  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const selectedProduct = useMemo(
    () => products.find((p) => p.id === productId) ?? null,
    [products, productId],
  );

  const loadCatalog = useCallback(async () => {
    if (branchId <= 0) return;
    try {
      const allRes = await productService.getAll(branchId, 1, 500);
      const all = allRes.data?.products ?? [];
      setProducts(all.filter((p) => p.hasRecipe || p.isRecipeRequired || p.productTypeCode === 'RecipeItem'));
      setRawMaterials(all.filter((p) => p.productTypeCode === 'RawMaterial'));
      // Fallback: if list DTO lacks type, keep full list for picker
      if (all.filter((p) => p.hasRecipe || p.isRecipeRequired).length === 0) {
        setProducts(all);
      }
      if (all.filter((p) => p.productTypeCode === 'RawMaterial').length === 0) {
        setRawMaterials(all);
      }
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load products.'));
    }
  }, [branchId]);

  const loadRecipe = useCallback(async (pid: number) => {
    if (branchId <= 0 || pid <= 0) {
      setRecipe(null);
      setDetails([]);
      setName('');
      return;
    }
    setLoading(true);
    setError('');
    try {
      const data = await productRecipeService.getByProduct(pid, branchId);
      setRecipe(data);
      setName(data?.name ?? '');
      setDetails(data?.details?.length ? data.details : [{ rawMaterialProductId: 0, quantity: 1 }]);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load recipe.'));
    } finally {
      setLoading(false);
    }
  }, [branchId]);

  useEffect(() => {
    void loadCatalog();
  }, [loadCatalog]);

  useEffect(() => {
    if (presetProductId > 0) setProductId(presetProductId);
  }, [presetProductId]);

  useEffect(() => {
    void loadRecipe(productId);
  }, [loadRecipe, productId]);

  const addLine = () => {
    setDetails((prev) => [...prev, { rawMaterialProductId: 0, quantity: 1 }]);
  };

  const updateLine = (index: number, patch: Partial<ProductRecipeDetailDto>) => {
    setDetails((prev) => prev.map((row, i) => (i === index ? { ...row, ...patch } : row)));
  };

  const removeLine = (index: number) => {
    setDetails((prev) => prev.filter((_, i) => i !== index));
  };

  const handleSave = async () => {
    if (branchId <= 0 || productId <= 0) return;
    const clean = details.filter((d) => d.rawMaterialProductId > 0 && d.quantity > 0);
    if (clean.length === 0) {
      setError('Add at least one raw material with quantity > 0.');
      return;
    }
    setSaving(true);
    setError('');
    setSuccess('');
    try {
      const payload = {
        productId,
        name: name.trim() || `${selectedProduct?.productName ?? 'Product'} Recipe`,
        isActive: true,
        businessId,
        branchId,
        details: clean.map((d) => ({
          rawMaterialProductId: d.rawMaterialProductId,
          quantity: Number(d.quantity),
          unitId: d.unitId ?? null,
        })),
      };
      if (recipe?.id) {
        await productRecipeService.update(recipe.id, payload, branchId);
      } else {
        await productRecipeService.create(payload, branchId);
      }
      setSuccess('Recipe saved.');
      await loadRecipe(productId);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to save recipe.'));
    } finally {
      setSaving(false);
    }
  };

  if (branchId <= 0) {
    return (
      <div className="p-6 text-sm text-gray-700">Select a branch to manage recipes.</div>
    );
  }

  if (!recipeSettings.loading && !recipeEnabled) {
    return (
      <div className="p-6">
        <div className="rounded-md border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-900">
          Enable <strong>Recipe Management</strong> in Module Settings to use this screen.
        </div>
      </div>
    );
  }

  return (
    <div className="p-6 max-w-4xl space-y-4">
      <div className="flex items-start justify-between gap-3">
        <div>
          <h1 className="text-2xl font-bold text-gray-900">Recipe Management</h1>
          <p className="text-sm text-gray-600 mt-1">
            Define raw materials consumed when a Recipe Item is sold.
          </p>
        </div>
        <Link to="/products" className="text-sm text-blue-600 hover:underline">
          ← Products
        </Link>
      </div>

      {error && (
        <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-2 text-sm text-red-700">{error}</div>
      )}
      {success && (
        <div className="rounded-lg border border-emerald-200 bg-emerald-50 px-4 py-2 text-sm text-emerald-800">{success}</div>
      )}

      <div className="rounded-xl border border-gray-200 bg-white p-4 space-y-4">
        <div>
          <label className="mb-1 block text-sm font-medium text-gray-700">Finished / Recipe Product</label>
          <select
            value={productId || ''}
            onChange={(e) => setProductId(Number(e.target.value) || 0)}
            className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm"
          >
            <option value="">Select product…</option>
            {products.map((p) => (
              <option key={p.id} value={p.id}>
                {p.productName} ({p.productCode})
              </option>
            ))}
          </select>
          {selectedProduct && (
            <p className="mt-1 text-xs text-gray-500">
              Recipe quantities below are for <span className="font-medium">1 {selectedProduct.baseUnitName || 'base unit'}</span> of this product.
            </p>
          )}
        </div>

        <div>
          <label className="mb-1 block text-sm font-medium text-gray-700">Recipe Name</label>
          <input
            value={name}
            onChange={(e) => setName(e.target.value)}
            className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm"
            placeholder="e.g. Burger Recipe"
          />
        </div>

        <div className="space-y-2">
          <div className="flex items-center justify-between">
            <h3 className="text-sm font-semibold text-gray-800">Raw Materials</h3>
            <button type="button" onClick={addLine} className="text-sm text-blue-600 hover:underline">
              + Add line
            </button>
          </div>
          <p className="text-xs text-gray-500">
            Quantity is in the raw material&apos;s own base unit (shown next to it), used for each 1 base unit of the finished product sold.
          </p>
          {loading ? (
            <p className="text-sm text-gray-500">Loading…</p>
          ) : (
            details.map((line, index) => {
              const rawMaterial = rawMaterials.find((p) => p.id === line.rawMaterialProductId);
              return (
                <div key={index} className="grid grid-cols-1 items-center gap-2 sm:grid-cols-12">
                  <select
                    value={line.rawMaterialProductId || ''}
                    onChange={(e) =>
                      updateLine(index, { rawMaterialProductId: Number(e.target.value) || 0 })
                    }
                    className="rounded-lg border border-gray-300 px-2 py-2 text-sm sm:col-span-5"
                  >
                    <option value="">Raw material…</option>
                    {rawMaterials.map((p) => (
                      <option key={p.id} value={p.id}>
                        {p.productName}{p.baseUnitName ? ` (${p.baseUnitName})` : ''}
                      </option>
                    ))}
                  </select>
                  <div className="flex items-center gap-2 sm:col-span-5">
                    <input
                      type="number"
                      min={0.0001}
                      step="any"
                      value={line.quantity}
                      onChange={(e) => updateLine(index, { quantity: Number(e.target.value) || 0 })}
                      className="min-w-0 flex-1 rounded-lg border border-gray-300 px-2 py-2 text-sm"
                      placeholder="Qty"
                    />
                    <span className="min-w-[3rem] text-sm text-gray-600">
                      {rawMaterial?.baseUnitName ?? (line.rawMaterialProductId ? '' : 'unit')}
                    </span>
                  </div>
                  <button
                    type="button"
                    onClick={() => removeLine(index)}
                    className="rounded-lg border border-red-200 py-2 text-sm text-red-600 sm:col-span-2"
                  >
                    Remove
                  </button>
                </div>
              );
            })
          )}
        </div>

        <button
          type="button"
          disabled={saving || productId <= 0}
          onClick={() => void handleSave()}
          className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white disabled:opacity-40"
        >
          {saving ? 'Saving…' : recipe?.id ? 'Update Recipe' : 'Save Recipe'}
        </button>
      </div>
    </div>
  );
};

export default RecipeManagementPage;
