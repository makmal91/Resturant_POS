using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Accounting.Interfaces;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>Stock on hand per product, counted the same way as the Stock report.</summary>
public sealed class InventoryFunction : IAiFunction
{
    // Enough for the card to open out; the card itself shows the first ten.
    private const int MaxItems = 40;
    /// <summary>Sales of this many days give the daily average used to foresee running out.</summary>
    private const int DefaultDays = 30;
    /// <summary>An item is worth reordering when its stock lasts no longer than this.</summary>
    private const int CoverDays = 14;

    private readonly POSDbContext _context;
    private readonly IGlReportingRepository _glReporting;
    private readonly IPermissionService _permissions;
    private readonly IModuleSettingService _moduleSettings;

    public InventoryFunction(
        POSDbContext context, IGlReportingRepository glReporting,
        IPermissionService permissions, IModuleSettingService moduleSettings)
    {
        _context = context;
        _glReporting = glReporting;
        _permissions = permissions;
        _moduleSettings = moduleSettings;
    }

    public string Name => "GetInventory";
    public string Label => "Stock";
    public string LabelRomanUrdu => "Stock";
    public string Description =>
        "Stock on hand now. view summary: stock value, counts and items (sold in the last days first, then by value), or the stock of a named item. " +
        "out: items with no stock. reorder: items that will run out soon at the recent rate of sale. " +
        "notSelling: items in stock with no sale in the last days. " +
        "quantity is in the base unit; inUnits gives the same stock as tablets, strips, boxes and so on, " +
        "so use this function with product when asked how many of a unit are in stock.";

    public IReadOnlyList<AiFunctionParameter> Parameters { get; } =
    [
        new("view", "summary (default), out, reorder or notSelling.", Required: false),
        new("product", "Only products whose name or code contains this, in Latin letters.", Required: false),
        new("days", "Days of sales to look at for reorder and notSelling, default 30.", Required: false)
    ];

    public async Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        await _moduleSettings.GetBool(
            ModuleSettingKeys.Product,
            ModuleSettingKeys.ProductSettings.EnableStockTracking,
            caller.BranchId > 0 ? caller.BranchId : null) &&
        await _permissions.CanViewAnyAsync(caller, PermissionModules.Stock, PermissionModules.StockReports);

    private sealed record Item(int Id, string Name, decimal Quantity, decimal Value, decimal Sold);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        arguments.TryGetValue("view", out var view);
        view = view?.Trim().ToLowerInvariant() switch
        {
            "out" => "out",
            "reorder" => "reorder",
            "notselling" => "notSelling",
            _ => "summary"
        };
        arguments.TryGetValue("product", out var search);
        search = search?.Trim();
        var days = arguments.TryGetValue("days", out var text) && int.TryParse(text, out var n)
            ? Math.Clamp(n, 1, 365)
            : DefaultDays;

        var ledger = _context.StockLedgerEntries.AsNoTracking()
            .Where(e => e.BusinessId == caller.BusinessId && !e.IsDeleted);
        if (caller.BranchId > 0)
            ledger = ledger.Where(e => e.BranchId == caller.BranchId);

