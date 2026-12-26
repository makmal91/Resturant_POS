using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Dashboard;
using POSSystem.Application.Dashboard.DTOs;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services;

public sealed class StockLevelReader : IStockLevelReader
{
    private readonly POSDbContext _context;

    public StockLevelReader(POSDbContext context)
    {
        _context = context;
    }

    public async Task<List<StockAlertItemDto>> GetAsync(int businessId, int branchId, CancellationToken cancellationToken = default)
    {
        var ledgerQuery = _context.StockLedgerEntries.AsNoTracking()
            .Where(e => e.BusinessId == businessId);

        if (branchId > 0)
            ledgerQuery = ledgerQuery.Where(e => e.BranchId == branchId);

        var balances = await ledgerQuery
            .Where(e => !e.IsDeleted)
            .GroupBy(e => new { e.ProductId, e.VariantId, e.WarehouseId, e.BranchId })
            .Select(g => new
            {
                g.Key.ProductId,
                g.Key.VariantId,
                g.Key.WarehouseId,
                Quantity = g.Sum(e => e.QuantityInBaseUnit),
            })
            .ToListAsync(cancellationToken);

        // Cost is averaged per product across warehouses: a transfer carries no purchase price of its own.
        var movements = (await ledgerQuery
                .Where(e => !e.IsDeleted)
                .OrderBy(e => e.Id)
                .Select(e => new { e.ProductId, e.Type, e.QuantityInBaseUnit, e.TotalAmount })
                .ToListAsync(cancellationToken))
            .ToLookup(e => e.ProductId,
                e => new StockValuation.Movement(e.Type, e.QuantityInBaseUnit, e.TotalAmount));

        var productIds   = balances.Select(b => b.ProductId).Distinct().ToList();
        var variantIds   = balances.Where(b => b.VariantId.HasValue).Select(b => b.VariantId!.Value).Distinct().ToList();
        var warehouseIds = balances.Select(b => b.WarehouseId).Distinct().ToList();

        var productMap = productIds.Count > 0
            ? await _context.Products.AsNoTracking()
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => new
                {
                    p.ProductName,
                    p.ProductCode,
                    p.CostPrice,
                    p.EnableLowStockAlert,
                    p.LowStockAlertLevel
                }, cancellationToken)
            : [];

        var variantMap = variantIds.Count > 0
            ? await _context.ProductVariants.AsNoTracking()
                .Where(v => variantIds.Contains(v.Id))
                .ToDictionaryAsync(v => v.Id, v => new { v.VariantName, v.CostPriceOverride }, cancellationToken)
            : [];

        var warehouseMap = warehouseIds.Count > 0
            ? await _context.Warehouses.AsNoTracking()
                .Where(w => warehouseIds.Contains(w.Id))
                .ToDictionaryAsync(w => w.Id, w => w.Name, cancellationToken)
            : [];

        var items = balances.Select(b =>
        {
            productMap.TryGetValue(b.ProductId, out var product);
            variantMap.TryGetValue(b.VariantId ?? 0, out var variant);
            warehouseMap.TryGetValue(b.WarehouseId, out var whName);

            var costPrice = variant?.CostPriceOverride ?? product?.CostPrice ?? 0m;
            var stockValue = StockValuation.Value(
                b.Quantity, StockValuation.UnitCost(movements[b.ProductId], costPrice));

            return new StockAlertItemDto
            {
                ProductId     = b.ProductId,
                ProductName   = product?.ProductName ?? "Unknown",
                ProductCode   = product?.ProductCode ?? "",
                VariantId     = b.VariantId,
                VariantName   = variant?.VariantName,
                WarehouseId   = b.WarehouseId,
                WarehouseName = whName ?? "Unknown",
                Quantity      = b.Quantity,
                StockValue    = stockValue,
                AlertLevel    = product?.EnableLowStockAlert == true ? product.LowStockAlertLevel : null,
            };
        }).ToList();

        return items;
    }
}
