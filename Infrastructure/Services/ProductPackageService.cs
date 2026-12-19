using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Common.DTOs;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Application.Product.DTOs;
using POSSystem.Application.Product.Interfaces;
using POSSystem.Application.ProductPackages.DTOs;
using POSSystem.Application.ProductPackages.Interfaces;
using POSSystem.Application.Unit.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services;

public class ProductPackageService : IProductPackageService
{
    private const string PackageTypeCode = "Package";

    private readonly POSDbContext _db;
    private readonly IProductService _products;
    private readonly IUnitRepository _units;
    private readonly IModuleSettingService _moduleSettings;

    public ProductPackageService(
        POSDbContext db, IProductService products, IUnitRepository units, IModuleSettingService moduleSettings)
    {
        _db = db;
        _products = products;
        _units = units;
        _moduleSettings = moduleSettings;
    }

    private async Task EnsurePackagesEnabledAsync(int branchId)
    {
        var on = await _moduleSettings.GetBool(
            ModuleSettingKeys.Product,
            ModuleSettingKeys.ProductSettings.EnablePackages,
            branchId > 0 ? branchId : null);
        if (!on)
            throw new InvalidOperationException("Packages are not enabled. Enable them in Module Settings.");
    }

    public async Task<PackageListResultDto> GetPagedAsync(int businessId, int branchId, PagedListQueryDto query)
    {
        await EnsurePackagesEnabledAsync(branchId);
        var (page, pageSize) = query.Normalize();
        var q = _db.Products.AsNoTracking()
            .Where(p => p.BusinessId == businessId && p.BranchId == branchId && !p.IsDeleted &&
                        p.ProductTypeDefinition != null && p.ProductTypeDefinition.Code == PackageTypeCode);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(p => p.ProductName.Contains(term) || p.ProductCode.Contains(term));
        }

        var desc = query.IsDescending();
        q = (query.SortBy?.ToLowerInvariant()) switch
        {
            "name" => desc ? q.OrderByDescending(p => p.ProductName) : q.OrderBy(p => p.ProductName),
            "code" => desc ? q.OrderByDescending(p => p.ProductCode) : q.OrderBy(p => p.ProductCode),
            "sellingprice" => desc ? q.OrderByDescending(p => p.SellingPrice) : q.OrderBy(p => p.SellingPrice),
            "isactive" => desc ? q.OrderByDescending(p => p.Status) : q.OrderBy(p => p.Status),
            _ => q.OrderByDescending(p => p.Id)
        };

