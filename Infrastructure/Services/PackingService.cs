using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Common.DTOs;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Application.Packing.DTOs;
using POSSystem.Application.Packing.Interfaces;
using POSSystem.Application.Product.Interfaces;
using POSSystem.Application.Stock.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;
using ProductEntity = POSSystem.Domain.Product;

namespace POSSystem.Infrastructure.Services;

public class PackingService : IPackingService
{
    private const string PackageTypeCode = "Package";

    private readonly POSDbContext _db;
    private readonly IModuleSettingService _moduleSettings;
    private readonly IStockLedgerRepository _stockLedger;
    private readonly IStockValidationService _stockValidation;
    private readonly IProductRepository _productRepository;

    public PackingService(
        POSDbContext db,
        IModuleSettingService moduleSettings,
        IStockLedgerRepository stockLedger,
        IStockValidationService stockValidation,
        IProductRepository productRepository)
    {
        _db = db;
        _moduleSettings = moduleSettings;
        _stockLedger = stockLedger;
        _stockValidation = stockValidation;
        _productRepository = productRepository;
    }

    private async Task EnsureEnabledAsync(int branchId)
    {
        var on = await _moduleSettings.GetBool(
            ModuleSettingKeys.Product,
            ModuleSettingKeys.ProductSettings.EnablePacking,
            branchId > 0 ? branchId : null);
        if (!on)
            throw new InvalidOperationException("Packing is not enabled. Enable it in Module Settings.");
    }

    public async Task<PackingListResultDto> GetPagedAsync(int businessId, int branchId, PagedListQueryDto query)
    {
        await EnsureEnabledAsync(branchId);
        var (page, pageSize) = query.Normalize();

        var q = _db.PackingEntries.AsNoTracking()
            .Where(e => e.BusinessId == businessId && e.BranchId == branchId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(e => e.PackingNo.Contains(term) || e.Product.ProductName.Contains(term));
        }

        var desc = query.IsDescending();
        q = (query.SortBy?.ToLowerInvariant()) switch
        {
            "packingno" => desc ? q.OrderByDescending(e => e.PackingNo) : q.OrderBy(e => e.PackingNo),
            "product" => desc ? q.OrderByDescending(e => e.Product.ProductName) : q.OrderBy(e => e.Product.ProductName),
            "quantity" => desc ? q.OrderByDescending(e => e.Quantity) : q.OrderBy(e => e.Quantity),
            "totalcost" => desc ? q.OrderByDescending(e => e.TotalCost) : q.OrderBy(e => e.TotalCost),
            "packingdate" => desc ? q.OrderByDescending(e => e.PackingDate) : q.OrderBy(e => e.PackingDate),
            _ => q.OrderByDescending(e => e.PackingDate).ThenByDescending(e => e.Id)
        };

        var total = await q.CountAsync();
        var rows = await q.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(e => new PackingListItemDto
            {
                Id = e.Id,
                PackingNo = e.PackingNo,
                ProductId = e.ProductId,
                ProductName = e.Product.ProductName,
                WarehouseId = e.WarehouseId,
                WarehouseName = e.Warehouse.Name,
                Quantity = e.Quantity,
                BaseUnitName = e.Product.Units.Where(u => u.IsBaseUnit && !u.IsDeleted)
                    .Select(u => u.UnitName).FirstOrDefault() ?? string.Empty,
                UnitCost = e.UnitCost,
                TotalCost = e.TotalCost,
                PackingDate = e.PackingDate,
                IsCancelled = e.IsCancelled
            }).ToListAsync();

        return new PackingListResultDto
        {
            Packings = rows,
            TotalRecords = total,
            TotalPages = (int)Math.Ceiling(total / (double)pageSize),
            CurrentPage = page
        };
    }

    public async Task<PackingDto?> GetByIdAsync(int id, int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);
        var e = await _db.PackingEntries.AsNoTracking()
            .Include(x => x.Product).ThenInclude(p => p.Units)
            .Include(x => x.Warehouse)
            .FirstOrDefaultAsync(x => x.Id == id && x.BusinessId == businessId && x.BranchId == branchId);
        if (e == null)
            return null;

