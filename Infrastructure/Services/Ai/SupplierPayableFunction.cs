using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Accounting.Interfaces;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Payments.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>Money owed to suppliers, from the same ledger balances as the Supplier Payable report.</summary>
public sealed class SupplierPayableFunction : IAiFunction
{
    private const int MaxParties = 10;
    private const int MaxBills = 10;
    private const int MaxPayments = 5;

    private readonly POSDbContext _context;
    private readonly IGlReportingRepository _glReporting;
    private readonly IPermissionService _permissions;

    private readonly IInvoicePaymentRepository _payments;

    public SupplierPayableFunction(
        POSDbContext context, IGlReportingRepository glReporting,
        IInvoicePaymentRepository payments, IPermissionService permissions)
    {
        _payments = payments;
        _context = context;
        _glReporting = glReporting;
        _permissions = permissions;
    }

    public string Name => "GetSupplierPayable";
    public string Label => "Payable to suppliers";
    public string LabelRomanUrdu => "Suppliers ko dena hai";
    public string Description =>
        "Total the business owes its suppliers, how many suppliers there are and the 10 owed the most, " +
        "with the oldest unpaid purchase bills and the latest payments made. " +
        "Give a supplier name to get only the matching suppliers.";
    public IReadOnlyList<AiFunctionParameter> Parameters { get; } =
        [new("supplier", "Only suppliers whose name, code or phone contains this, in Latin letters.", Required: false)];

    public Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        _permissions.CanViewAnyAsync(caller, PermissionModules.SupplierPayableReport);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        var query = _context.Suppliers.AsNoTracking()
            .Where(s => s.BusinessId == caller.BusinessId && !s.IsDeleted);
        if (caller.BranchId > 0)
            query = query.Where(s => s.BranchId == caller.BranchId);

        arguments.TryGetValue("supplier", out var search);
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
            query = query.Where(s => s.Name.Contains(search) || s.SupplierCode.Contains(search) || s.Phone.Contains(search));

        var suppliers = await query
            .Select(s => new { s.Id, s.Name, s.SupplierCode, s.AccountId })
            .ToListAsync(cancellationToken);
        var balances = await _glReporting.GetAccountBalancesAsync(
            suppliers.Where(s => s.AccountId != null).Select(s => s.AccountId!.Value).Distinct().ToList(),
            creditNormal: true, caller.BranchId > 0 ? caller.BranchId : null);

        var rows = suppliers
            .Select(s => new
            {
                name = s.Name,
                code = s.SupplierCode,
                balance = s.AccountId is int id ? balances.GetValueOrDefault(id) : 0m
            })
            .ToList();
        var owed = rows.Where(r => r.balance > 0.005m).OrderByDescending(r => r.balance).ToList();

        var supplierIds = suppliers.Select(s => s.Id).ToList();
        var purchases = await _context.Purchases.AsNoTracking()
            .Where(p => p.BusinessId == caller.BusinessId && !p.IsDeleted && p.Status == PurchaseStatus.Posted
                     // A cash purchase was paid on the spot and has no payment record.
                     && p.IsCreditPurchase
                     && supplierIds.Contains(p.SupplierId)
                     && (caller.BranchId <= 0 || p.BranchId == caller.BranchId))
            .Select(p => new { p.Id, p.BranchId, p.InvoiceNo, p.PurchaseDate, p.TotalAmount, Supplier = p.Supplier.Name })
            .ToListAsync(cancellationToken);
        // Paid amounts come from the same place as the Purchase report's balance column.
        var paid = new Dictionary<int, decimal>();
        foreach (var branch in purchases.GroupBy(p => p.BranchId))
            foreach (var item in await _payments.GetPaidTotalsForPurchasesAsync(branch.Select(p => p.Id), caller.BusinessId, branch.Key))
                paid[item.Key] = item.Value;
        var unpaid = purchases
            .Select(p => new
            {
                billNo = p.InvoiceNo,
                supplier = p.Supplier,
                date = BusinessTime.DayOf(p.PurchaseDate).ToString("yyyy-MM-dd"),
                total = p.TotalAmount,
                due = p.TotalAmount - paid.GetValueOrDefault(p.Id)
            })
            .Where(b => b.due > 0.005m)
            .OrderBy(b => b.date)
            .ToList();

        var payments = await _context.InvoicePayments.AsNoTracking()
            .Where(p => p.BusinessId == caller.BusinessId && !p.IsDeleted && !p.IsReversed
                     && p.Module == InvoicePaymentModule.Purchase
                     && p.SupplierId != null && supplierIds.Contains(p.SupplierId.Value)
                     && (caller.BranchId <= 0 || p.BranchId == caller.BranchId))
            .OrderByDescending(p => p.PaymentDate).ThenByDescending(p => p.Id)
            .Take(MaxPayments)
            .Select(p => new { Supplier = p.Supplier!.Name, p.PaymentDate, p.Amount, p.PaymentType })
            .ToListAsync(cancellationToken);

        return AiFunctionResult.Ok(new
        {
            search,
            supplierCount = rows.Count,
            totalPayable = owed.Sum(r => r.balance),
            suppliersOwed = owed.Count,
            totalAdvance = -rows.Where(r => r.balance < -0.005m).Sum(r => r.balance),
            top = owed.Take(MaxParties).ToList(),
            unpaidBillCount = unpaid.Count,
            unpaidBills = unpaid.Take(MaxBills).ToList(),
            latestPayments = payments.Select(p => new
            {
                supplier = p.Supplier,
                date = BusinessTime.DayOf(p.PaymentDate).ToString("yyyy-MM-dd"),
                amount = p.Amount,
                method = Enum.IsDefined(p.PaymentType) ? p.PaymentType.ToString() : "Cash"
            }).ToList()
        });
    }
}
