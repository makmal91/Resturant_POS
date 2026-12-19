using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Application.Product.Interfaces;
using POSSystem.Application.ProductRecipes.DTOs;
using POSSystem.Application.ProductRecipes.Interfaces;
using POSSystem.Application.Stock.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services;

public class ProductRecipeRuntimeService : IProductRecipeRuntimeService
{
    private readonly POSDbContext _db;
    private readonly IModuleSettingService _moduleSettings;
    private readonly IStockValidationService _stockValidation;
    private readonly IStockLedgerRepository _stockLedger;
    private readonly IProductRepository _productRepository;

    public ProductRecipeRuntimeService(
        POSDbContext db,
        IModuleSettingService moduleSettings,
        IStockValidationService stockValidation,
        IStockLedgerRepository stockLedger,
        IProductRepository productRepository)
    {
        _db = db;
        _moduleSettings = moduleSettings;
        _stockValidation = stockValidation;
        _stockLedger = stockLedger;
        _productRepository = productRepository;
    }

    public Task<bool> IsRecipeManagementEnabledAsync(int? branchId) =>
        _moduleSettings.GetBool(
            ModuleSettingKeys.Recipe,
            ModuleSettingKeys.RecipeSettings.EnableRecipeManagement,
            branchId);

    public async Task<RecipeSaleResolution> ResolveForSaleAsync(
        int productId, decimal soldBaseQuantity, int businessId, int branchId)
    {
        var result = new RecipeSaleResolution
        {
            UseRecipeDeduction = false,
            SoldProductId = productId,
            SoldBaseQuantity = soldBaseQuantity
        };

        // A package sells as one product but moves the stock of its components (works even when
        // recipe management is off; each component then follows its own rule).
        var packageResolution = await ResolvePackageAsync(productId, soldBaseQuantity, businessId, branchId);
        if (packageResolution != null)
            return packageResolution;

        if (!await IsRecipeManagementEnabledAsync(branchId > 0 ? branchId : null))
            return result;

        var product = await _db.Products.AsNoTracking()
            .Include(p => p.ProductTypeDefinition)
            .FirstOrDefaultAsync(p =>
                p.Id == productId && p.BusinessId == businessId && p.BranchId == branchId && !p.IsDeleted);

        if (product == null)
            return result;

        // User chose "track this item's own stock": the item itself moves stock, recipe is not used at sale.
        if (product.TrackStock == true)
            return result;

        // Service / non-stock type: no stock and no recipe, unless the user explicitly turned tracking off
        // (TrackStock == false), which lets a service use raw materials from its recipe.
        if (product.TrackStock == null &&
            (product.ProductTypeDefinition?.IsService == true ||
             product.ProductTypeDefinition is { IsStockItem: false }))
            return result;

        var recipeRequired = product.HasRecipe || product.ProductTypeDefinition?.IsRecipeRequired == true;
        if (!recipeRequired)
            return result;

        var recipe = await _db.ProductRecipes.AsNoTracking()
            .Include(r => r.Details).ThenInclude(d => d.RawMaterialProduct).ThenInclude(p => p!.Units)
            .Include(r => r.Details).ThenInclude(d => d.Unit)
            .Where(r =>
                r.ProductId == productId &&
                r.BusinessId == businessId &&
                r.BranchId == branchId &&
                r.IsActive)
            .OrderByDescending(r => r.Id)
            .FirstOrDefaultAsync();

        if (recipe == null || recipe.Details.Count == 0)
        {
            var allowWithout = await _moduleSettings.GetBool(
                ModuleSettingKeys.Recipe,
                ModuleSettingKeys.RecipeSettings.AllowSaleWithoutRecipe,
                branchId > 0 ? branchId : null);
            if (!allowWithout)
                throw new InvalidOperationException(
                    $"Recipe is required for '{product.ProductName}' but none is defined.");
            // Treat as normal finished product.
            return result;
        }

        var ingredientIds = recipe.Details.Select(d => d.RawMaterialProductId).Distinct().ToList();
        var costs = await _productRepository.GetCostPricesByIdsAsync(businessId, branchId, ingredientIds);

        var lines = new List<RecipeStockLine>();
        decimal cogs = 0;
        foreach (var d in recipe.Details)
        {
            // Quantity = raw-material base units consumed per 1 base unit of finished/recipe product.
            var rawBaseQty = soldBaseQuantity * d.Quantity;
            var baseUnitName = d.RawMaterialProduct?.Units?
                .FirstOrDefault(u => u.IsBaseUnit && !u.IsDeleted)?.UnitName ?? "base unit";

            lines.Add(new RecipeStockLine
            {
                ProductId = d.RawMaterialProductId,
                ProductName = d.RawMaterialProduct?.ProductName ?? $"Product #{d.RawMaterialProductId}",
                BaseQuantity = rawBaseQty,
                UnitId = d.UnitId,
                UnitQuantity = rawBaseQty,
                BaseUnitName = baseUnitName
            });

            if (costs.TryGetValue(d.RawMaterialProductId, out var unitCost))
                cogs += rawBaseQty * unitCost;
        }

        result.UseRecipeDeduction = true;
        result.IngredientLines = lines;
        result.RecipeCogs = Math.Round(cogs, 2, MidpointRounding.AwayFromZero);
        return result;
    }

