using System.Globalization;
using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>Completed invoices split by time, payment, category, customer or cashier, as on the Sales report.</summary>
public sealed class SalesBreakdownFunction : IAiFunction
{
    private const int MaxNamed = 10;
    private static readonly string[] Modules = [PermissionModules.Dashboard, PermissionModules.SalesReports];
    private static readonly string[] Groups = ["day", "month", "hour", "weekday", "payment", "category", "customer", "cashier"];

    private readonly POSDbContext _context;
    private readonly IPermissionService _permissions;

    public SalesBreakdownFunction(POSDbContext context, IPermissionService permissions)
    {
        _context = context;
        _permissions = permissions;
    }

    public string Name => "GetSalesBreakdown";
    public string Label => "Sales chart";
    public string LabelRomanUrdu => "Sales ka chart";
    public string Description =>
        "Sales of a period split into parts, with total discount and tax. Use it for trends, the best day, peak hours, " +
        "cash, card and credit sales, or sales by category, top customers or cashiers.";

    public IReadOnlyList<AiFunctionParameter> Parameters { get; } =
    [
        .. AiPeriod.Parameters,
        new("groupBy", "day, month, hour, weekday, payment, category, customer or cashier. " +
            "Leave out to get hours for one day, days for a few weeks, months for longer.", Required: false)
    ];

    public Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        _permissions.CanViewAnyAsync(caller, Modules);

    private sealed record Row(string Label, decimal Amount, int Count);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        if (!AiPeriod.TryRead(arguments, out var period, out var error))
            return error!;

        arguments.TryGetValue("groupBy", out var groupBy);
        groupBy = groupBy?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(groupBy))
        {
            var days = (period.To - period.From).Days + 1;
            groupBy = days == 1 ? "hour" : days <= 62 ? "day" : "month";
        }
        if (!Groups.Contains(groupBy))
            return AiFunctionResult.Fail(AiFunctionStatus.BadRequest,
                "Sales cannot be split that way.", "Is tarah se sales taqseem nahi ho sakti.");

        var from = BusinessTime.StartUtc(period.From);
        var toExclusive = BusinessTime.EndUtc(period.To);
        var invoices = _context.SaleInvoices.AsNoTracking()
            .Where(i => i.BusinessId == caller.BusinessId && !i.IsDeleted
                     && i.Status == SaleInvoiceStatus.Completed
                     && i.SaleDate >= from && i.SaleDate < toExclusive);
        if (caller.BranchId > 0)
            invoices = invoices.Where(i => i.BranchId == caller.BranchId);

        var totals = await invoices
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Amount = g.Sum(x => x.GrandTotal),
                Count = g.Count(),
                Discount = g.Sum(x => x.DiscountAmount),
                Tax = g.Sum(x => x.TaxAmount),
                Cash = g.Sum(x => x.CashAmount),
                Card = g.Sum(x => x.CardAmount),
                Credit = g.Sum(x => x.IsCreditSale ? x.GrandTotal : 0m),
                CreditCount = g.Sum(x => x.IsCreditSale ? 1 : 0)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var rows = totals is null
            ? new List<Row>()
            : groupBy == "payment"
                ? new List<Row>
                {
                    new("Cash", totals.Cash, 0),
                    new("Card", totals.Card, 0),
                    new("Credit", totals.Credit, totals.CreditCount)
                }
                : await RowsAsync(groupBy, invoices, period, cancellationToken);

        return AiFunctionResult.Ok(new
        {
            from = period.FromText,
            to = period.ToText,
            groupBy,
            total = totals?.Amount ?? 0m,
            invoiceCount = totals?.Count ?? 0,
            discount = totals?.Discount ?? 0m,
            tax = totals?.Tax ?? 0m,
            rows = rows.Select(r => new { label = r.Label, amount = r.Amount, invoices = r.Count }).ToList()
        });
    }

    private async Task<List<Row>> RowsAsync(
        string groupBy, IQueryable<SaleInvoice> invoices, AiPeriod period, CancellationToken cancellationToken)
    {
        var minutes = BusinessTime.OffsetMinutes;

        if (groupBy is "day" or "month" or "weekday")
        {
            var days = (await invoices
                    .GroupBy(i => i.SaleDate.AddMinutes(minutes).Date)
                    .Select(g => new { Day = g.Key, Amount = g.Sum(x => x.GrandTotal), Count = g.Count() })
                    .ToListAsync(cancellationToken))
                .ToDictionary(x => x.Day, x => (x.Amount, x.Count));

            // Days without a sale are listed too, so that a chart shows the gaps.
            var calendar = Enumerable.Range(0, (period.To - period.From).Days + 1).Select(n => period.From.AddDays(n));
            var grouped = groupBy switch
            {
                "month" => calendar.GroupBy(d => d.ToString("MMM yyyy", CultureInfo.InvariantCulture)),
                "weekday" => calendar.OrderBy(d => ((int)d.DayOfWeek + 6) % 7)
                    .GroupBy(d => d.DayOfWeek.ToString()),
                _ => calendar.GroupBy(d => d.ToString("d MMM", CultureInfo.InvariantCulture))
            };
            return grouped
                .Select(g => new Row(g.Key,
                    g.Sum(d => days.TryGetValue(d, out var v) ? v.Amount : 0m),
                    g.Sum(d => days.TryGetValue(d, out var v) ? v.Count : 0)))
                .ToList();
        }

        if (groupBy == "hour")
        {
            var hours = await invoices
                .GroupBy(i => i.SaleDate.AddMinutes(minutes).Hour)
                .Select(g => new { g.Key, Amount = g.Sum(x => x.GrandTotal), Count = g.Count() })
                .ToListAsync(cancellationToken);
            return hours.OrderBy(h => h.Key)
                .Select(h => new Row($"{h.Key:00}:00", h.Amount, h.Count))
                .ToList();
        }

        if (groupBy == "category")
        {
            var categories = await _context.SaleInvoiceItems.AsNoTracking()
                .Where(item => !item.IsDeleted && invoices.Any(i => i.Id == item.SaleInvoiceId))
                .GroupBy(item => item.Product.Category.Name)
                .Select(g => new { g.Key, Amount = g.Sum(x => x.LineTotal), Count = g.Select(x => x.SaleInvoiceId).Distinct().Count() })
                .OrderByDescending(x => x.Amount)
                .Take(MaxNamed)
                .ToListAsync(cancellationToken);
            return categories.Select(c => new Row(c.Key ?? "No category", c.Amount, c.Count)).ToList();
        }

        var names = groupBy == "customer"
            ? invoices.Select(i => new { Name = i.Customer != null ? i.Customer.Name : "Walk-in", i.GrandTotal })
            : invoices.Select(i => new { Name = i.CashierName ?? "Unknown", i.GrandTotal });
        var top = await names
            .GroupBy(x => x.Name)
            .Select(g => new { g.Key, Amount = g.Sum(x => x.GrandTotal), Count = g.Count() })
            .OrderByDescending(x => x.Amount)
            .Take(MaxNamed)
            .ToListAsync(cancellationToken);
        return top.Select(t => new Row(t.Key, t.Amount, t.Count)).ToList();
    }
}
