using POSSystem.Domain;
using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>Expense entries: the total, the categories and the largest ones.</summary>
public sealed class ExpensesFunction : IAiFunction
{
    private const int MaxCategories = 10;
    private const int MaxLargest = 5;

    private readonly POSDbContext _context;
    private readonly IPermissionService _permissions;

    public ExpensesFunction(POSDbContext context, IPermissionService permissions)
    {
        _context = context;
        _permissions = permissions;
    }

    public string Name => "GetExpenses";
    public string Label => "Expenses";
    public string LabelRomanUrdu => "Kharche";
    public string Description =>
        "Expenses entered for a day or period: total, amount per category and the largest individual expenses.";
    public IReadOnlyList<AiFunctionParameter> Parameters { get; } =
    [
        .. AiPeriod.MonthParameters,
        .. AiPeriod.ComparedParameters.Skip(2)
    ];

    public Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        _permissions.CanViewAnyAsync(caller, PermissionModules.Expenses, PermissionModules.ProfitLossReport);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        if (!AiPeriod.TryRead(AiPeriod.OrThisMonth(arguments), out var period, out var error)
            || !AiPeriod.TryReadComparison(arguments, period, out var earlier, out error))
            return error!;

        var from = BusinessTime.StartUtc(period.From);
        var toExclusive = BusinessTime.EndUtc(period.To);
        var query = _context.Expenses.AsNoTracking()
            .Where(e => e.BusinessId == caller.BusinessId && !e.IsDeleted
                     && e.ExpenseDate >= from && e.ExpenseDate < toExclusive);
        if (caller.BranchId > 0)
            query = query.Where(e => e.BranchId == caller.BranchId);

        var categories = await query
            .GroupBy(e => e.ExpenseCategory.Name)
            .Select(g => new { category = g.Key, amount = g.Sum(x => x.Amount), count = g.Count() })
            .ToListAsync(cancellationToken);

        var earlierFrom = BusinessTime.StartUtc(earlier.From);
        var earlierTo = BusinessTime.EndUtc(earlier.To);
        var before = await _context.Expenses.AsNoTracking()
            .Where(e => e.BusinessId == caller.BusinessId && !e.IsDeleted
                     && (caller.BranchId <= 0 || e.BranchId == caller.BranchId)
                     && e.ExpenseDate >= earlierFrom && e.ExpenseDate < earlierTo)
            .GroupBy(e => e.ExpenseCategory.Name)
            .Select(g => new { category = g.Key, amount = g.Sum(x => x.Amount) })
            .ToDictionaryAsync(x => x.category, x => x.amount, cancellationToken);
        var total = categories.Sum(c => c.amount);

        var largest = await query
            .OrderByDescending(e => e.Amount)
            .Take(MaxLargest)
            .Select(e => new { e.ExpenseDate, category = e.ExpenseCategory.Name, e.Description, e.Amount })
            .ToListAsync(cancellationToken);

        return AiFunctionResult.Ok(new
        {
            from = period.FromText,
            to = period.ToText,
            total,
            previous = new { from = earlier.FromText, to = earlier.ToText, total = before.Values.Sum() },
            changePercent = AiPeriod.ChangePercent(total, before.Values.Sum()),
            count = categories.Sum(c => c.count),
            categories = categories.OrderByDescending(c => c.amount).Take(MaxCategories)
                .Select(c => new { c.category, c.amount, c.count, amountBefore = before.GetValueOrDefault(c.category) })
                .ToList(),
            largest = largest.Select(e => new
            {
                date = e.ExpenseDate.ToString("yyyy-MM-dd"),
                e.category,
                description = e.Description,
                amount = e.Amount
            }).ToList()
        });
    }
}
