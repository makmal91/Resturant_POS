using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Reports.DTOs;
using POSSystem.Application.Reports.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>
/// An overview made only of the other functions, so each part keeps its own permission and module checks:
/// a user sees exactly the parts they could ask for one by one.
/// </summary>
public sealed class BusinessHealthFunction : IAiFunction
{
    private static readonly (string Name, string View)[] Sections =
    [
        ("GetSales", ""), ("GetProfitLoss", ""), ("GetExpenses", ""), ("GetCashAndBank", ""),
        ("GetCustomerCredit", ""), ("GetSupplierPayable", ""), ("GetInventory", "summary")
    ];

    private readonly IServiceProvider _services;

    public BusinessHealthFunction(IServiceProvider services) => _services = services;

    public string Name => "GetBusinessHealth";
    public string Label => "Health report";
    public string LabelRomanUrdu => "Karobar ki poori haalat";
    public string Description =>
        "One overview of the business for this month against the same days of last month: sales, profit, expenses, " +
        "cash and bank, customer credit, supplier payable and stock. Use it for how is my business, a summary, " +
        "advice or an action plan.";
    public IReadOnlyList<AiFunctionParameter> Parameters => Array.Empty<AiFunctionParameter>();

    private IEnumerable<IAiFunction> Parts()
    {
        // Resolved when asked, because this is itself one of the functions.
        var all = _services.GetServices<IAiFunction>().ToList();
        return Sections.Select(s => all.FirstOrDefault(f => f.Name == s.Name)).OfType<IAiFunction>();
    }

    public async Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default)
    {
        foreach (var (name, _) in Sections)
        {
            if (name == "GetInventory")
                continue;
            var part = _services.GetServices<IAiFunction>().Where(f => f is not BusinessHealthFunction).FirstOrDefault(f => f.Name == name);
            if (part != null && await part.IsAllowedAsync(caller, cancellationToken))
                return true;
        }

        return false;
    }

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        var month = AiPeriod.OrThisMonth(arguments);
        var sections = new List<object>();
        foreach (var part in Parts())
        {
            if (!await part.IsAllowedAsync(caller, cancellationToken))
                continue;
            var view = Sections.First(s => s.Name == part.Name).View;
            var values = view.Length > 0
                ? new Dictionary<string, string> { ["view"] = view, ["limit"] = "5" }
                : part.Parameters.Any(p => p.Name == "from") ? new Dictionary<string, string>(month) : new Dictionary<string, string>();
            var result = await part.RunAsync(values, caller, cancellationToken);
            if (result.Status == AiFunctionStatus.Ok)
                sections.Add(new { name = part.Name, result = new { status = "Ok", data = result.Data } });
        }

        return AiFunctionResult.Ok(new { sections });
    }
}

/// <summary>Where this month is heading and what sales are needed to cover expenses.</summary>
public sealed class SalesForecastFunction : IAiFunction
{
    private readonly IReportService _reports;
    private readonly IPermissionService _permissions;

    public SalesForecastFunction(IReportService reports, IPermissionService permissions)
    {
        _reports = reports;
        _permissions = permissions;
    }

    public string Name => "GetSalesForecast";
    public string Label => "Forecast and break-even";
    public string LabelRomanUrdu => "Mahine ka andaza aur break-even";
    public string Description =>
        "An estimate for this month from the daily average so far (not a promise), last month for comparison, " +
        "and the break-even sales needed to cover expenses at the current margin.";
    public IReadOnlyList<AiFunctionParameter> Parameters => Array.Empty<AiFunctionParameter>();

    public Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        _permissions.CanViewAnyAsync(caller, PermissionModules.ProfitLossReport);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        var today = BusinessTime.Today;
        var first = new DateTime(today.Year, today.Month, 1);
        async Task<ProfitLossStatementDto> Statement(DateTime from, DateTime to) =>
            await _reports.GetProfitLossStatementAsync(new ReportFilterDto
            {
                BusinessId = caller.BusinessId, BranchId = caller.BranchId, FromDate = from, ToDate = to
            });

