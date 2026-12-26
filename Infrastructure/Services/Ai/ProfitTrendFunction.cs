using System.Globalization;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Reports.DTOs;
using POSSystem.Application.Reports.Interfaces;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>The rows of the Profit &amp; Loss report, day by day or month by month.</summary>
public sealed class ProfitTrendFunction : IAiFunction
{
    /// <summary>The report returns at most this many rows.</summary>
    private const int MaxDays = 93;

    private readonly IReportService _reports;
    private readonly IPermissionService _permissions;

    public ProfitTrendFunction(IReportService reports, IPermissionService permissions)
    {
        _reports = reports;
        _permissions = permissions;
    }

    public string Name => "GetProfitTrend";
    public string Label => "Profit chart";
    public string LabelRomanUrdu => "Munafe ka chart";
    public string Description =>
        "Net profit, sales, gross profit and expenses for each day or month of a period, with the best and worst one. " +
        "Use it to see how profit moved or why it changed.";

    public IReadOnlyList<AiFunctionParameter> Parameters { get; } =
    [
        .. AiPeriod.Parameters,
        new("groupBy", "day or month. Long periods are always by month.", Required: false)
    ];

    public Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        _permissions.CanViewAnyAsync(caller, PermissionModules.ProfitLossReport);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        if (!AiPeriod.TryRead(arguments, out var period, out var error))
            return error!;

        arguments.TryGetValue("groupBy", out var groupBy);
        var days = (period.To - period.From).Days + 1;
        var monthly = days > MaxDays || string.Equals(groupBy?.Trim(), "month", StringComparison.OrdinalIgnoreCase);
        if (days > 366 * 5)
            return AiFunctionResult.Fail(AiFunctionStatus.BadRequest,
                "Choose a period of up to five years.", "Paanch saal tak ka period chunein.");

        var report = await _reports.GetProfitLossReportAsync(new ReportFilterDto
        {
            BusinessId = caller.BusinessId,
            BranchId = caller.BranchId,
            FromDate = period.From,
            ToDate = period.To,
            GroupBy = monthly ? "month" : "day",
            PageNumber = 1,
            PageSize = 100,
            SortColumn = "date",
            SortDirection = "asc"
        });
        var found = report.Data.ToDictionary(r => r.Date.Date);

        var rows = Enumerable.Range(0, days)
            .Select(n => period.From.AddDays(n))
            .Select(d => monthly ? new DateTime(d.Year, d.Month, 1) : d)
            .Distinct()
            .Select(d =>
            {
                found.TryGetValue(d, out var row);
                return new
                {
                    label = d.ToString(monthly ? "MMM yyyy" : "d MMM", CultureInfo.InvariantCulture),
                    sales = row?.Revenue ?? 0m,
                    grossProfit = row?.GrossProfit ?? 0m,
                    expenses = row?.Expenses ?? 0m,
                    netProfit = row?.NetProfit ?? 0m
                };
            })
            .ToList();

        return AiFunctionResult.Ok(new
        {
            from = period.FromText,
            to = period.ToText,
            groupBy = monthly ? "month" : "day",
            totalSales = report.Summary.TotalRevenue,
            totalGrossProfit = report.Summary.TotalGrossProfit,
            totalExpenses = report.Summary.TotalExpenses,
            totalNetProfit = report.Summary.TotalNetProfit,
            best = rows.MaxBy(r => r.netProfit),
            worst = rows.MinBy(r => r.netProfit),
            rows
        });
    }
}
