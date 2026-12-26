using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>Posted purchases of a period, as on the Purchase report.</summary>
public sealed class PurchasesFunction : IAiFunction
{
    private const int MaxRows = 10;

    private readonly POSDbContext _context;
    private readonly IPermissionService _permissions;

    public PurchasesFunction(POSDbContext context, IPermissionService permissions)
    {
        _context = context;
        _permissions = permissions;
    }

    public string Name => "GetPurchases";
    public string Label => "Purchases";
    public string LabelRomanUrdu => "Kharidari";
    public string Description =>
        "Purchases of a day or period: total, credit part and count. view suppliers: amount per supplier. " +
        "products: quantity, amount and latest unit cost per product. " +
        "priceChanges: products whose latest unit cost differs from the purchase before.";

    public IReadOnlyList<AiFunctionParameter> Parameters { get; } =
    [
        .. AiPeriod.MonthParameters,
        .. AiPeriod.ComparedParameters.Skip(2),
        new("view", "suppliers (default), products or priceChanges.", Required: false),
        new("supplier", "Only suppliers whose name contains this, in Latin letters.", Required: false),
        new("product", "Only products whose name or code contains this, in Latin letters.", Required: false)
    ];

    public Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        _permissions.CanViewAnyAsync(caller, PermissionModules.PurchaseReports);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        if (!AiPeriod.TryRead(AiPeriod.OrThisMonth(arguments), out var period, out var error)
            || !AiPeriod.TryReadComparison(arguments, period, out var previous, out error))
            return error!;

        arguments.TryGetValue("view", out var view);
        view = view?.Trim().ToLowerInvariant() switch
        {
            "products" => "products",
            "pricechanges" => "priceChanges",
            _ => "suppliers"
        };
        arguments.TryGetValue("supplier", out var supplier);
        arguments.TryGetValue("product", out var product);
        supplier = supplier?.Trim();
        product = product?.Trim();

        var posted = _context.Purchases.AsNoTracking()
            .Where(p => p.BusinessId == caller.BusinessId && !p.IsDeleted && p.Status == PurchaseStatus.Posted);
        if (caller.BranchId > 0)
            posted = posted.Where(p => p.BranchId == caller.BranchId);
        if (!string.IsNullOrEmpty(supplier))
            posted = posted.Where(p => p.Supplier.Name.Contains(supplier));
        if (!string.IsNullOrEmpty(product))
            posted = posted.Where(p => p.Items.Any(i => !i.IsDeleted
                && (i.Product.ProductName.Contains(product) || i.Product.ProductCode.Contains(product))));

        IQueryable<Purchase> In(AiPeriod range)
        {
            var from = BusinessTime.StartUtc(range.From);
            var toExclusive = BusinessTime.EndUtc(range.To);
            return posted.Where(p => p.PurchaseDate >= from && p.PurchaseDate < toExclusive);
        }

        var inPeriod = await In(period)
            .Select(p => new { p.Id, p.TotalAmount, p.IsCreditPurchase, Supplier = p.Supplier.Name })
            .ToListAsync(cancellationToken);
        var previousTotal = await In(previous).SumAsync(p => p.TotalAmount, cancellationToken);
        var total = inPeriod.Sum(p => p.TotalAmount);

        object rows;
        if (view == "suppliers")
        {
            rows = inPeriod.GroupBy(p => p.Supplier)
                .Select(g => new { name = g.Key, amount = g.Sum(x => x.TotalAmount), purchases = g.Count() })
                .OrderByDescending(x => x.amount)
                .Take(MaxRows)
                .ToList();
        }
        else
        {
            var ids = inPeriod.Select(p => p.Id).ToList();
            var items = _context.PurchaseItems.AsNoTracking().Where(i => !i.IsDeleted);
            if (!string.IsNullOrEmpty(product))
                items = items.Where(i => i.Product.ProductName.Contains(product) || i.Product.ProductCode.Contains(product));
            var bought = await items
                .Where(i => ids.Contains(i.PurchaseId))
                .Select(i => new { i.ProductId, Name = i.Product.ProductName, i.BaseQuantity, i.TotalCost })
                .ToListAsync(cancellationToken);

            // The last two costs of each product, up to the end of the period, whatever the supplier.
            var productIds = bought.Select(b => b.ProductId).Distinct().ToList();
            var end = BusinessTime.EndUtc(period.To);
            var history = await _context.PurchaseItems.AsNoTracking()
                .Where(i => !i.IsDeleted && productIds.Contains(i.ProductId) && i.BaseQuantity > 0
                         && !i.Purchase.IsDeleted && i.Purchase.Status == PurchaseStatus.Posted
                         && i.Purchase.BusinessId == caller.BusinessId
                         && (caller.BranchId <= 0 || i.Purchase.BranchId == caller.BranchId)
                         && i.Purchase.PurchaseDate < end)
                .Select(i => new { i.ProductId, i.PurchaseId, i.Purchase.PurchaseDate, i.TotalCost, i.BaseQuantity })
                .ToListAsync(cancellationToken);
            var costs = history.GroupBy(h => h.ProductId).ToDictionary(
                g => g.Key,
                g => g.GroupBy(h => new { h.PurchaseDate, h.PurchaseId })
                    .OrderByDescending(x => x.Key.PurchaseDate).ThenByDescending(x => x.Key.PurchaseId)
                    .Take(2)
                    .Select(x => Math.Round(x.Sum(v => v.TotalCost) / x.Sum(v => v.BaseQuantity), 2))
                    .ToList());

            var lines = bought.GroupBy(b => new { b.ProductId, b.Name })
                .Select(g =>
                {
                    var cost = costs.GetValueOrDefault(g.Key.ProductId);
                    decimal? latest = cost is { Count: > 0 } ? cost[0] : null;
                    decimal? before = cost is { Count: > 1 } ? cost[1] : null;
                    return new
                    {
                        name = g.Key.Name,
                        quantity = g.Sum(x => x.BaseQuantity),
                        amount = g.Sum(x => x.TotalCost),
                        unitCost = latest,
                        costBefore = before,
                        costChangePercent = latest is decimal l && before is decimal b && l != b
                            ? AiPeriod.ChangePercent(l, b)
                            : null
                    };
                });

            rows = view == "priceChanges"
                ? lines.Where(x => x.costChangePercent != null)
                    .OrderByDescending(x => x.costChangePercent).Take(MaxRows).ToList()
                : lines.OrderByDescending(x => x.amount).Take(MaxRows).ToList();
        }

        return AiFunctionResult.Ok(new
        {
            from = period.FromText,
            to = period.ToText,
            view,
            total,
            creditTotal = inPeriod.Where(p => p.IsCreditPurchase).Sum(p => p.TotalAmount),
            purchaseCount = inPeriod.Count,
            previous = new { from = previous.FromText, to = previous.ToText, total = previousTotal },
            changePercent = AiPeriod.ChangePercent(total, previousTotal),
            rows
        });
    }
}
