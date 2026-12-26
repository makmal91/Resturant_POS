using System.Globalization;
using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Accounting.Interfaces;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>Money that came into and left the cash and bank accounts, from the books.</summary>
public sealed class CashFlowFunction : IAiFunction
{
    private readonly POSDbContext _context;
    private readonly IGlAccountRepository _accounts;
    private readonly IGlReportingRepository _glReporting;
    private readonly IPermissionService _permissions;

    public CashFlowFunction(
        POSDbContext context, IGlAccountRepository accounts,
        IGlReportingRepository glReporting, IPermissionService permissions)
    {
        _context = context;
        _accounts = accounts;
        _glReporting = glReporting;
        _permissions = permissions;
    }

    public string Name => "GetCashFlow";
    public string Label => "Cash flow";
    public string LabelRomanUrdu => "Paisa aaya aur gaya";
    public string Description =>
        "Money received and paid out of cash and bank together in a period, by kind, with opening and closing balance " +
        "and register shortages and excesses.";
    public IReadOnlyList<AiFunctionParameter> Parameters => AiPeriod.MonthParameters;

    public Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        _permissions.CanViewAnyAsync(caller, PermissionModules.CashFlow);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        if (!AiPeriod.TryRead(AiPeriod.OrThisMonth(arguments), out var period, out var error))
            return error!;

        var accountIds = new List<int>();
        foreach (var name in new[] { GlAccountDefaults.Cash, GlAccountDefaults.Bank })
        {
            if (await _accounts.GetAccountIdByNameAsync(name) is int root)
                accountIds.AddRange(await _accounts.GetDescendantAccountIdsAsync(root));
        }

        int? branch = caller.BranchId > 0 ? caller.BranchId : null;
        var opening = (await _glReporting.GetAccountBalancesAsync(
            accountIds, creditNormal: false, branch, period.From.AddDays(-1))).Values.Sum();

        var from = BusinessTime.StartUtc(period.From);
        var toExclusive = BusinessTime.EndUtc(period.To);
        var lines = await _context.GlTransactions.AsNoTracking()
            // Ledger lines carry a branch only, as on the other finance screens.
            .Where(t => t.IsActive
                     && (branch == null || t.BranchId == branch)
                     && accountIds.Contains(t.AccountId)
                     && t.Date >= from && t.Date < toExclusive)
            .Select(t => new { t.GroupId, t.TransactionType, t.Date, t.DebitAmount, t.CreditAmount })
            .ToListAsync(cancellationToken);

        // Netted per journal, so moving money between cash and bank is neither received nor paid.
        var journals = lines.GroupBy(l => l.GroupId)
            .Select(g => new
            {
                Type = g.First().TransactionType,
                Day = BusinessTime.DayOf(g.First().Date),
                Net = g.Sum(l => l.DebitAmount - l.CreditAmount)
            })
            .Where(j => j.Net != 0m)
            .ToList();
        var moneyIn = journals.Where(j => j.Net > 0).Sum(j => j.Net);
        var moneyOut = -journals.Where(j => j.Net < 0).Sum(j => j.Net);

        static string Kind(GlTransactionType type) => type switch
        {
            GlTransactionType.Sale => "Sales",
            GlTransactionType.Receipt => "From customers",
            GlTransactionType.Payment => "To suppliers",
            GlTransactionType.Purchase => "Cash purchases",
            GlTransactionType.Expense => "Expenses",
            GlTransactionType.Reversal => "Cancellations",
            _ => "Other entries"
        };

        var sessions = _context.RegisterSessions.AsNoTracking()
            .Where(s => !s.IsDeleted && s.IsClosed && s.SessionDate >= period.From && s.SessionDate < period.ToExclusive);
        sessions = branch == null
            ? sessions.Where(s => s.BusinessId == caller.BusinessId)
            : sessions.Where(s => s.BranchId == branch);
        var differences = await sessions.Select(s => s.Difference ?? 0m).ToListAsync(cancellationToken);

        return AiFunctionResult.Ok(new
        {
            from = period.FromText,
            to = period.ToText,
            opening,
            moneyIn,
            moneyOut,
            closing = opening + moneyIn - moneyOut,
            received = journals.Where(j => j.Net > 0).GroupBy(j => Kind(j.Type))
                .Select(g => new { kind = g.Key, amount = g.Sum(j => j.Net) })
                .OrderByDescending(x => x.amount).ToList(),
            paid = journals.Where(j => j.Net < 0).GroupBy(j => Kind(j.Type))
                .Select(g => new { kind = g.Key, amount = -g.Sum(j => j.Net) })
                .OrderByDescending(x => x.amount).ToList(),
            days = journals.GroupBy(j => j.Day).OrderByDescending(g => g.Key).Take(31).OrderBy(g => g.Key)
                .Select(g => new { label = g.Key.ToString("d MMM", CultureInfo.InvariantCulture), net = g.Sum(j => j.Net) })
                .ToList(),
            registerShortage = -differences.Where(d => d < 0).Sum(),
            registerExcess = differences.Where(d => d > 0).Sum()
        });
    }
}
