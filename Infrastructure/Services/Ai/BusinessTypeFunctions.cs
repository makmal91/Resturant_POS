using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Application.Reports.DTOs;
using POSSystem.Application.Reports.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>Restaurant and medical figures exist only while their module settings are on.</summary>
internal static class AiModuleSwitches
{
    public static async Task<bool> RestaurantAsync(this IModuleSettingService settings, AiCaller caller, string? feature = null)
    {
        int? branch = caller.BranchId > 0 ? caller.BranchId : null;
        return await settings.GetBool(ModuleSettingKeys.Restaurant, ModuleSettingKeys.RestaurantSettings.IsRestaurantEnabled, branch)
            && (feature == null || await settings.GetBool(ModuleSettingKeys.Restaurant, feature, branch));
    }

    public static async Task<bool> MedicalAsync(this IModuleSettingService settings, AiCaller caller, string? feature = null)
    {
        int? branch = caller.BranchId > 0 ? caller.BranchId : null;
        return await settings.GetBool(ModuleSettingKeys.Medical, ModuleSettingKeys.MedicalSettings.IsMedicalEnabled, branch)
            && (feature == null || await settings.GetBool(ModuleSettingKeys.Medical, feature, branch));
    }

    public static AiFunctionResult NotAvailable() => AiFunctionResult.Fail(AiFunctionStatus.Forbidden,
        "This is switched off or you do not have permission for it.", "Ye band hai ya aap ko is ki ijazat nahi.");
}

/// <summary>Sales by table, waiter or kitchen item, as on the restaurant reports.</summary>
public sealed class RestaurantSalesFunction : IAiFunction
{
    private const int MaxRows = 10;

    private readonly IReportService _reports;
    private readonly IPermissionService _permissions;
    private readonly IModuleSettingService _settings;

    public RestaurantSalesFunction(IReportService reports, IPermissionService permissions, IModuleSettingService settings)
    {
        _reports = reports;
        _permissions = permissions;
        _settings = settings;
    }

    public string Name => "GetRestaurantSales";
    public string Label => "Restaurant sales";
    public string LabelRomanUrdu => "Table, waiter aur kitchen ki sales";
    public string Description => "Restaurant sales for a period. view table: by table. waiter: by waiter. kitchen: by kitchen item.";
    public IReadOnlyList<AiFunctionParameter> Parameters { get; } =
        [new("view", "table (default), waiter or kitchen.", Required: false), .. AiPeriod.MonthParameters];

    private async Task<bool> MaySeeAsync(AiCaller caller, string view) => view switch
    {
        "waiter" => await _settings.RestaurantAsync(caller, ModuleSettingKeys.RestaurantSettings.EnableWaiter)
                    && await _permissions.CanViewAnyAsync(caller, PermissionModules.WaiterWiseSalesReport),
        "kitchen" => await _settings.RestaurantAsync(caller, ModuleSettingKeys.RestaurantSettings.EnableKitchenOrder)
                     && await _permissions.CanViewAnyAsync(caller, PermissionModules.KitchenItemSalesReport),
        _ => await _settings.RestaurantAsync(caller, ModuleSettingKeys.RestaurantSettings.EnableTableManagement)
             && await _permissions.CanViewAnyAsync(caller, PermissionModules.TableWiseSalesReport)
    };

    public async Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        await MaySeeAsync(caller, "table") || await MaySeeAsync(caller, "waiter") || await MaySeeAsync(caller, "kitchen");

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        arguments.TryGetValue("view", out var view);
        view = view?.Trim().ToLowerInvariant() is "waiter" or "kitchen" ? view.Trim().ToLowerInvariant() : "table";
        if (!await MaySeeAsync(caller, view))
            return AiModuleSwitches.NotAvailable();
        if (!AiPeriod.TryRead(AiPeriod.OrThisMonth(arguments), out var period, out var error))
            return error!;