        var balances = (await ledger
                .Where(e => e.Date < BusinessTime.EndUtc(BusinessTime.Today))
                .GroupBy(e => e.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    Quantity = g.Sum(e => e.QuantityInBaseUnit),
                    Value = g.Sum(e => e.QuantityInBaseUnit >= 0 ? e.TotalAmount : -e.TotalAmount)
                })
                .ToListAsync(cancellationToken))
            .ToDictionary(x => x.ProductId);

        // A cancelled sale adds a reversal row with the quantity back, so both kinds are summed.
        var since = BusinessTime.StartUtc(BusinessTime.Today.AddDays(1 - days));
        var sold = (await ledger
                .Where(e => e.Date >= since
                         && (e.Type == StockLedgerType.SaleEntry || e.Type == StockLedgerType.SaleReversal))
                .GroupBy(e => e.ProductId)
                .Select(g => new { ProductId = g.Key, Quantity = -g.Sum(e => e.QuantityInBaseUnit) })
                .ToListAsync(cancellationToken))
            .ToDictionary(x => x.ProductId, x => x.Quantity);

        var products = await _context.Products.AsNoTracking()
            .Where(p => p.BusinessId == caller.BusinessId && (caller.BranchId <= 0 || p.BranchId == caller.BranchId
                        || _context.StockLedgerEntries.Any(e => e.ProductId == p.Id && e.BranchId == caller.BranchId)))
            .Select(p => new { p.Id, p.ProductName, p.ProductCode, p.Status, p.IsDeleted, p.EnableLowStockAlert, p.LowStockAlertLevel })
            .ToListAsync(cancellationToken);

        var items = new List<Item>();
        var low = 0;
        foreach (var p in products)
        {
            var found = balances.TryGetValue(p.Id, out var balance);
            var quantity = found ? balance!.Quantity : 0m;
            // As on the Stock report: whatever has a balance, and active products without one.
            if (quantity == 0m && (p.IsDeleted || !p.Status)) continue;
            if (!string.IsNullOrEmpty(search)
                && !p.ProductName.Contains(search, StringComparison.OrdinalIgnoreCase)
                && !(p.ProductCode ?? "").Contains(search, StringComparison.OrdinalIgnoreCase)) continue;

            if (p.EnableLowStockAlert && p.LowStockAlertLevel is decimal level && quantity > 0 && quantity <= level) low++;
            items.Add(new Item(p.Id, p.ProductName, quantity,
                quantity > 0 ? Math.Round(balance!.Value, 2) : 0m, sold.GetValueOrDefault(p.Id)));
        }

        static decimal? DaysLeft(Item item, int period) =>
            item.Sold > 0 ? Math.Round(Math.Max(item.Quantity, 0m) / (item.Sold / period), 1) : null;

        var listed = view switch
        {
            "out" => items.Where(i => i.Quantity <= 0).OrderByDescending(i => i.Sold).ThenBy(i => i.Name),
            "reorder" => items.Where(i => DaysLeft(i, days) is decimal left && left <= CoverDays)
                .OrderBy(i => DaysLeft(i, days)).ThenByDescending(i => i.Sold),
            "notSelling" => items.Where(i => i.Quantity > 0 && i.Sold <= 0).OrderByDescending(i => i.Value),
            // What is selling comes first; the rest follow by what they are worth.
            _ => items.Where(i => i.Quantity != 0).OrderByDescending(i => i.Sold).ThenByDescending(i => i.Value)
        };
        var rows = listed.ToList();

        // The same figure as the dashboard's Stock Value; the books are not split by product.
        decimal? valueInBooks = string.IsNullOrEmpty(search) && view == "summary"
            ? Math.Round(await _glReporting.GetSubtreeBalanceAsync(
                caller.BranchId > 0 ? caller.BranchId : (int?)null,
                GlAccountDefaults.Inventory, creditNormal: false, BusinessTime.Today), 2)
            : null;

        var limit = arguments.TryGetValue("limit", out var most) && int.TryParse(most, out var wanted)
            ? Math.Clamp(wanted, 1, MaxItems)
            : MaxItems;
        var shown = rows.Take(limit).ToList();
        var inUnits = await _context.StockInUnitsAsync(
            _moduleSettings, caller, shown.ToDictionary(i => i.Id, i => i.Quantity), cancellationToken);

        return AiFunctionResult.Ok(new
        {
            view,
            search,
            days,
            stockValue = items.Sum(i => i.Value),
            stockValueInBooks = valueInBooks,
            productsInStock = items.Count(i => i.Quantity > 0),
            outOfStockCount = items.Count(i => i.Quantity <= 0),
            lowStockCount = low,
            matching = rows.Count,
            matchingValue = rows.Sum(i => i.Value),
            items = shown.Select(i => new
            {
                product = i.Name,
                quantity = i.Quantity,
                inUnits = inUnits.GetValueOrDefault(i.Id),
                value = i.Value,
                sold = i.Sold,
                daysLeft = DaysLeft(i, days)
            }).ToList()
        });
    }
}
