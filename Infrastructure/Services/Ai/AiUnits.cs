using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>Quantities said in a product's own units (tablet, strip, box), only while multi-unit is on.</summary>
internal static class AiUnits
{
    /// <summary>
    /// Stock kept in the base unit, written once per unit of the product: "121 Tablet", "12 Strip + 1 Tablet".
    /// Products with a single unit are left out.
    /// </summary>
    public static async Task<Dictionary<int, List<string>>> StockInUnitsAsync(
        this POSDbContext context, IModuleSettingService settings, AiCaller caller,
        IReadOnlyDictionary<int, decimal> quantities, CancellationToken cancellationToken)
    {
        if (!await MultiUnitAsync(settings, caller))
            return [];

        var ids = quantities.Keys.ToList();
        var units = await context.ProductUnits.AsNoTracking()
            .Where(u => ids.Contains(u.ProductId) && !u.IsDeleted && u.ConversionFactor > 0)
            .Select(u => new { u.ProductId, u.UnitName, u.ConversionFactor })
            .ToListAsync(cancellationToken);

        var result = new Dictionary<int, List<string>>();
        foreach (var product in units.GroupBy(u => u.ProductId))
        {
            var ordered = product.OrderBy(u => u.ConversionFactor).ToList();
            if (ordered.Count < 2)
                continue;

            var smallest = ordered[0];
            var quantity = quantities[product.Key];
            result[product.Key] = ordered.Select(u =>
            {
                var whole = Math.Truncate(quantity / u.ConversionFactor);
                var rest = (quantity - whole * u.ConversionFactor) / smallest.ConversionFactor;
                if (u.ConversionFactor == smallest.ConversionFactor || rest == 0m)
                    return $"{Number(quantity / u.ConversionFactor)} {u.UnitName}";
                return $"{Number(whole)} {u.UnitName} + {Number(rest)} {smallest.UnitName}";
            }).ToList();
        }

        return result;
    }

    /// <summary>What was sold of each product, in the units it was sold in: "2 Strip, 5 Tablet".</summary>
    public static async Task<Dictionary<int, string>> SoldInUnitsAsync(
        this POSDbContext context, IModuleSettingService settings, AiCaller caller,
        IReadOnlyList<int> productIds, AiPeriod period, CancellationToken cancellationToken)
    {
        if (!await MultiUnitAsync(settings, caller))
            return [];

        var from = BusinessTime.StartUtc(period.From);
        var toExclusive = BusinessTime.EndUtc(period.To);
        var sold = await context.SaleInvoices.AsNoTracking()
            .Where(i => i.BusinessId == caller.BusinessId && !i.IsDeleted && i.Status == SaleInvoiceStatus.Completed
                     && (caller.BranchId <= 0 || i.BranchId == caller.BranchId)
                     && i.SaleDate >= from && i.SaleDate < toExclusive)
            .SelectMany(i => i.Items)
            .Where(x => !x.IsDeleted && productIds.Contains(x.ProductId))
            .GroupBy(x => new { x.ProductId, x.UnitId })
            .Select(g => new { g.Key.ProductId, g.Key.UnitId, Quantity = g.Sum(x => x.Quantity) })
            .ToListAsync(cancellationToken);

        // A unit removed since the sale still has to be named.
        var unitIds = sold.Select(s => s.UnitId).Distinct().ToList();
        var names = await context.ProductUnits.IgnoreQueryFilters().AsNoTracking()
            .Where(u => unitIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.UnitName, cancellationToken);

        return sold.Where(s => names.ContainsKey(s.UnitId))
            .GroupBy(s => s.ProductId)
            .ToDictionary(
                g => g.Key,
                g => string.Join(", ", g.GroupBy(s => names[s.UnitId])
                    .Select(u => $"{Number(u.Sum(x => x.Quantity))} {u.Key}")));
    }

    private static Task<bool> MultiUnitAsync(IModuleSettingService settings, AiCaller caller) =>
        settings.GetBool(
            ModuleSettingKeys.Product,
            ModuleSettingKeys.ProductSettings.EnableMultiUnit,
            caller.BranchId > 0 ? caller.BranchId : null);

    private static string Number(decimal value) =>
        value.ToString("#,0.##", System.Globalization.CultureInfo.InvariantCulture);
}
