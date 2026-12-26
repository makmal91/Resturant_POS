using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Accounting.Interfaces;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>Money customers owe, from the same ledger balances as the Customer Outstanding report.</summary>
public sealed class CustomerCreditFunction : IAiFunction
{
    private const int MaxParties = 10;

    private readonly POSDbContext _context;
    private readonly IGlReportingRepository _glReporting;
    private readonly IPermissionService _permissions;

    public CustomerCreditFunction(POSDbContext context, IGlReportingRepository glReporting, IPermissionService permissions)
    {
        _context = context;
        _glReporting = glReporting;
        _permissions = permissions;
    }

    public string Name => "GetCustomerCredit";
    public string Label => "Customers' credit";
    public string LabelRomanUrdu => "Customers ka udhaar";
    public string Description =>
        "Total credit (money customers owe the business), how many customers owe, and the 10 who owe the most. " +
        "Use GetCustomerBalance for one named customer.";
    public IReadOnlyList<AiFunctionParameter> Parameters => Array.Empty<AiFunctionParameter>();

    public Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        _permissions.CanViewAnyAsync(caller, PermissionModules.CustomerOutstandingReport);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        var query = _context.Customers.AsNoTracking()
            .Where(c => c.BusinessId == caller.BusinessId && !c.IsDeleted && c.AccountId != null);
        if (caller.BranchId > 0)
            query = query.Where(c => c.BranchId == caller.BranchId);

        var customers = await query
            .Select(c => new { c.Name, c.CustomerCode, AccountId = c.AccountId!.Value, c.OpeningBalance })
            .ToListAsync(cancellationToken);
        var balances = await _glReporting.GetAccountBalancesAsync(
            customers.Select(c => c.AccountId).Distinct().ToList(), creditNormal: false,
            caller.BranchId > 0 ? caller.BranchId : null);

        var rows = customers
            .Select(c => new { name = c.Name, code = c.CustomerCode, balance = balances.GetValueOrDefault(c.AccountId) })
            .ToList();
        var owing = rows.Where(r => r.balance > 0.005m).OrderByDescending(r => r.balance).ToList();

        return AiFunctionResult.Ok(new
        {
            totalCredit = owing.Sum(r => r.balance),
            customersOwing = owing.Count,
            // Money paid ahead: the business owes these customers.
            totalAdvance = -rows.Where(r => r.balance < -0.005m).Sum(r => r.balance),
            top = owing.Take(MaxParties).ToList(),
            // Opening balances are saved on the customer but never posted to the ledger, so no screen counts them.
            openingBalanceNotIncluded = customers.Sum(c => c.OpeningBalance)
        });
    }
}
