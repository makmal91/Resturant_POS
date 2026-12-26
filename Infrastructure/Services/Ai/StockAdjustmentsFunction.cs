using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>Stock gained and lost through adjustment vouchers, as counted in Profit &amp; Loss.</summary>
public sealed class StockAdjustmentsFunction : IAiFunction
{
    private const int MaxItems = 10;

    private readonly POSDbContext _context;
    private readonly IPermissionService _permissions;
    private readonly IModuleSettingService _moduleSettings;

    public StockAdjustmentsFunction(POSDbContext context, IPermissionService permissions, IModuleSettingService moduleSettings)
    {
        _context = context;
        _permissions = permissions;
        _moduleSettings = moduleSettings;
    }

    public string Name => "GetStockAdjustments";
    public string Label => "Stock adjustments";
    public string LabelRomanUrdu => "Stock ki kami beshi";
    public string Description =>
        "Stock lost and gained by adjustments in a day or period, by adjustment type and for the products losing most.";
    public IReadOnlyList<AiFunctionParameter> Parameters => AiPeriod.Parameters;

    public async Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        await _moduleSettings.GetBool(
            ModuleSettingKeys.Product,
            ModuleSettingKeys.ProductSettings.EnableStockTracking,
            caller.BranchId > 0 ? caller.BranchId : null) &&
        await _permissions.CanViewAnyAsync(caller, PermissionModules.StockAdjustment);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        if (!AiPeriod.TryRead(arguments, out var period, out var error))
            return error!;

        var from = BusinessTime.StartUtc(period.From);
        var toExclusive = BusinessTime.EndUtc(period.To);
        var query = _context.StockAdjustmentLines.AsNoTracking()
            .Where(l => !l.IsDeleted
                     && l.StockAdjustment.BusinessId == caller.BusinessId
                     && !l.StockAdjustment.IsDeleted
                     && !l.StockAdjustment.IsReversed
                     && l.StockAdjustment.AdjustmentDate >= from
                     && l.StockAdjustment.AdjustmentDate < toExclusive);
        if (caller.BranchId > 0)
            query = query.Where(l => l.StockAdjustment.BranchId == caller.BranchId);

        var lines = await query
            .Select(l => new
            {
                l.StockAdjustmentId,
                Type = l.StockAdjustment.AdjustmentType.Name,
                Product = l.Product.ProductName,
                l.BaseQuantity,
                l.TotalCost
            })
            .ToListAsync(cancellationToken);

        return AiFunctionResult.Ok(new
        {
            from = period.FromText,
            to = period.ToText,
            adjustmentCount = lines.Select(l => l.StockAdjustmentId).Distinct().Count(),
            totalLoss = lines.Where(l => l.BaseQuantity < 0).Sum(l => l.TotalCost),
            totalGain = lines.Where(l => l.BaseQuantity > 0).Sum(l => l.TotalCost),
            byType = lines.GroupBy(l => l.Type)
                .Select(g => new
                {
                    type = g.Key,
                    loss = g.Where(x => x.BaseQuantity < 0).Sum(x => x.TotalCost),
                    gain = g.Where(x => x.BaseQuantity > 0).Sum(x => x.TotalCost)
                })
                .ToList(),
            topLosses = lines.Where(l => l.BaseQuantity < 0)
                .GroupBy(l => l.Product)
                .Select(g => new { product = g.Key, quantity = -g.Sum(x => x.BaseQuantity), loss = g.Sum(x => x.TotalCost) })
                .OrderByDescending(x => Math.Abs(x.loss))
                .Take(MaxItems)
                .ToList()
        });
    }
}