        var outRows = await _db.StockLedgerEntries.AsNoTracking()
            .Include(l => l.Product).ThenInclude(p => p.Units)
            .Where(l => l.ReferenceId == id && l.Type == StockLedgerType.ProductionOut &&
                        l.BusinessId == businessId && l.BranchId == branchId)
            .ToListAsync();

        var materials = outRows.Select(l =>
        {
            var qty = -l.QuantityInBaseUnit;
            return new PackingMaterialDto
            {
                ProductId = l.ProductId,
                ProductName = l.Product.ProductName,
                BaseUnitName = BaseUnitName(l.Product),
                QuantityPerPack = e.Quantity > 0 ? qty / e.Quantity : 0,
                TotalQuantity = qty,
                UnitCost = l.UnitPrice,
                TotalCost = l.TotalAmount
            };
        }).ToList();

        return new PackingDto
        {
            Id = e.Id,
            PackingNo = e.PackingNo,
            ProductId = e.ProductId,
            ProductName = e.Product.ProductName,
            WarehouseId = e.WarehouseId,
            WarehouseName = e.Warehouse.Name,
            Quantity = e.Quantity,
            BaseUnitName = BaseUnitName(e.Product),
            UnitCost = e.UnitCost,
            TotalCost = e.TotalCost,
            PackingDate = e.PackingDate,
            IsCancelled = e.IsCancelled,
            Remarks = e.Remarks,
            Materials = materials
        };
    }

    public async Task<IReadOnlyList<PackableProductDto>> GetPackableProductsAsync(int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);

        var products = await _db.Products.AsNoTracking()
            .Include(p => p.Units)
            .Where(p => p.BusinessId == businessId && p.BranchId == branchId && !p.IsDeleted && p.Status &&
                        p.TrackStock == true && p.MakeByPacking &&
                        (p.ProductTypeDefinition == null || p.ProductTypeDefinition.Code != PackageTypeCode))
            .OrderBy(p => p.ProductName)
            .ToListAsync();

        // Recipes only pre-fill the form; a product without one can still be packed by typing the materials.
        var productIds = products.Select(p => p.Id).ToList();
        var recipes = await _db.ProductRecipes.AsNoTracking()
            .Include(r => r.Details).ThenInclude(d => d.RawMaterialProduct).ThenInclude(p => p.Units)
            .Where(r => productIds.Contains(r.ProductId) && r.BusinessId == businessId &&
                        r.BranchId == branchId && r.IsActive && r.Details.Any())
            .OrderByDescending(r => r.Id)
            .ToListAsync();
        var latestRecipe = recipes.GroupBy(r => r.ProductId).ToDictionary(g => g.Key, g => g.First());

        var costs = await _productRepository.GetCostPricesByIdsAsync(
            businessId, branchId,
            latestRecipe.Values.SelectMany(r => r.Details.Select(d => d.RawMaterialProductId)).Distinct());

        return products.Select(p => new PackableProductDto
        {
            Id = p.Id,
            ProductName = p.ProductName,
            ProductCode = p.ProductCode,
            BaseUnitName = BaseUnitName(p),
            Materials = latestRecipe.TryGetValue(p.Id, out var r)
                ? r.Details.Select(d =>
                {
                    var cost = costs.TryGetValue(d.RawMaterialProductId, out var c) ? c : 0m;
                    return new PackingMaterialDto
                    {
                        ProductId = d.RawMaterialProductId,
                        ProductName = d.RawMaterialProduct.ProductName,
                        BaseUnitName = BaseUnitName(d.RawMaterialProduct),
                        QuantityPerPack = d.Quantity,
                        TotalQuantity = d.Quantity,
                        UnitCost = cost,
                        TotalCost = Math.Round(d.Quantity * cost, 2, MidpointRounding.AwayFromZero)
                    };
                }).ToList()
                : new List<PackingMaterialDto>()
        }).ToList();
    }

    public async Task<IReadOnlyList<PackingMaterialOptionDto>> GetMaterialOptionsAsync(int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);

        var rows = await _db.Products.AsNoTracking()
            .Include(p => p.Units)
            .Where(p => p.BusinessId == businessId && p.BranchId == branchId && !p.IsDeleted && p.Status &&
                        p.TrackStock != false &&
                        (p.ProductTypeDefinition == null ||
                         (p.ProductTypeDefinition.Code != PackageTypeCode && !p.ProductTypeDefinition.IsService)))
            .OrderBy(p => p.ProductName)
            .ToListAsync();

        return rows.Select(p =>
        {
            var units = p.Units.Where(u => !u.IsDeleted)
                .OrderByDescending(u => u.IsBaseUnit).ThenBy(u => u.ConversionFactor).ToList();
            return new PackingMaterialOptionDto
            {
                Id = p.Id,
                ProductName = p.ProductName,
                ProductCode = p.ProductCode,
                BaseUnitName = units.FirstOrDefault(u => u.IsBaseUnit)?.UnitName ?? string.Empty,
                CostPrice = p.CostPrice,
                Units = units.Select(u => new PackingMaterialUnitDto
                {
                    Id = u.Id,
                    UnitName = u.UnitName,
                    ConversionFactor = u.ConversionFactor,
                    IsBaseUnit = u.IsBaseUnit
                }).ToList()
            };
        }).ToList();
    }

    /// <summary>One raw material of a run: quantity for ONE pack, in the material's base unit.</summary>
    private sealed record MaterialLine(ProductEntity Material, decimal PerPackBase);

    private async Task<List<MaterialLine>> BuildMaterialLinesAsync(SavePackingDto dto, ProductEntity product)
    {
        var lines = new List<MaterialLine>();

        if (dto.Materials.Count > 0)
        {
            if (dto.Materials.Any(m => m.ProductId <= 0 || m.Quantity <= 0))
                throw new InvalidOperationException("Each material needs a product and a quantity greater than zero.");
            if (dto.Materials.Any(m => m.ProductId == dto.ProductId))
                throw new InvalidOperationException("A product cannot be used as a material of itself.");

            var ids = dto.Materials.Select(m => m.ProductId).Distinct().ToList();
            var raws = await _db.Products.AsNoTracking()
                .Include(p => p.Units)
                .Where(p => ids.Contains(p.Id) && p.BusinessId == dto.BusinessId &&
                            p.BranchId == dto.BranchId && !p.IsDeleted)
                .ToDictionaryAsync(p => p.Id);

            foreach (var m in dto.Materials)
            {
                if (!raws.TryGetValue(m.ProductId, out var raw))
                    throw new InvalidOperationException("A selected material no longer exists.");
                if (raw.TrackStock == false)
                    throw new InvalidOperationException(
                        $"'{raw.ProductName}' does not keep its own stock, so it cannot be a packing material.");

                var factor = 1m;
                if (m.UnitId.HasValue)
                {
                    var unit = raw.Units.FirstOrDefault(u => u.Id == m.UnitId.Value && !u.IsDeleted)
                        ?? throw new InvalidOperationException(
                            $"The selected unit does not belong to '{raw.ProductName}'. Please pick the unit again.");
                    factor = unit.ConversionFactor > 0 ? unit.ConversionFactor : 1m;
                }
                lines.Add(new MaterialLine(raw, m.Quantity * factor));
            }
        }
        else
        {
            var recipe = await _db.ProductRecipes.AsNoTracking()
                .Include(r => r.Details).ThenInclude(d => d.RawMaterialProduct).ThenInclude(p => p.Units)
                .Where(r => r.ProductId == dto.ProductId && r.BusinessId == dto.BusinessId &&
                            r.BranchId == dto.BranchId && r.IsActive)
                .OrderByDescending(r => r.Id)
                .FirstOrDefaultAsync();
            if (recipe == null || recipe.Details.Count == 0)
                throw new InvalidOperationException(
                    $"Add the raw materials used for '{product.ProductName}' (it has no recipe).");

            lines.AddRange(recipe.Details.Select(d => new MaterialLine(d.RawMaterialProduct, d.Quantity)));
        }

        // The same raw material listed twice is added up.
        return lines
            .GroupBy(l => l.Material.Id)
            .Select(g => new MaterialLine(g.First().Material, g.Sum(x => x.PerPackBase)))
            .ToList();
    }

    public async Task<PackingDto> CreateAsync(SavePackingDto dto)
    {
        await EnsureEnabledAsync(dto.BranchId);
        if (dto.ProductId <= 0)
            throw new InvalidOperationException("Select the product to pack.");
        if (dto.Quantity <= 0)
            throw new InvalidOperationException("Quantity must be greater than zero.");

        var warehouseOk = await _db.Warehouses.AnyAsync(w =>
            w.Id == dto.WarehouseId && w.BusinessId == dto.BusinessId && w.BranchId == dto.BranchId &&
            !w.IsDeleted && w.IsActive);
        if (!warehouseOk)
            throw new InvalidOperationException("Select a valid warehouse.");

        var product = await _db.Products.Include(p => p.Units)
            .FirstOrDefaultAsync(p => p.Id == dto.ProductId && p.BusinessId == dto.BusinessId &&
                                      p.BranchId == dto.BranchId && !p.IsDeleted)
            ?? throw new InvalidOperationException("Product not found.");
        if (product.TrackStock != true)
            throw new InvalidOperationException(
                $"'{product.ProductName}' does not keep its own stock. Turn on \"Track this item's own stock\" to pack it.");
        if (!product.MakeByPacking)
            throw new InvalidOperationException(
                $"'{product.ProductName}' is not marked as \"Make by packing\". Turn it on in the product first.");

        var materialLines = await BuildMaterialLinesAsync(dto, product);
        var costs = await _productRepository.GetCostPricesByIdsAsync(
            dto.BusinessId, dto.BranchId, materialLines.Select(l => l.Material.Id).ToList());

        PackingEntry? created = null;
        await _stockLedger.RunInSerializableTransactionAsync(async () =>
        {
            var requirements = materialLines
                .Select(l => new StockRequirement
                {
                    ProductId = l.Material.Id,
                    BaseQuantity = l.PerPackBase * dto.Quantity,
                    ProductName = l.Material.ProductName,
                    BaseUnitName = BaseUnitName(l.Material)
                }).ToList();
            await _stockValidation.ValidateAvailabilityAsync(
                dto.BusinessId, dto.BranchId, dto.WarehouseId, requirements);

            decimal totalCost = 0;
            var lines = new List<(ProductEntity Material, decimal Qty, decimal UnitCost, decimal Cost)>();
            foreach (var l in materialLines)
            {
                var qty = l.PerPackBase * dto.Quantity;
                var unitCost = costs.TryGetValue(l.Material.Id, out var c) ? c : 0m;
                var cost = Math.Round(qty * unitCost, 2, MidpointRounding.AwayFromZero);
                totalCost += cost;
                lines.Add((l.Material, qty, unitCost, cost));
            }
            var unitCostPacked = Math.Round(totalCost / dto.Quantity, 4, MidpointRounding.AwayFromZero);

            var count = await _db.PackingEntries.CountAsync(e =>
                e.BusinessId == dto.BusinessId && e.BranchId == dto.BranchId);
            var entry = new PackingEntry
            {
                PackingNo = $"PK-{count + 1:D5}",
                ProductId = dto.ProductId,
                WarehouseId = dto.WarehouseId,
                Quantity = dto.Quantity,
                UnitCost = unitCostPacked,
                TotalCost = totalCost,
                PackingDate = dto.PackingDate,
                Remarks = dto.Remarks?.Trim(),
                BusinessId = dto.BusinessId,
                BranchId = dto.BranchId
            };
            _db.PackingEntries.Add(entry);
            await _db.SaveChangesAsync();

            foreach (var (material, qty, unitCost, cost) in lines)
            {
                var rawBase = material.Units.FirstOrDefault(u => u.IsBaseUnit && !u.IsDeleted);
                _db.StockLedgerEntries.Add(new StockLedger
                {
                    ProductId = material.Id,
                    WarehouseId = dto.WarehouseId,
                    Type = StockLedgerType.ProductionOut,
                    ReferenceId = entry.Id,
                    QuantityInBaseUnit = -qty,
                    UnitId = rawBase?.Id,
                    UnitQuantity = qty,
                    UnitPrice = unitCost,
                    TotalAmount = cost,
                    Date = dto.PackingDate,
                    Remarks = $"Packing {entry.PackingNo} - {product.ProductName}",
                    BusinessId = dto.BusinessId,
                    BranchId = dto.BranchId
                });
            }

            var baseUnit = product.Units.FirstOrDefault(u => u.IsBaseUnit && !u.IsDeleted);
            _db.StockLedgerEntries.Add(new StockLedger
            {
                ProductId = dto.ProductId,
                WarehouseId = dto.WarehouseId,
                Type = StockLedgerType.ProductionIn,
                ReferenceId = entry.Id,
                QuantityInBaseUnit = dto.Quantity,
                UnitId = baseUnit?.Id,
                UnitQuantity = dto.Quantity,
                UnitPrice = unitCostPacked,
                TotalAmount = totalCost,
                Date = dto.PackingDate,
                Remarks = $"Packing {entry.PackingNo}",
                BusinessId = dto.BusinessId,
                BranchId = dto.BranchId
            });

            await UpdateWeightedCostAsync(product, dto, unitCostPacked);
            await _db.SaveChangesAsync();
            created = entry;
        });

        return (await GetByIdAsync(created!.Id, dto.BusinessId, dto.BranchId))!;
    }

    public async Task CancelAsync(int id, int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);

        await _stockLedger.RunInSerializableTransactionAsync(async () =>
        {
            var entry = await _db.PackingEntries.Include(e => e.Product)
                .FirstOrDefaultAsync(e => e.Id == id && e.BusinessId == businessId && e.BranchId == branchId)
                ?? throw new InvalidOperationException("Packing entry not found.");
            if (entry.IsCancelled)
                throw new InvalidOperationException("This packing entry is already cancelled.");

            var rows = await _db.StockLedgerEntries
                .Where(l => l.ReferenceId == id && l.BusinessId == businessId && l.BranchId == branchId &&
                            (l.Type == StockLedgerType.ProductionOut || l.Type == StockLedgerType.ProductionIn))
                .ToListAsync();

            // The packed units must still be in stock; otherwise they were already sold or used.
            await _stockValidation.ValidateAvailabilityAsync(businessId, branchId, entry.WarehouseId,
                new[]
                {
                    new StockRequirement
                    {
                        ProductId = entry.ProductId,
                        BaseQuantity = entry.Quantity,
                        ProductName = entry.Product.ProductName
                    }
                });

            var now = DateTime.UtcNow;
            foreach (var r in rows)
            {
                _db.StockLedgerEntries.Add(new StockLedger
                {
                    ProductId = r.ProductId,
                    VariantId = r.VariantId,
                    WarehouseId = r.WarehouseId,
                    Type = StockLedgerType.ProductionReversal,
                    ReferenceId = id,
                    QuantityInBaseUnit = -r.QuantityInBaseUnit,
                    UnitId = r.UnitId,
                    UnitQuantity = r.UnitQuantity,
                    UnitPrice = r.UnitPrice,
                    TotalAmount = r.TotalAmount,
                    Date = now,
                    Remarks = $"Cancel of packing {entry.PackingNo}",
                    BusinessId = businessId,
                    BranchId = branchId
                });
            }

            entry.IsCancelled = true;
            entry.CancelledAt = now;
            await _db.SaveChangesAsync();
        });
    }

    /// <summary>Packed product cost becomes the weighted average of what is in stock and this run.</summary>
    private async Task UpdateWeightedCostAsync(ProductEntity product, SavePackingDto dto, decimal newUnitCost)
    {
        var stockMap = await _stockLedger.GetStockForProductsAsync(
            dto.BusinessId, dto.BranchId, new[] { dto.ProductId }, null);
        // The new ledger rows are not saved yet, so this is the stock before the run.
        var before = stockMap.TryGetValue($"{dto.ProductId}:0", out var s) ? Math.Max(0m, s) : 0m;

        var average = before > 0
            ? Math.Round((before * product.CostPrice + dto.Quantity * newUnitCost) / (before + dto.Quantity),
                4, MidpointRounding.AwayFromZero)
            : newUnitCost;

        product.CostPrice = average;
        foreach (var unit in product.Units.Where(u => !u.IsDeleted))
            unit.CostPrice = Math.Round(average * (unit.ConversionFactor > 0 ? unit.ConversionFactor : 1m),
                4, MidpointRounding.AwayFromZero);
    }

    private static string BaseUnitName(ProductEntity product) =>
        product.Units.FirstOrDefault(u => u.IsBaseUnit && !u.IsDeleted)?.UnitName ?? "base unit";
}
