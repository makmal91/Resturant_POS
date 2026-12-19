using POSSystem.Application.ProductRecipes.DTOs;
using POSSystem.Application.Stock.Interfaces;

namespace POSSystem.Application.ProductRecipes.Interfaces;

/// <summary>
/// Product-level recipe CRUD (POS BOM). Separate from legacy MenuItem IRecipeService.
/// </summary>
public interface IProductRecipeService
{
    Task<IReadOnlyList<ProductTypeDto>> GetProductTypesAsync();
    Task<ProductRecipeDto> CreateAsync(CreateProductRecipeDto dto);
    Task<ProductRecipeDto> UpdateAsync(int id, UpdateProductRecipeDto dto);
    Task<ProductRecipeDto?> GetByProductIdAsync(int productId, int businessId, int branchId);
    Task<ProductRecipeDto?> GetByIdAsync(int id, int businessId, int branchId);
    Task<RecipeListResultDto> GetPagedAsync(int businessId, int branchId, POSSystem.Application.Common.DTOs.PagedListQueryDto query);
    Task<IReadOnlyList<RecipeRawMaterialDto>> GetRawMaterialsAsync(int businessId, int branchId);
    Task DeleteAsync(int id, int businessId, int branchId);
}

/// <summary>
/// Sales runtime engine: resolve / validate / deduct recipe stock.
/// Only active when EnableRecipeManagement is on.
/// </summary>
public interface IProductRecipeRuntimeService
{
    Task<bool> IsRecipeManagementEnabledAsync(int? branchId);

    /// <summary>
    /// Resolves how a sold product should affect stock.
    /// When recipe management is off, returns UseRecipeDeduction=false (caller keeps legacy path).
    /// </summary>
    Task<RecipeSaleResolution> ResolveForSaleAsync(
        int productId,
        decimal soldBaseQuantity,
        int businessId,
        int branchId);

    Task ValidateIngredientStockAsync(
        int businessId,
        int branchId,
        int warehouseId,
        IReadOnlyList<RecipeStockLine> ingredientLines);

    Task DeductIngredientStockAsync(
        int businessId,
        int branchId,
        int warehouseId,
        int saleInvoiceId,
        string invoiceNo,
        DateTime saleDate,
        IReadOnlyList<RecipeStockLine> ingredientLines);
}
