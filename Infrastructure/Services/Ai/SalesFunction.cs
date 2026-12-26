using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Accounting.Interfaces;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>
/// Dashboard or sales report users get the branch total, the same figure the dashboard shows.
/// Users who only sell (POS, sales, orders) get their own invoices, like "my sales summary".
/// </summary>
public sealed class SalesFunction : IAiFunction
{
    private static readonly string[] BranchTotalModules = [PermissionModules.Dashboard, PermissionModules.SalesReports];
    private static readonly string[] OwnSalesModules = [PermissionModules.PosBilling, PermissionModules.Sales, PermissionModules.Orders];

    private readonly POSDbContext _context;
    private readonly IGlReportingRepository _glReporting;
    private readonly IPermissionService _permissions;

    public SalesFunction(POSDbContext context, IGlReportingRepository glReporting, IPermissionService permissions)
    {
        _context = context;
        _glReporting = glReporting;
        _permissions = permissions;
    }

    public string Name => "GetSales";
    public string Label => "Sales";
    public string LabelRomanUrdu => "Sales";
    public string Description =>
        "Total sales amount and number of invoices for a day or period, for the selected branch, " +
        "with the same figures for an earlier period and the change in percent. " +
        "When scope is 'mine' the figures cover only the current user's own invoices. " +
        "It is not the cash in hand or a bank balance; GetCashAndBank gives those.";
    public IReadOnlyList<AiFunctionParameter> Parameters => AiPeriod.ComparedParameters;

    public async Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        await _permissions.CanViewAnyAsync(caller, BranchTotalModules) ||
        // "My sales" needs one branch, as on the my sales summary screen.
        (caller.BranchId > 0 && await _permissions.CanViewAnyAsync(caller, OwnSalesModules));

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        if (!AiPeriod.TryRead(arguments, out var period, out var error))
            return error!;
        if (!AiPeriod.TryReadComparison(arguments, period, out var before, out error))
            return error!;

        var branchTotal = await _permissions.CanViewAnyAsync(caller, BranchTotalModules);
        var current = await TotalsAsync(period, branchTotal, caller, cancellationToken);
        var previous = await TotalsAsync(before, branchTotal, caller, cancellationToken);

        return AiFunctionResult.Ok(new
        {
            scope = branchTotal ? (caller.BranchId > 0 ? "branch" : "all branches") : "mine",
            from = period.FromText,
            to = period.ToText,
            totalSales = current.Total,
            invoiceCount = current.Invoices,
            averageInvoice = current.Invoices == 0 ? 0m : Math.Round(current.Total / current.Invoices, 2),
            previous = new { from = before.FromText, to = before.ToText, totalSales = previous.Total, invoiceCount = previous.Invoices },
            changePercent = AiPeriod.ChangePercent(current.Total, previous.Total)
        });
    }

    private async Task<(decimal Total, int Invoices)> TotalsAsync(
        AiPeriod period, bool branchTotal, AiCaller caller, CancellationToken cancellationToken)
    {
        var from = BusinessTime.StartUtc(period.From);
        var toExclusive = BusinessTime.EndUtc(period.To);

        var invoices = _context.SaleInvoices.AsNoTracking()
            .Where(i => i.BusinessId == caller.BusinessId
                     && i.Status == SaleInvoiceStatus.Completed
                     && i.SaleDate >= from && i.SaleDate < toExclusive);
        if (caller.BranchId > 0)
            invoices = invoices.Where(i => i.BranchId == caller.BranchId);

        decimal total;
        if (branchTotal)
        {
            total = await _glReporting.GetSubtreePeriodNetAsync(
                caller.BranchId > 0 ? caller.BranchId : null, GlAccountDefaults.Sales, creditNormal: true, period.From, period.To);
        }
        else
        {
            var user = await _context.Users.AsNoTracking()
                .Where(u => u.Id == caller.UserId)
                .Select(u => new { u.FullName, u.Username })
                .FirstOrDefaultAsync(cancellationToken);
            var fullName = user?.FullName;
            var username = user?.Username;

            invoices = invoices.Where(i => i.CreatedBy == caller.UserId
                || (i.CashierName != null && (i.CashierName == fullName || i.CashierName == username)));
            total = await invoices.SumAsync(i => (decimal?)i.GrandTotal, cancellationToken) ?? 0m;
        }

        return (total, await invoices.CountAsync(cancellationToken));
    }
}
