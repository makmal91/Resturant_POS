using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Reports.DTOs;
using POSSystem.Application.Reports.Interfaces;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>The figures of the Profit &amp; Loss report screen.</summary>
public sealed class ProfitLossFunction : IAiFunction
{
    private readonly IReportService _reports;
    private readonly IPermissionService _permissions;

    public ProfitLossFunction(IReportService reports, IPermissionService permissions)
    {
        _reports = reports;
        _permissions = permissions;
    }

    public string Name => "GetProfitLoss";
    public string Label => "Profit / Loss";
    public string LabelRomanUrdu => "Munafa / Nuqsan";
    public string Description =>
        "Profit or loss for a day or period: sales revenue, cost of goods sold, gross profit, expenses and net profit. " +
        "A negative net profit is a loss. Includes margins and the same figures for an earlier period with the change in percent.";
    public IReadOnlyList<AiFunctionParameter> Parameters => AiPeriod.ComparedParameters;

    public Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        _permissions.CanViewAnyAsync(caller, PermissionModules.ProfitLossReport);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        if (!AiPeriod.TryRead(arguments, out var period, out var error))
            return error!;
        if (!AiPeriod.TryReadComparison(arguments, period, out var before, out error))
            return error!;

        var statement = await StatementAsync(period, caller);
        var summary = statement.Summary;
        var previous = (await StatementAsync(before, caller)).Summary;

        return AiFunctionResult.Ok(new
        {
            from = period.FromText,
            to = period.ToText,
            branch = statement.BranchName,
            revenue = summary.TotalRevenue,
            costOfGoodsSold = summary.TotalCostOfGoodsSold,
            grossProfit = summary.TotalGrossProfit,
            expenses = summary.TotalExpenses,
            netProfit = summary.TotalNetProfit,
            // Expenses also holds stock lost by adjustments, so the parts are listed.
            expenseBreakdown = statement.ExpenseLines.Take(8).Select(l => new { name = l.CategoryName, amount = l.Amount }).ToList(),
            invoiceCount = summary.TotalSalesCount,
            grossMarginPercent = Margin(summary.TotalGrossProfit, summary.TotalRevenue),
            netMarginPercent = Margin(summary.TotalNetProfit, summary.TotalRevenue),
            previous = new
            {
                from = before.FromText,
                to = before.ToText,
                revenue = previous.TotalRevenue,
                grossProfit = previous.TotalGrossProfit,
                expenses = previous.TotalExpenses,
                netProfit = previous.TotalNetProfit
            },
            revenueChangePercent = AiPeriod.ChangePercent(summary.TotalRevenue, previous.TotalRevenue),
            netProfitChangePercent = AiPeriod.ChangePercent(summary.TotalNetProfit, previous.TotalNetProfit)
        });
    }

    private Task<ProfitLossStatementDto> StatementAsync(AiPeriod period, AiCaller caller) =>
        _reports.GetProfitLossStatementAsync(new ReportFilterDto
        {
            BusinessId = caller.BusinessId,
            BranchId = caller.BranchId,
            FromDate = period.From,
            ToDate = period.To
        });

    private static decimal? Margin(decimal profit, decimal revenue) =>
        revenue == 0m ? null : Math.Round(profit / revenue * 100m, 1);
}