    /// <summary>
    /// Expands a package into the stock lines of its components. Normal component -> its own stock;
    /// recipe component -> its raw materials. Returns null when the product is not a package.
    /// </summary>
    private async Task<RecipeSaleResolution?> ResolvePackageAsync(
        int packageProductId, decimal soldBaseQuantity, int businessId, int branchId)
    {
        var items = await _db.ProductPackageItems.AsNoTracking()
            .Where(i => i.PackageProductId == packageProductId &&
                        i.BusinessId == businessId && i.BranchId == branchId)
            .ToListAsync();
        if (items.Count == 0)
            return null;

        var componentIds = items.Select(i => i.ComponentProductId).Distinct().ToList();
        var components = await _db.Products.AsNoTracking()
            .Include(p => p.ProductTypeDefinition)
            .Include(p => p.Units)
            .Where(p => componentIds.Contains(p.Id) && p.BusinessId == businessId &&
                        p.BranchId == branchId && !p.IsDeleted)
            .ToDictionaryAsync(p => p.Id);
        var costs = await _productRepository.GetCostPricesByIdsAsync(businessId, branchId, componentIds);

        var lines = new List<RecipeStockLine>();
        decimal cogs = 0;

        foreach (var item in items)
        {
            if (!components.TryGetValue(item.ComponentProductId, out var component))
                throw new InvalidOperationException(
                    "A product in this package no longer exists. Please edit the package.");

            var qty = soldBaseQuantity * item.Quantity;

            // Recipe-based component: its raw materials go out.
            var sub = await ResolveForSaleAsync(component.Id, qty, businessId, branchId);
            if (sub.UseRecipeDeduction)
            {
                lines.AddRange(sub.IngredientLines);
                cogs += sub.RecipeCogs;
                continue;
            }

            // Component that keeps no stock of its own (and has no recipe): nothing to deduct.
            var skipsOwnStock = component.TrackStock.HasValue
                ? component.TrackStock.Value == false
                : component.ProductTypeDefinition?.IsService == true ||
                  component.ProductTypeDefinition?.IsStockItem == false;
            if (skipsOwnStock)
                continue;

            var baseUnit = component.Units.FirstOrDefault(u => u.IsBaseUnit && !u.IsDeleted);
            lines.Add(new RecipeStockLine
            {
                ProductId = component.Id,
                ProductName = component.ProductName,
                BaseQuantity = qty,
                UnitId = baseUnit?.Id,
                UnitQuantity = qty,
                BaseUnitName = baseUnit?.UnitName ?? "base unit"
            });

            if (costs.TryGetValue(component.Id, out var unitCost))
                cogs += qty * unitCost;
        }

        return new RecipeSaleResolution
        {
            UseRecipeDeduction = true,
            IsPackage = true,
            SoldProductId = packageProductId,
            SoldBaseQuantity = soldBaseQuantity,
            IngredientLines = lines,
            RecipeCogs = Math.Round(cogs, 2, MidpointRounding.AwayFromZero)
        };
    }

    public async Task ValidateIngredientStockAsync(
        int businessId, int branchId, int warehouseId, IReadOnlyList<RecipeStockLine> ingredientLines)
    {
        if (ingredientLines == null || ingredientLines.Count == 0)
            return;

        var allowNeg = await _moduleSettings.GetBool(
            ModuleSettingKeys.Recipe,
            ModuleSettingKeys.RecipeSettings.AllowNegativeStock,
            branchId > 0 ? branchId : null);
        if (allowNeg)
            return;

        var requirements = ingredientLines
            .GroupBy(l => l.ProductId)
            .Select(g => new StockRequirement
            {
                ProductId = g.Key,
                VariantId = null,
                BaseQuantity = g.Sum(x => x.BaseQuantity),
                ProductName = g.First().ProductName,
                BaseUnitName = g.First().BaseUnitName
            })
            .ToList();

        await _stockValidation.ValidateAvailabilityAsync(businessId, branchId, warehouseId, requirements);
    }

    public async Task DeductIngredientStockAsync(
        int businessId,
        int branchId,
        int warehouseId,
        int saleInvoiceId,
        string invoiceNo,
        DateTime saleDate,
        IReadOnlyList<RecipeStockLine> ingredientLines)
    {
        if (ingredientLines == null || ingredientLines.Count == 0)
            return;

        foreach (var line in ingredientLines)
        {
            await _stockLedger.AddAsync(new StockLedger
            {
                ProductId = line.ProductId,
                VariantId = line.VariantId,
                WarehouseId = warehouseId,
                Type = StockLedgerType.SaleEntry,
                ReferenceId = saleInvoiceId,
                QuantityInBaseUnit = -line.BaseQuantity,
                UnitId = line.UnitId,
                UnitQuantity = line.UnitQuantity,
                UnitPrice = 0,
                TotalAmount = 0,
                Date = saleDate,
                Remarks = $"Recipe deduct — Invoice: {invoiceNo}",
                BusinessId = businessId,
                BranchId = branchId
            });
        }

        await _stockLedger.SaveChangesAsync();
    }
}