        var now = (await Statement(first, today)).Summary;
        var last = (await Statement(first.AddMonths(-1), first.AddDays(-1))).Summary;
        var days = today.Day;
        var daysInMonth = DateTime.DaysInMonth(today.Year, today.Month);
        decimal Projected(decimal soFar) => Math.Round(soFar / days * daysInMonth, 2);
        var margin = now.TotalRevenue == 0m ? 0m : now.TotalGrossProfit / now.TotalRevenue;
        var projectedExpenses = Projected(now.TotalExpenses);

        return AiFunctionResult.Ok(new
        {
            from = first.ToString("yyyy-MM-dd"),
            to = today.ToString("yyyy-MM-dd"),
            daysPassed = days,
            daysInMonth,
            sales = now.TotalRevenue,
            averagePerDay = Math.Round(now.TotalRevenue / days, 2),
            projectedSales = Projected(now.TotalRevenue),
            projectedNetProfit = Projected(now.TotalNetProfit),
            lastMonthSales = last.TotalRevenue,
            lastMonthNetProfit = last.TotalNetProfit,
            grossMarginPercent = Math.Round(margin * 100m, 1),
            projectedExpenses,
            // Without a positive margin no amount of sales covers the expenses.
            breakEvenSales = margin > 0m ? Math.Round(projectedExpenses / margin, 2) : (decimal?)null,
            salesStillNeeded = margin > 0m
                ? Math.Max(0m, Math.Round(projectedExpenses / margin, 2) - now.TotalRevenue)
                : (decimal?)null
        });
    }
}

/// <summary>Things worth a look this month, each shown only to a user who may see that data.</summary>
public sealed class WarningsFunction : IAiFunction
{
    private readonly POSDbContext _context;
    private readonly IReportService _reports;
    private readonly IPermissionService _permissions;

    public WarningsFunction(POSDbContext context, IReportService reports, IPermissionService permissions)
    {
        _context = context;
        _reports = reports;
        _permissions = permissions;
    }

    public string Name => "GetWarnings";
    public string Label => "Warnings";
    public string LabelRomanUrdu => "Tawajjo wali cheezein";
    public string Description =>
        "Things to check for a day or period: cancelled or voided invoices, discounts given, items sold below cost, " +
        "register shortages. Use it for problems, unusual activity, leakage or theft concerns.";
    public IReadOnlyList<AiFunctionParameter> Parameters => AiPeriod.MonthParameters;

    private Task<bool> SalesAsync(AiCaller c) => _permissions.CanViewAnyAsync(c, PermissionModules.SalesReports);
    private Task<bool> ProductsAsync(AiCaller c) => _permissions.CanViewAnyAsync(c, PermissionModules.ProductWiseSalesReport);
    private Task<bool> CashAsync(AiCaller c) => _permissions.CanViewAnyAsync(c, PermissionModules.CashFlow);

    public async Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        await SalesAsync(caller) || await ProductsAsync(caller) || await CashAsync(caller);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        if (!AiPeriod.TryRead(AiPeriod.OrThisMonth(arguments), out var period, out var error))
            return error!;

        var from = BusinessTime.StartUtc(period.From);
        var toExclusive = BusinessTime.EndUtc(period.To);
        var warnings = new List<object>();
        void Add(string title, int count, decimal amount, string detail = "") => warnings.Add(new { title, count, amount, detail });