        var filter = new ReportFilterDto
        {
            BusinessId = caller.BusinessId, BranchId = caller.BranchId, FromDate = period.From, ToDate = period.To,
            PageNumber = 1, PageSize = MaxRows, SortDirection = "desc",
            SortColumn = view == "kitchen" ? "totalAmount" : "grandTotal"
        };
        var rows = view switch
        {
            "waiter" => (await _reports.GetWaiterWiseSalesReportAsync(filter)).Data
                .Select(r => new { name = r.WaiterName, count = (decimal)r.InvoiceCount, amount = r.GrandTotal }).ToList(),
            "kitchen" => (await _reports.GetKitchenItemSalesReportAsync(filter)).Data
                .Select(r => new { name = r.ProductName, count = r.TotalQuantity, amount = r.TotalAmount }).ToList(),
            _ => (await _reports.GetTableWiseSalesReportAsync(filter)).Data
                .Select(r => new { name = r.TableName, count = (decimal)r.InvoiceCount, amount = r.GrandTotal }).ToList()
        };

        return AiFunctionResult.Ok(new { view, from = period.FromText, to = period.ToText, rows });
    }
}

/// <summary>What is happening on the floor now: open tables and tickets still in the kitchen.</summary>
public sealed class RestaurantNowFunction : IAiFunction
{
    private readonly POSDbContext _context;
    private readonly IPermissionService _permissions;
    private readonly IModuleSettingService _settings;

    public RestaurantNowFunction(POSDbContext context, IPermissionService permissions, IModuleSettingService settings)
    {
        _context = context;
        _permissions = permissions;
        _settings = settings;
    }

    public string Name => "GetRestaurantNow";
    public string Label => "Open tables";
    public string LabelRomanUrdu => "Abhi ke tables aur kitchen";
    public string Description => "Right now: tables with an open order and their amounts, and kitchen tickets not yet ready.";
    public IReadOnlyList<AiFunctionParameter> Parameters => Array.Empty<AiFunctionParameter>();

    private async Task<bool> TablesAsync(AiCaller caller) =>
        await _settings.RestaurantAsync(caller, ModuleSettingKeys.RestaurantSettings.EnableTableManagement)
        && await _permissions.CanViewAnyAsync(caller, "POS Billing.Tables");

    private async Task<bool> KitchenAsync(AiCaller caller) =>
        await _settings.RestaurantAsync(caller, ModuleSettingKeys.RestaurantSettings.EnableKitchenOrder)
        && await _permissions.CanViewAnyAsync(caller, "POS Billing.Kitchen");

    public async Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        await TablesAsync(caller) || await KitchenAsync(caller);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        var showTables = await TablesAsync(caller);
        var showKitchen = await KitchenAsync(caller);
        var tables = new List<object>();
        if (showTables)
        {
            var open = await _context.TableOrders.AsNoTracking()
                .Where(o => o.BusinessId == caller.BusinessId && (caller.BranchId <= 0 || o.BranchId == caller.BranchId)
                         && o.Status != TableOrderStatus.Closed && o.MergedIntoOrderId == null)
                .Select(o => new { o.Table.Name, o.WaiterName, o.OpenTime, Amount = o.Items.Where(i => !i.IsDeleted).Sum(i => i.LineTotal) })
                .ToListAsync(cancellationToken);
            tables = open.OrderBy(o => o.OpenTime)
                .Select(o => (object)new { table = o.Name, waiter = o.WaiterName, amount = o.Amount }).ToList();
        }

        var kitchenPending = 0;
        if (showKitchen)
        {
            // Older tickets that were never marked ready are not waiting any more.
            var since = BusinessTime.StartUtc(BusinessTime.Today);
            kitchenPending = await _context.KitchenOrders.AsNoTracking()
                .CountAsync(k => k.BusinessId == caller.BusinessId && (caller.BranchId <= 0 || k.BranchId == caller.BranchId)
                              && k.Status != KitchenOrderStatus.Ready && k.CreatedAt >= since, cancellationToken);
        }

        return AiFunctionResult.Ok(new { showTables, showKitchen, tables, kitchenPending });
    }
}

/// <summary>Expiry, batch and fast moving figures, as on the medical reports.</summary>
public sealed class MedicineStockFunction : IAiFunction
{
    private const int MaxRows = 10;

