using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>Who buys, who stopped buying, who is new and who paid.</summary>
public sealed class CustomerInsightsFunction : IAiFunction
{
    private const int MaxRows = 10;
    private const int DefaultDays = 30;

    private readonly POSDbContext _context;
    private readonly IPermissionService _permissions;

    public CustomerInsightsFunction(POSDbContext context, IPermissionService permissions)
    {
        _context = context;
        _permissions = permissions;
    }

    public string Name => "GetCustomerInsights";
    public string Label => "Customer activity";
    public string LabelRomanUrdu => "Customers ki kharidari";
    public string Description =>
        "Named customers (not walk-in). view top: who bought most in a period. frequent: who came most often. " +
        "inactive: who has not bought for some days. new: added in the period. payments: money received from them.";

    public IReadOnlyList<AiFunctionParameter> Parameters { get; } =
    [
        .. AiPeriod.MonthParameters,
        new("view", "top (default), frequent, inactive, new or payments.", Required: false),
        new("days", "For inactive: days without a purchase, default 30.", Required: false)
    ];

    public async Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        await _permissions.CanViewAnyAsync(caller, PermissionModules.Customers) &&
        await _permissions.CanViewAnyAsync(caller, PermissionModules.SalesReports, PermissionModules.CustomerOutstandingReport);

    private sealed record Row(string Name, decimal? Amount, int Count, string? Date);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        if (!AiPeriod.TryRead(AiPeriod.OrThisMonth(arguments), out var period, out var error))
            return error!;

        arguments.TryGetValue("view", out var view);
        view = view?.Trim().ToLowerInvariant() switch
        {
            "frequent" => "frequent",
            "inactive" => "inactive",
            "new" => "new",
            "payments" => "payments",
            _ => "top"
        };
        var days = arguments.TryGetValue("days", out var text) && int.TryParse(text, out var n)
            ? Math.Clamp(n, 1, 3650)
            : DefaultDays;

        var customers = _context.Customers.AsNoTracking()
            .Where(c => c.BusinessId == caller.BusinessId && !c.IsDeleted && !c.IsWalkIn);
        if (caller.BranchId > 0)
            customers = customers.Where(c => c.BranchId == caller.BranchId);
        var sales = _context.SaleInvoices.AsNoTracking()
            .Where(i => i.BusinessId == caller.BusinessId && !i.IsDeleted && i.Status == SaleInvoiceStatus.Completed
                     && i.CustomerId != null && !i.Customer!.IsWalkIn
                     && (caller.BranchId <= 0 || i.BranchId == caller.BranchId));

        var from = BusinessTime.StartUtc(period.From);
        var toExclusive = BusinessTime.EndUtc(period.To);
        static string Day(DateTime moment) => BusinessTime.DayOf(moment).ToString("yyyy-MM-dd");

        List<Row> rows;
        int matching;
        decimal? total = null;

        if (view == "inactive")
        {
            var cutoff = BusinessTime.StartUtc(BusinessTime.Today.AddDays(1 - days));
            var last = await sales.GroupBy(i => i.CustomerId!.Value)
                .Select(g => new { Id = g.Key, Last = g.Max(x => x.SaleDate) })
                .ToDictionaryAsync(x => x.Id, x => x.Last, cancellationToken);
            var all = await customers.Where(c => c.Status).Select(c => new { c.Id, c.Name }).ToListAsync(cancellationToken);
            var idle = all.Where(c => !last.TryGetValue(c.Id, out var at) || at < cutoff)
                .Select(c => new { c.Name, Last = last.TryGetValue(c.Id, out var at) ? at : (DateTime?)null })
                // Those who bought once and stopped come first, the longest gone on top.
                .OrderBy(c => c.Last == null).ThenBy(c => c.Last)
                .ToList();
            matching = idle.Count;
            rows = idle.Take(MaxRows).Select(c => new Row(c.Name, null, 0, c.Last is DateTime at ? Day(at) : null)).ToList();
        }
        else if (view == "new")
        {
            var added = await customers.Where(c => c.CreatedAt >= from && c.CreatedAt < toExclusive)
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new { c.Name, c.CreatedAt })
                .ToListAsync(cancellationToken);
            matching = added.Count;
            rows = added.Take(MaxRows).Select(c => new Row(c.Name, null, 0, Day(c.CreatedAt))).ToList();
        }
        else if (view == "payments")
        {
            var ids = await customers.Select(c => c.Id).ToListAsync(cancellationToken);
            // Money taken at the till with the sale itself is part of the sale, not a later payment.
            var paid = await _context.InvoicePayments.AsNoTracking()
                .Where(p => p.BusinessId == caller.BusinessId && !p.IsDeleted && !p.IsReversed
                         && p.Module == InvoicePaymentModule.Sale && p.Category != InvoicePaymentCategory.PosSale
                             && p.Category != InvoicePaymentCategory.ReturnCredit
                         && p.CustomerId != null && ids.Contains(p.CustomerId.Value)
                         && (caller.BranchId <= 0 || p.BranchId == caller.BranchId)
                         && p.PaymentDate >= from && p.PaymentDate < toExclusive)
                .Select(p => new { p.Customer!.Name, p.Amount, p.PaymentDate })
                .ToListAsync(cancellationToken);
            total = paid.Sum(p => p.Amount);
            var grouped = paid.GroupBy(p => p.Name)
                .Select(g => new Row(g.Key, g.Sum(x => x.Amount), g.Count(), Day(g.Max(x => x.PaymentDate))))
                .OrderByDescending(r => r.Amount).ToList();
            matching = grouped.Count;
            rows = grouped.Take(MaxRows).ToList();
        }
        else
        {
            var bought = await sales.Where(i => i.SaleDate >= from && i.SaleDate < toExclusive)
                .Select(i => new { i.Customer!.Name, i.GrandTotal, i.SaleDate })
                .ToListAsync(cancellationToken);
            total = bought.Sum(b => b.GrandTotal);
            var grouped = bought.GroupBy(b => b.Name)
                .Select(g => new Row(g.Key, g.Sum(x => x.GrandTotal), g.Count(), Day(g.Max(x => x.SaleDate))))
                .ToList();
            matching = grouped.Count;
            rows = (view == "frequent"
                    ? grouped.OrderByDescending(r => r.Count).ThenByDescending(r => r.Amount)
                    : grouped.OrderByDescending(r => r.Amount))
                .Take(MaxRows).ToList();
        }

        return AiFunctionResult.Ok(new
        {
            view,
            from = period.FromText,
            to = period.ToText,
            days,
            matching,
            total,
            rows = rows.Select(r => new { name = r.Name, amount = r.Amount, times = r.Count, lastDate = r.Date }).ToList()
        });
    }
}
