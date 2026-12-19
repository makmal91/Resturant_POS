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

        await ValidateRawMaterialsAsync(dto.ProductId, dto.Details, dto.BusinessId, dto.BranchId);
        var lines = await ToBaseUnitLinesAsync(dto.Details, dto.BusinessId, dto.BranchId);

        var recipe = new ProductRecipe
        {
            ProductId = dto.ProductId,
            Name = string.IsNullOrWhiteSpace(dto.Name) ? $"{product.ProductName} Recipe" : dto.Name.Trim(),
            IsActive = dto.IsActive,
            BusinessId = dto.BusinessId,
            BranchId = dto.BranchId,
            CreatedAt = DateTime.UtcNow,
            Details = lines.Select(d => new ProductRecipeDetail
            {
                RawMaterialProductId = d.RawMaterialProductId,
                Quantity = d.Quantity,
                UnitId = d.UnitId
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

        await ValidateRawMaterialsAsync(recipe.ProductId, dto.Details, dto.BusinessId, dto.BranchId);
        var lines = await ToBaseUnitLinesAsync(dto.Details, dto.BusinessId, dto.BranchId);

        recipe.Name = string.IsNullOrWhiteSpace(dto.Name) ? recipe.Name : dto.Name.Trim();
        recipe.IsActive = dto.IsActive;
        recipe.UpdatedAt = DateTime.UtcNow;

        _db.ProductRecipeDetails.RemoveRange(recipe.Details);
        recipe.Details = lines.Select(d => new ProductRecipeDetail
        {
            RecipeId = recipe.Id,
            RawMaterialProductId = d.RawMaterialProductId,
            Quantity = d.Quantity,
            UnitId = d.UnitId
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

    public async Task<ProductRecipeDto?> GetByIdAsync(int id, int businessId, int branchId)
    {
        var recipe = await _db.ProductRecipes.AsNoTracking()
            .Include(r => r.Product)
            .Include(r => r.Details).ThenInclude(d => d.RawMaterialProduct)
            .Include(r => r.Details).ThenInclude(d => d.Unit)
            .FirstOrDefaultAsync(r => r.Id == id && r.BusinessId == businessId && r.BranchId == branchId);
        return recipe == null ? null : MapRecipe(recipe);
    }

    public async Task<RecipeListResultDto> GetPagedAsync(
        int businessId, int branchId, POSSystem.Application.Common.DTOs.PagedListQueryDto query)
    {
        var (page, pageSize) = query.Normalize();
        var q = _db.ProductRecipes.AsNoTracking()
            .Where(r => r.BusinessId == businessId && r.BranchId == branchId && !r.Product.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(r => r.Name.Contains(term) || r.Product.ProductName.Contains(term) ||
                             r.Product.ProductCode.Contains(term));
        }

        var desc = query.IsDescending();
        q = (query.SortBy?.ToLowerInvariant()) switch
        {
            "name" => desc ? q.OrderByDescending(r => r.Name) : q.OrderBy(r => r.Name),
            "isactive" => desc ? q.OrderByDescending(r => r.IsActive) : q.OrderBy(r => r.IsActive),
            "linecount" => desc ? q.OrderByDescending(r => r.Details.Count) : q.OrderBy(r => r.Details.Count),
            "productname" => desc ? q.OrderByDescending(r => r.Product.ProductName) : q.OrderBy(r => r.Product.ProductName),
            _ => q.OrderByDescending(r => r.Id)
        };

        var total = await q.CountAsync();
        var rows = await q.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new RecipeListItemDto
            {
                Id = r.Id,
                ProductId = r.ProductId,
                ProductName = r.Product.ProductName,
                ProductCode = r.Product.ProductCode,
                Name = r.Name,
                IsActive = r.IsActive,
                LineCount = r.Details.Count
            }).ToListAsync();

        return new RecipeListResultDto
        {
            Recipes = rows,
            TotalRecords = total,
            TotalPages = (int)Math.Ceiling(total / (double)pageSize),
            CurrentPage = page
        };
    }

    public async Task<IReadOnlyList<RecipeRawMaterialDto>> GetRawMaterialsAsync(int businessId, int branchId)
    {
        var rows = await _db.Products.AsNoTracking()
            .Include(p => p.Units)
            .Include(p => p.ProductTypeDefinition)
            .Where(p => p.BusinessId == businessId && p.BranchId == branchId && !p.IsDeleted)
            .OrderBy(p => p.ProductName)
            .ToListAsync();
        rows = rows.Where(CanBeRawMaterial).ToList();

        return rows.Select(p =>
        {
            var units = p.Units.Where(u => !u.IsDeleted)
                .OrderByDescending(u => u.IsBaseUnit).ThenBy(u => u.ConversionFactor).ToList();
            return new RecipeRawMaterialDto
            {
                Id = p.Id,
                ProductName = p.ProductName,
                ProductCode = p.ProductCode,
                BaseUnitName = units.FirstOrDefault(u => u.IsBaseUnit)?.UnitName ?? string.Empty,
                Units = units.Select(u => new RecipeRawMaterialUnitDto
                {
                    Id = u.Id,
                    UnitName = u.UnitName,
                    ConversionFactor = u.ConversionFactor,
                    IsBaseUnit = u.IsBaseUnit
                }).ToList()
            };
        }).ToList();
    }

    /// <summary>
    /// Recipes are always stored and consumed in the raw material's BASE unit.
    /// A line entered in another unit (e.g. 0.5 Kg) is converted here (500 g) and stored against the base unit.
    /// </summary>
    private async Task<List<SaveProductRecipeDetailDto>> ToBaseUnitLinesAsync(
        IReadOnlyList<SaveProductRecipeDetailDto> details, int businessId, int branchId)
    {
        var ids = details.Select(d => d.RawMaterialProductId).Distinct().ToList();
        var units = await _db.ProductUnits.AsNoTracking()
            .Where(u => ids.Contains(u.ProductId) && u.BusinessId == businessId && u.BranchId == branchId && !u.IsDeleted)
            .ToListAsync();

        var result = new List<SaveProductRecipeDetailDto>();
        foreach (var d in details)
        {
            var mine = units.Where(u => u.ProductId == d.RawMaterialProductId).ToList();
            var baseUnit = mine.FirstOrDefault(u => u.IsBaseUnit);
            var chosen = d.UnitId is > 0 ? mine.FirstOrDefault(u => u.Id == d.UnitId) : null;
            if (d.UnitId is > 0 && chosen == null)
                throw new InvalidOperationException("Selected unit does not belong to the raw material.");

            var factor = chosen == null || chosen.ConversionFactor <= 0 ? 1m : chosen.ConversionFactor;
            result.Add(new SaveProductRecipeDetailDto
            {
                RawMaterialProductId = d.RawMaterialProductId,
                Quantity = Math.Round(d.Quantity * factor, 6, MidpointRounding.AwayFromZero),
                UnitId = baseUnit?.Id
            });
        }
        return result;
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

    /// <summary>
    /// A product can be used as a raw material when selling/using it moves its own stock:
    /// Raw Material type, or TrackStock = true, or (not chosen yet) a plain stock item
    /// that is not a service and not itself made from a recipe.
    /// </summary>
    private static bool CanBeRawMaterial(Product p)
    {
        var type = p.ProductTypeDefinition;
        if (string.Equals(type?.Code, "RawMaterial", StringComparison.OrdinalIgnoreCase))
            return p.TrackStock != false;
        if (p.TrackStock.HasValue)
            return p.TrackStock.Value && type?.IsService != true;
        return type?.IsService != true && type?.IsStockItem != false &&
               !p.HasRecipe && type?.IsRecipeRequired != true;
    }

    private async Task ValidateRawMaterialsAsync(
        int recipeProductId, IReadOnlyList<SaveProductRecipeDetailDto> details, int businessId, int branchId)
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
            if (id == recipeProductId)
                throw new InvalidOperationException($"'{m.ProductName}' cannot be a raw material of its own recipe.");
            if (!CanBeRawMaterial(m))
                throw new InvalidOperationException(
                    $"Product '{m.ProductName}' cannot be used as a raw material (it must keep its own stock).");
        }

        // Loop check: follow the recipes of the chosen materials; they must never lead back to this product.
        var seen = new HashSet<int>();
        var queue = new Queue<int>(ids);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (!seen.Add(current))
                continue;

            var children = await _db.ProductRecipes.AsNoTracking()
                .Where(r => r.ProductId == current && r.BusinessId == businessId && r.BranchId == branchId && r.IsActive)
                .SelectMany(r => r.Details.Select(d => d.RawMaterialProductId))
                .ToListAsync();

            foreach (var child in children)
            {
                if (child == recipeProductId)
                    throw new InvalidOperationException(
                        "This recipe would loop back to the product itself (A uses B and B uses A).");
                queue.Enqueue(child);
            }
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
