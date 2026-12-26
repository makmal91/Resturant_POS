using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Infrastructure.Data;
using POSSystem.Application.Reports.DTOs;
using POSSystem.Application.Reports.Interfaces;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>Item-wise sales, as on the Product Wise Sales report.</summary>
public sealed class ProductSalesFunction : IAiFunction
{
    private const int MaxItems = 10;

    private readonly POSDbContext _context;
    private readonly IModuleSettingService _moduleSettings;
    private readonly IReportService _reports;
    private readonly IPermissionService _permissions;

    public ProductSalesFunction(
        IReportService reports, IPermissionService permissions,
        POSDbContext context, IModuleSettingService moduleSettings)
    {
        _context = context;
        _moduleSettings = moduleSettings;
        _reports = reports;
        _permissions = permissions;
    }

    public string Name => "GetProductSales";
    public string Label => "Item wise sales";
    public string LabelRomanUrdu => "Item ke hisab se sales";
    public string Description =>
        "Sales per product for a day or period: quantity, amount, gross profit and margin percent, at most 10 products. " +
        "With order bottom and sortBy margin it finds items that earn least or are sold below cost. " +
        "Use it for best or least selling items, or for one named item. Products with no sale in the period are not listed. " +
        "The totals cover every matching product.";

    public IReadOnlyList<AiFunctionParameter> Parameters { get; } =
    [
        .. AiPeriod.MonthParameters,
        new("product", "Only products whose name, code or category contains this, in Latin letters.", Required: false),
        new("sortBy", "amount (default), quantity, profit or margin (profit as a share of the amount).", Required: false),
        new("order", "top (default) for the highest, bottom for the lowest.", Required: false)
    ];

    public Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        _permissions.CanViewAnyAsync(caller, PermissionModules.ProductWiseSalesReport);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        if (!AiPeriod.TryRead(AiPeriod.OrThisMonth(arguments), out var period, out var error))
            return error!;

        arguments.TryGetValue("product", out var product);
        arguments.TryGetValue("sortBy", out var sortBy);
        arguments.TryGetValue("order", out var order);
        var bottom = string.Equals(order, "bottom", StringComparison.OrdinalIgnoreCase);

        var report = await _reports.GetProductWiseSalesReportAsync(new ReportFilterDto
        {
            BusinessId = caller.BusinessId,
            BranchId = caller.BranchId,
            FromDate = period.From,
            ToDate = period.To,
            PageNumber = 1,
            PageSize = MaxItems,
            Search = string.IsNullOrWhiteSpace(product) ? null : product,
            SortColumn = sortBy?.ToLowerInvariant() switch
            {
                "quantity" => "totalQuantity",
                "profit" => "grossProfit",
                "margin" => "margin",
                _ => "totalAmount"
            },
            SortDirection = bottom ? "asc" : "desc"
        });

        var soldInUnits = await _context.SoldInUnitsAsync(
            _moduleSettings, caller, report.Data.Select(r => r.ProductId).ToList(), period, cancellationToken);

        return AiFunctionResult.Ok(new
        {
            from = period.FromText,
            to = period.ToText,
            order = bottom ? "bottom" : "top",
            matchingProducts = report.Summary.TotalProducts,
            totalQuantity = report.Summary.TotalQuantity,
            totalAmount = report.Summary.TotalAmount,
            totalGrossProfit = report.Summary.GrossProfit,
            items = report.Data.Select(r => new
            {
                product = r.ProductName,
                quantity = r.TotalQuantity,
                soldAs = soldInUnits.GetValueOrDefault(r.ProductId),
                amount = r.TotalAmount,
                grossProfit = r.GrossProfit,
                marginPercent = r.TotalAmount == 0m ? (decimal?)null : Math.Round(r.GrossProfit / r.TotalAmount * 100m, 1)
            }).ToList()
        });
    }
}
