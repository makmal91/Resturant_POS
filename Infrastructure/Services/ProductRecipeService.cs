using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Application.ProductRecipes.DTOs;
using POSSystem.Application.ProductRecipes.Interfaces;
using POSSystem.Application.Stock.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services;

public class ProductRecipeService : IProductRecipeService
{
    private readonly POSDbContext _db;
    private readonly IModuleSettingService _moduleSettings;

    public ProductRecipeService(POSDbContext db, IModuleSettingService moduleSettings)
    {
        _db = db;
        _moduleSettings = moduleSettings;
    }

    public async Task<IReadOnlyList<ProductTypeDto>> GetProductTypesAsync()
    {
        var rows = await _db.ProductTypes.AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.Id)
            .ToListAsync();
        return rows.Select(MapType).ToList();
    }

    public async Task<ProductRecipeDto> CreateAsync(CreateProductRecipeDto dto)
    {
        await EnsureRecipeEnabledAsync(dto.BranchId);
        ValidateDetails(dto.Details);

        var product = await LoadProductWithTypeAsync(dto.ProductId, dto.BusinessId, dto.BranchId);
        EnsureRecipeAllowed(product);

        var hasActive = await _db.ProductRecipes.AnyAsync(r =>
            r.ProductId == dto.ProductId &&
            r.BusinessId == dto.BusinessId &&
            r.BranchId == dto.BranchId &&
            r.IsActive);
        if (hasActive && dto.IsActive)
            throw new InvalidOperationException("An active recipe already exists for this product.");

        await ValidateRawMaterialsAsync(dto.Details, dto.BusinessId, dto.BranchId);

        var recipe = new ProductRecipe
        {
            ProductId = dto.ProductId,
            Name = string.IsNullOrWhiteSpace(dto.Name) ? $"{product.ProductName} Recipe" : dto.Name.Trim(),
            IsActive = dto.IsActive,
            BusinessId = dto.BusinessId,
            BranchId = dto.BranchId,
            CreatedAt = DateTime.UtcNow,
            Details = dto.Details.Select(d => new ProductRecipeDetail
            {
                RawMaterialProductId = d.RawMaterialProductId,
                Quantity = d.Quantity,
                UnitId = d.UnitId is > 0 ? d.UnitId : null
            }).ToList()
        };

        _db.ProductRecipes.Add(recipe);
        await _db.SaveChangesAsync();
        return (await GetByProductIdAsync(dto.ProductId, dto.BusinessId, dto.BranchId))!;
    }

    public async Task<ProductRecipeDto> UpdateAsync(int id, UpdateProductRecipeDto dto)
    {
        await EnsureRecipeEnabledAsync(dto.BranchId);
        ValidateDetails(dto.Details);

        var recipe = await _db.ProductRecipes
            .Include(r => r.Details)
            .Include(r => r.Product).ThenInclude(p => p.ProductTypeDefinition)
            .FirstOrDefaultAsync(r =>
                r.Id == id && r.BusinessId == dto.BusinessId && r.BranchId == dto.BranchId)
            ?? throw new InvalidOperationException("Recipe not found.");

        EnsureRecipeAllowed(recipe.Product);

        if (dto.IsActive)
        {
            var otherActive = await _db.ProductRecipes.AnyAsync(r =>
                r.Id != id &&
                r.ProductId == recipe.ProductId &&
                r.BusinessId == dto.BusinessId &&
                r.BranchId == dto.BranchId &&
                r.IsActive);
            if (otherActive)
                throw new InvalidOperationException("Another active recipe already exists for this product.");
        }

        await ValidateRawMaterialsAsync(dto.Details, dto.BusinessId, dto.BranchId);

        recipe.Name = string.IsNullOrWhiteSpace(dto.Name) ? recipe.Name : dto.Name.Trim();
        recipe.IsActive = dto.IsActive;
        recipe.UpdatedAt = DateTime.UtcNow;

        _db.ProductRecipeDetails.RemoveRange(recipe.Details);
        recipe.Details = dto.Details.Select(d => new ProductRecipeDetail
        {
            RecipeId = recipe.Id,
            RawMaterialProductId = d.RawMaterialProductId,
            Quantity = d.Quantity,
            UnitId = d.UnitId is > 0 ? d.UnitId : null
        }).ToList();

        await _db.SaveChangesAsync();
        return (await GetByProductIdAsync(recipe.ProductId, dto.BusinessId, dto.BranchId))!;
    }

    public async Task<ProductRecipeDto?> GetByProductIdAsync(int productId, int businessId, int branchId)
    {
        var recipe = await _db.ProductRecipes.AsNoTracking()
            .Include(r => r.Product)
            .Include(r => r.Details).ThenInclude(d => d.RawMaterialProduct)
            .Include(r => r.Details).ThenInclude(d => d.Unit)
            .Where(r =>
                r.ProductId == productId &&
                r.BusinessId == businessId &&
                r.BranchId == branchId &&
                r.IsActive)
            .OrderByDescending(r => r.Id)
            .FirstOrDefaultAsync();

        return recipe == null ? null : MapRecipe(recipe);
    }

    public async Task DeleteAsync(int id, int businessId, int branchId)
    {
        await EnsureRecipeEnabledAsync(branchId);
        var recipe = await _db.ProductRecipes
            .Include(r => r.Details)
            .FirstOrDefaultAsync(r => r.Id == id && r.BusinessId == businessId && r.BranchId == branchId)
            ?? throw new InvalidOperationException("Recipe not found.");

        _db.ProductRecipeDetails.RemoveRange(recipe.Details);
        _db.ProductRecipes.Remove(recipe);
        await _db.SaveChangesAsync();
    }

    private async Task EnsureRecipeEnabledAsync(int branchId)
    {
        var on = await _moduleSettings.GetBool(
            ModuleSettingKeys.Recipe,
            ModuleSettingKeys.RecipeSettings.EnableRecipeManagement,
            branchId > 0 ? branchId : null);
        if (!on)
            throw new InvalidOperationException("Recipe Management is disabled. Enable it in Module Settings.");
    }

    private static void ValidateDetails(IReadOnlyList<SaveProductRecipeDetailDto> details)
    {
        if (details == null || details.Count == 0)
            throw new InvalidOperationException("Recipe must have at least one raw material line.");
        if (details.Any(d => d.RawMaterialProductId <= 0 || d.Quantity <= 0))
            throw new InvalidOperationException("Each recipe line requires a raw material and quantity > 0.");
    }

    private async Task<Product> LoadProductWithTypeAsync(int productId, int businessId, int branchId)
    {
        return await _db.Products
            .Include(p => p.ProductTypeDefinition)
            .FirstOrDefaultAsync(p =>
                p.Id == productId && p.BusinessId == businessId && p.BranchId == branchId && !p.IsDeleted)
            ?? throw new InvalidOperationException("Product not found.");
    }

    private static void EnsureRecipeAllowed(Product product)
    {
        if (product.HasRecipe)
            return;

        var type = product.ProductTypeDefinition;
        if (type == null || !type.IsRecipeRequired)
            throw new InvalidOperationException(
                "Recipes are only allowed when the product has Has Recipe enabled (or RecipeItem type).");
    }

    private async Task ValidateRawMaterialsAsync(
        IReadOnlyList<SaveProductRecipeDetailDto> details, int businessId, int branchId)
    {
        var ids = details.Select(d => d.RawMaterialProductId).Distinct().ToList();
        var materials = await _db.Products
            .Include(p => p.ProductTypeDefinition)
            .Where(p => ids.Contains(p.Id) && p.BusinessId == businessId && p.BranchId == branchId && !p.IsDeleted)
            .ToListAsync();

        foreach (var id in ids)
        {
            var m = materials.FirstOrDefault(x => x.Id == id)
                ?? throw new InvalidOperationException($"Raw material product {id} not found.");
            var code = m.ProductTypeDefinition?.Code ?? string.Empty;
            if (!string.Equals(code, "RawMaterial", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Product '{m.ProductName}' must be ProductType RawMaterial.");
        }
    }

    private static ProductTypeDto MapType(ProductTypeDefinition t) => new()
    {
        Id = t.Id,
        Name = t.Name,
        Code = t.Code,
        AllowDirectSale = t.AllowDirectSale,
        AllowPurchase = t.AllowPurchase,
        IsStockItem = t.IsStockItem,
        IsRecipeRequired = t.IsRecipeRequired,
        IsBatchRequired = t.IsBatchRequired,
        IsService = t.IsService
    };

    private static ProductRecipeDto MapRecipe(ProductRecipe r) => new()
    {
        Id = r.Id,
        ProductId = r.ProductId,
        ProductName = r.Product?.ProductName ?? string.Empty,
        Name = r.Name,
        IsActive = r.IsActive,
        BranchId = r.BranchId,
        Details = r.Details.Select(d => new ProductRecipeDetailDto
        {
            Id = d.Id,
            RawMaterialProductId = d.RawMaterialProductId,
            RawMaterialName = d.RawMaterialProduct?.ProductName ?? string.Empty,
            RawMaterialCode = d.RawMaterialProduct?.ProductCode ?? string.Empty,
            Quantity = d.Quantity,
            UnitId = d.UnitId,
            UnitName = d.Unit?.UnitName
        }).ToList()
    };
}