        var total = await q.CountAsync();
        var rows = await q.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new PackageListItemDto
            {
                Id = p.Id,
                Name = p.ProductName,
                Code = p.ProductCode,
                CategoryName = p.Category.Name,
                SellingPrice = p.SellingPrice,
                IsActive = p.Status,
                ItemCount = _db.ProductPackageItems.Count(i => i.PackageProductId == p.Id)
            }).ToListAsync();

        return new PackageListResultDto
        {
            Packages = rows,
            TotalRecords = total,
            TotalPages = (int)Math.Ceiling(total / (double)pageSize),
            CurrentPage = page
        };
    }

    public async Task<PackageDto?> GetByIdAsync(int id, int businessId, int branchId)
    {
        await EnsurePackagesEnabledAsync(branchId);
        var product = await LoadPackageProductAsync(id, businessId, branchId, asNoTracking: true);
        return product == null ? null : await MapAsync(product);
    }

    public async Task<IReadOnlyList<PackageComponentOptionDto>> GetComponentOptionsAsync(int businessId, int branchId)
    {
        await EnsurePackagesEnabledAsync(branchId);
        var rows = await _db.Products.AsNoTracking()
            .Include(p => p.Units)
            .Where(p => p.BusinessId == businessId && p.BranchId == branchId && !p.IsDeleted && p.Status &&
                        (p.ProductTypeDefinition == null || p.ProductTypeDefinition.Code != PackageTypeCode))
            .OrderBy(p => p.ProductName)
            .ToListAsync();

        return rows.Select(p =>
        {
            var units = p.Units.Where(u => !u.IsDeleted)
                .OrderByDescending(u => u.IsBaseUnit).ThenBy(u => u.ConversionFactor).ToList();
            return new PackageComponentOptionDto
            {
                Id = p.Id,
                ProductName = p.ProductName,
                ProductCode = p.ProductCode,
                BaseUnitName = units.FirstOrDefault(u => u.IsBaseUnit)?.UnitName ?? string.Empty,
                SellingPrice = p.SellingPrice,
                CostPrice = p.CostPrice,
                Units = units.Select(u => new PackageComponentUnitDto
                {
                    Id = u.Id,
                    UnitName = u.UnitName,
                    ConversionFactor = u.ConversionFactor,
                    IsBaseUnit = u.IsBaseUnit
                }).ToList()
            };
        }).ToList();
    }

    public async Task<PackageDto> CreateAsync(SavePackageDto dto)
    {
        await EnsurePackagesEnabledAsync(dto.BranchId);
        Validate(dto);
        var lines = await ToBaseLinesAsync(dto);
        var packageType = await GetPackageTypeAsync();
        var masterUnit = await ResolveMasterUnitAsync(dto.BusinessId, dto.BranchId);
        var cost = await ComputeCostAsync(lines);

        var created = await _products.CreateProductAsync(new CreateProductDto
        {
            BusinessId = dto.BusinessId,
            BranchId = dto.BranchId,
            ProductName = dto.Name.Trim(),
            ProductCode = dto.Code?.Trim() ?? string.Empty,
            Description = dto.Description?.Trim() ?? string.Empty,
            CategoryId = dto.CategoryId,
            Status = dto.IsActive,
            CostPrice = cost,
            SellingPrice = dto.SellingPrice,
            WholesalePrice = dto.SellingPrice,
            UseAutoUnitPricing = false,
            ProductTypeId = packageType.Id,
            TrackStock = false,
            Units = new List<ProductUnitWriteDto>
            {
                new()
                {
                    UnitId = masterUnit.Id,
                    UnitName = masterUnit.Name,
                    ConversionFactor = 1,
                    IsBaseUnit = true,
                    IsDefaultSaleUnit = true,
                    CostPrice = cost,
                    SellingPrice = dto.SellingPrice,
                    WholesalePrice = dto.SellingPrice
                }
            }
        });

        await ReplaceItemsAsync(created.Id, dto.BusinessId, dto.BranchId, lines);
        await _db.SaveChangesAsync();
        return (await GetByIdAsync(created.Id, dto.BusinessId, dto.BranchId))!;
    }

    public async Task<PackageDto> UpdateAsync(int id, SavePackageDto dto)
    {
        await EnsurePackagesEnabledAsync(dto.BranchId);
        Validate(dto);
        var product = await LoadPackageProductAsync(id, dto.BusinessId, dto.BranchId, asNoTracking: false)
            ?? throw new InvalidOperationException("Package not found.");
        var lines = await ToBaseLinesAsync(dto, id);
        var cost = await ComputeCostAsync(lines);

        var code = string.IsNullOrWhiteSpace(dto.Code) ? product.ProductCode : dto.Code.Trim();
        if (!string.Equals(code, product.ProductCode, StringComparison.OrdinalIgnoreCase) &&
            await _db.Products.AnyAsync(p => p.Id != id && p.BusinessId == dto.BusinessId &&
                                             p.BranchId == dto.BranchId && !p.IsDeleted && p.ProductCode == code))
            throw new InvalidOperationException("Package code must be unique within the branch.");

        var categoryOk = await _db.MenuCategories.AnyAsync(c =>
            c.Id == dto.CategoryId && c.BusinessId == dto.BusinessId && c.BranchId == dto.BranchId && !c.IsDeleted);
        if (!categoryOk)
            throw new InvalidOperationException("Select a valid category.");

        product.ProductName = dto.Name.Trim();
        product.ProductCode = code;
        product.Description = dto.Description?.Trim() ?? string.Empty;
        product.CategoryId = dto.CategoryId;
        product.Status = dto.IsActive;
        product.CostPrice = cost;
        product.SellingPrice = dto.SellingPrice;
        product.WholesalePrice = dto.SellingPrice;
        product.TrackStock = false;

        // Prices live on the base unit too (unit price wins at sale time), so keep it in step.
        foreach (var unit in product.Units.Where(u => !u.IsDeleted && u.IsBaseUnit))
        {
            unit.CostPrice = cost;
            unit.SellingPrice = dto.SellingPrice;
            unit.WholesalePrice = dto.SellingPrice;
            unit.IsPriceOverridden = true;
        }

        await ReplaceItemsAsync(id, dto.BusinessId, dto.BranchId, lines);
        await _db.SaveChangesAsync();
        return (await GetByIdAsync(id, dto.BusinessId, dto.BranchId))!;
    }

    public async Task DeleteAsync(int id, int businessId, int branchId)
    {
        await EnsurePackagesEnabledAsync(branchId);
        var product = await LoadPackageProductAsync(id, businessId, branchId, asNoTracking: false)
            ?? throw new InvalidOperationException("Package not found.");

        var items = await _db.ProductPackageItems
            .Where(i => i.PackageProductId == id && i.BusinessId == businessId && i.BranchId == branchId)
            .ToListAsync();
        _db.ProductPackageItems.RemoveRange(items);
        _db.Products.Remove(product); // soft delete via the DbContext audit rules
        await _db.SaveChangesAsync();
    }

    // ---- helpers ----

    private static void Validate(SavePackageDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new InvalidOperationException("Package name is required.");
        if (dto.BranchId <= 0)
            throw new InvalidOperationException("BranchId is required.");
        if (dto.CategoryId <= 0)
            throw new InvalidOperationException("Select a category.");
        if (dto.SellingPrice < 0)
            throw new InvalidOperationException("Selling price cannot be negative.");
        if (dto.Items == null || dto.Items.Count == 0)
            throw new InvalidOperationException("A package needs at least one component.");
        if (dto.Items.Any(i => i.ComponentProductId <= 0 || i.Quantity <= 0))
            throw new InvalidOperationException("Each component needs a product and a quantity greater than 0.");
    }

    private sealed record BaseLine(int ComponentProductId, decimal Quantity);

    /// <summary>Validates the components and converts every quantity to the component's base unit.</summary>
    private async Task<List<BaseLine>> ToBaseLinesAsync(SavePackageDto dto, int? packageId = null)
    {
        var ids = dto.Items.Select(i => i.ComponentProductId).Distinct().ToList();
        if (packageId.HasValue && ids.Contains(packageId.Value))
            throw new InvalidOperationException("A package cannot contain itself.");

        var products = await _db.Products.Include(p => p.ProductTypeDefinition).Include(p => p.Units)
            .Where(p => ids.Contains(p.Id) && p.BusinessId == dto.BusinessId && p.BranchId == dto.BranchId && !p.IsDeleted)
            .ToListAsync();

        var result = new List<BaseLine>();
        foreach (var item in dto.Items)
        {
            var p = products.FirstOrDefault(x => x.Id == item.ComponentProductId)
                ?? throw new InvalidOperationException($"Component product {item.ComponentProductId} not found.");
            if (string.Equals(p.ProductTypeDefinition?.Code, PackageTypeCode, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"'{p.ProductName}' is a package; a package cannot contain another package.");

            var units = p.Units.Where(u => !u.IsDeleted).ToList();
            var chosen = item.UnitId is > 0 ? units.FirstOrDefault(u => u.Id == item.UnitId) : null;
            if (item.UnitId is > 0 && chosen == null)
                throw new InvalidOperationException($"Selected unit does not belong to '{p.ProductName}'.");

            var factor = chosen == null || chosen.ConversionFactor <= 0 ? 1m : chosen.ConversionFactor;
            result.Add(new BaseLine(p.Id, Math.Round(item.Quantity * factor, 6, MidpointRounding.AwayFromZero)));
        }

        // Same product added twice: merge into one line.
        return result.GroupBy(l => l.ComponentProductId)
            .Select(g => new BaseLine(g.Key, g.Sum(l => l.Quantity))).ToList();
    }

    private async Task<decimal> ComputeCostAsync(List<BaseLine> lines)
    {
        var ids = lines.Select(l => l.ComponentProductId).ToList();
        var costs = await _db.Products.AsNoTracking().Where(p => ids.Contains(p.Id))
            .Select(p => new { p.Id, p.CostPrice }).ToDictionaryAsync(x => x.Id, x => x.CostPrice);
        var total = lines.Sum(l => l.Quantity * (costs.TryGetValue(l.ComponentProductId, out var c) ? c : 0m));
        return Math.Round(total, 2, MidpointRounding.AwayFromZero);
    }

    private async Task ReplaceItemsAsync(int packageId, int businessId, int branchId, List<BaseLine> lines)
    {
        var existing = await _db.ProductPackageItems
            .Where(i => i.PackageProductId == packageId && i.BusinessId == businessId && i.BranchId == branchId)
            .ToListAsync();
        _db.ProductPackageItems.RemoveRange(existing);

        foreach (var l in lines)
        {
            _db.ProductPackageItems.Add(new ProductPackageItem
            {
                PackageProductId = packageId,
                ComponentProductId = l.ComponentProductId,
                Quantity = l.Quantity,
                BusinessId = businessId,
                BranchId = branchId
            });
        }
    }

    private async Task<ProductTypeDefinition> GetPackageTypeAsync() =>
        await _db.ProductTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Code == PackageTypeCode && t.IsActive)
        ?? throw new InvalidOperationException("Product type 'Package' is missing. Restart the API to create it.");

    private async Task<MeasurementUnit> ResolveMasterUnitAsync(int businessId, int branchId)
    {
        var masters = await _units.GetAllAsync(businessId, branchId, status: true);
        return masters.FirstOrDefault(u => string.Equals(u.Name.Trim(), "Piece", StringComparison.OrdinalIgnoreCase))
            ?? masters.FirstOrDefault()
            ?? throw new InvalidOperationException("No measurement units found. Create a base unit in unit master first.");
    }

    private Task<Product?> LoadPackageProductAsync(int id, int businessId, int branchId, bool asNoTracking)
    {
        var q = _db.Products
            .Include(p => p.Category)
            .Include(p => p.Units)
            .Where(p => p.Id == id && p.BusinessId == businessId && p.BranchId == branchId && !p.IsDeleted &&
                        p.ProductTypeDefinition != null && p.ProductTypeDefinition.Code == PackageTypeCode);
        if (asNoTracking) q = q.AsNoTracking();
        return q.FirstOrDefaultAsync();
    }

    private async Task<PackageDto> MapAsync(Product p)
    {
        var items = await _db.ProductPackageItems.AsNoTracking()
            .Include(i => i.ComponentProduct).ThenInclude(c => c.Units)
            .Include(i => i.ComponentProduct).ThenInclude(c => c.ProductTypeDefinition)
            .Where(i => i.PackageProductId == p.Id && i.BusinessId == p.BusinessId && i.BranchId == p.BranchId)
            .OrderBy(i => i.Id)
            .ToListAsync();

        return new PackageDto
        {
            Id = p.Id,
            Name = p.ProductName,
            Code = p.ProductCode,
            Description = p.Description ?? string.Empty,
            CategoryId = p.CategoryId,
            CategoryName = p.Category?.Name ?? string.Empty,
            SellingPrice = p.SellingPrice,
            CostPrice = p.CostPrice,
            IsActive = p.Status,
            BranchId = p.BranchId,
            Items = items.Select(i => new PackageItemDto
            {
                Id = i.Id,
                ComponentProductId = i.ComponentProductId,
                ComponentName = i.ComponentProduct.ProductName,
                ComponentCode = i.ComponentProduct.ProductCode,
                Quantity = i.Quantity,
                BaseUnitName = i.ComponentProduct.Units.FirstOrDefault(u => !u.IsDeleted && u.IsBaseUnit)?.UnitName ?? string.Empty,
                ComponentTracksStock = TracksOwnStock(i.ComponentProduct)
            }).ToList()
        };
    }

    private static bool TracksOwnStock(Product p) =>
        p.TrackStock ?? (p.ProductTypeDefinition?.IsService != true &&
                         p.ProductTypeDefinition?.IsStockItem != false &&
                         !p.HasRecipe && p.ProductTypeDefinition?.IsRecipeRequired != true);
}