    private readonly IReportService _reports;
    private readonly IPermissionService _permissions;
    private readonly IModuleSettingService _settings;

    public MedicineStockFunction(IReportService reports, IPermissionService permissions, IModuleSettingService settings)
    {
        _reports = reports;
        _permissions = permissions;
        _settings = settings;
    }

    public string Name => "GetMedicineStock";
    public string Label => "Medicine stock";
    public string LabelRomanUrdu => "Dawaiyon ki expiry aur batch";
    public string Description =>
        "For a medical store. view expiry: expired and soon expiring batches with values. batches: stock per batch. " +
        "fast: the fastest selling medicines of a period.";
    public IReadOnlyList<AiFunctionParameter> Parameters { get; } =
    [
        new("view", "expiry (default), batches or fast.", Required: false),
        new("product", "Only products whose name or code contains this, in Latin letters.", Required: false),
        .. AiPeriod.MonthParameters
    ];

    private async Task<bool> MaySeeAsync(AiCaller caller, string view) => view switch
    {
        "batches" => await _settings.MedicalAsync(caller, ModuleSettingKeys.MedicalSettings.EnableBatchTracking)
                     && await _permissions.CanViewAnyAsync(caller, PermissionModules.BatchStockReport),
        "fast" => await _settings.MedicalAsync(caller)
                  && await _permissions.CanViewAnyAsync(caller, PermissionModules.FastMovingMedicinesReport),
        _ => await _settings.MedicalAsync(caller, ModuleSettingKeys.MedicalSettings.EnableExpiryTracking)
             && await _permissions.CanViewAnyAsync(caller, PermissionModules.ExpiryReport)
    };

    public async Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        await MaySeeAsync(caller, "expiry") || await MaySeeAsync(caller, "batches") || await MaySeeAsync(caller, "fast");

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        arguments.TryGetValue("view", out var view);
        view = view?.Trim().ToLowerInvariant() is "batches" or "fast" ? view.Trim().ToLowerInvariant() : "expiry";
        if (!await MaySeeAsync(caller, view))
            return AiModuleSwitches.NotAvailable();
        if (!AiPeriod.TryRead(AiPeriod.OrThisMonth(arguments), out var period, out var error))
            return error!;
        arguments.TryGetValue("product", out var product);

        var filter = new ReportFilterDto
        {
            BusinessId = caller.BusinessId, BranchId = caller.BranchId, PageNumber = 1, PageSize = MaxRows,
            Search = string.IsNullOrWhiteSpace(product) ? null : product
        };

        if (view == "fast")
        {
            filter.FromDate = period.From;
            filter.ToDate = period.To;
            var fast = await _reports.GetFastMovingMedicinesReportAsync(filter);
            return AiFunctionResult.Ok(new
            {
                view, from = period.FromText, to = period.ToText,
                rows = fast.Data.Select(r => new { name = r.ProductName, batch = (string?)null, expiry = (string?)null, quantity = r.TotalQuantity, amount = r.TotalAmount }).ToList()
            });
        }

        if (view == "batches")
        {
            var batches = await _reports.GetBatchStockReportAsync(filter);
            return AiFunctionResult.Ok(new
            {
                view, matching = batches.TotalRecords,
                rows = batches.Data.Select(r => new { name = r.ProductName, batch = (string?)r.BatchNo, expiry = r.ExpiryDate?.ToString("yyyy-MM-dd"), quantity = r.Qty, amount = r.StockValue }).ToList()
            });
        }

        var report = await _reports.GetExpiryReportAsync(filter);
        return AiFunctionResult.Ok(new
        {
            view,
            expiredBatches = report.Summary.ExpiredBatches,
            expiredValue = report.Summary.ExpiredValue,
            nearExpiryBatches = report.Summary.NearExpiryBatches,
            nearExpiryValue = report.Summary.NearExpiryValue,
            rows = report.Data.Select(r => new { name = r.ProductName, batch = (string?)r.BatchNo, expiry = r.ExpiryDate?.ToString("yyyy-MM-dd"), quantity = r.Qty, amount = r.CostValue }).ToList()
        });
    }
}