        if (await SalesAsync(caller))
        {
            var invoices = _context.SaleInvoices.AsNoTracking()
                .Where(i => i.BusinessId == caller.BusinessId && !i.IsDeleted
                         && (caller.BranchId <= 0 || i.BranchId == caller.BranchId)
                         && i.SaleDate >= from && i.SaleDate < toExclusive);
            var cancelled = await invoices
                .Where(i => i.Status == SaleInvoiceStatus.Cancelled || i.Status == SaleInvoiceStatus.Voided)
                .Select(i => i.GrandTotal).ToListAsync(cancellationToken);
            var discounts = await invoices
                .Where(i => i.Status == SaleInvoiceStatus.Completed && i.DiscountAmount > 0)
                .Select(i => i.DiscountAmount).ToListAsync(cancellationToken);
            Add("Cancelled or voided invoices", cancelled.Count, cancelled.Sum());
            Add("Invoices with discount", discounts.Count, discounts.Sum());
        }

        if (await ProductsAsync(caller))
        {
            var report = await _reports.GetProductWiseSalesReportAsync(new ReportFilterDto
            {
                BusinessId = caller.BusinessId, BranchId = caller.BranchId, FromDate = period.From, ToDate = period.To,
                PageNumber = 1, PageSize = 50, SortColumn = "margin", SortDirection = "asc"
            });
            var loss = report.Data.Where(r => r.GrossProfit < 0m).ToList();
            Add("Items sold below cost", loss.Count, -loss.Sum(r => r.GrossProfit),
                string.Join(", ", loss.Take(5).Select(r => r.ProductName)));
        }

        if (await CashAsync(caller))
        {
            var shortages = await _context.RegisterSessions.AsNoTracking()
                .Where(s => !s.IsDeleted && s.IsClosed && s.BusinessId == caller.BusinessId
                         && (caller.BranchId <= 0 || s.BranchId == caller.BranchId)
                         && s.SessionDate >= period.From && s.SessionDate < period.ToExclusive && s.Difference < 0)
                .Select(s => s.Difference ?? 0m).ToListAsync(cancellationToken);
            Add("Register shortages", shortages.Count, -shortages.Sum());
        }

        return AiFunctionResult.Ok(new { from = period.FromText, to = period.ToText, warnings });
    }
}

/// <summary>Prices of products, as on the Products screen.</summary>
public sealed class ProductInfoFunction : IAiFunction
{
    private const int MaxRows = 10;

    private readonly POSDbContext _context;
    private readonly IPermissionService _permissions;

    public ProductInfoFunction(POSDbContext context, IPermissionService permissions)
    {
        _context = context;
        _permissions = permissions;
    }

    public string Name => "GetProductInfo";
    public string Label => "Product price";
    public string LabelRomanUrdu => "Item ka rate";
    public string Description =>
        "Sale price, wholesale price and, for those allowed, cost price of products matching a name, code or category, " +
        "with how many products there are. Stock quantity comes from GetInventory.";
    public IReadOnlyList<AiFunctionParameter> Parameters { get; } =
        [new("product", "Name, code or category in Latin letters.", Required: true)];

    public Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        _permissions.CanViewAnyAsync(caller, PermissionModules.Products);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        var search = arguments["product"].Trim();
        var showCost = await _permissions.CanViewAnyAsync(caller, PermissionModules.PurchaseReports, PermissionModules.ProfitLossReport);
        var query = _context.Products.AsNoTracking()
            .Where(p => p.BusinessId == caller.BusinessId && !p.IsDeleted
                     && (caller.BranchId <= 0 || p.BranchId == caller.BranchId)
                     && (p.ProductName.Contains(search) || p.ProductCode.Contains(search) || p.Category.Name.Contains(search)));
        var matching = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(p => p.ProductName).Take(MaxRows)
            .Select(p => new { p.ProductName, p.ProductCode, p.SellingPrice, p.WholesalePrice, p.CostPrice, p.Status })
            .ToListAsync(cancellationToken);

        return AiFunctionResult.Ok(new
        {
            search,
            matching,
            rows = rows.Select(p => new
            {
                name = p.ProductName,
                code = p.ProductCode,
                salePrice = p.SellingPrice,
                wholesalePrice = p.WholesalePrice,
                costPrice = showCost ? p.CostPrice : (decimal?)null,
                active = p.Status
            }).ToList()
        });
    }
}
