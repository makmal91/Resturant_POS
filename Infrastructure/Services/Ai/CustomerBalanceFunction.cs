using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Customer.Interfaces;
using POSSystem.Application.Ledger.Interfaces;

namespace POSSystem.Infrastructure.Services.Ai;

public sealed class CustomerBalanceFunction : IAiFunction
{
    private const string CustomerArgument = "customer";
    private const int MaxMatches = 5;

    private readonly ICustomerRepository _customers;
    private readonly IPartyLedgerService _ledger;
    private readonly IPermissionService _permissions;

    public CustomerBalanceFunction(ICustomerRepository customers, IPartyLedgerService ledger, IPermissionService permissions)
    {
        _customers = customers;
        _ledger = ledger;
        _permissions = permissions;
    }

    public string Name => "GetCustomerBalance";
    public string Label => "Customer balance";
    public string LabelRomanUrdu => "Customer ka balance";
    public string Description =>
        "The outstanding balance of one customer. A positive balance is money the customer owes the business.";
    public IReadOnlyList<AiFunctionParameter> Parameters { get; } =
        [new(CustomerArgument, "Customer name, phone number or code, written in Latin letters.", Required: true)];

    public Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        _permissions.CanViewAnyAsync(caller,
            PermissionModules.PartyLedger, "PartyLedger.CustomerLedger", PermissionModules.CustomerOutstandingReport);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        // Balances are kept per branch, as on the ledger screen.
        if (caller.BranchId <= 0)
            return AiFunctionResult.Fail(AiFunctionStatus.NeedsInput,
                "Select a branch to see customer balances.", "Customer balance ke liye pehle branch select karein.");

        var search = arguments[CustomerArgument];
        var matches = (await _customers.SearchAsync(search, caller.BusinessId, caller.BranchId, MaxMatches + 1))
            .Where(c => !c.IsWalkIn)
            .ToList();

        var exact = matches.Where(c =>
            string.Equals(c.Name, search, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(c.CustomerCode, search, StringComparison.OrdinalIgnoreCase) ||
            c.Phone == search).ToList();
        if (exact.Count == 1)
            matches = exact;

        if (matches.Count == 0)
            return AiFunctionResult.Fail(AiFunctionStatus.NeedsInput,
                "No customer matches that name.", "Is naam ka koi customer nahi mila.");

        if (matches.Count > 1)
            return AiFunctionResult.Fail(AiFunctionStatus.NeedsInput,
                "Several customers match. Say which one.", "Is naam ke ek se zyada customer hain. Batayein kaun sa.",
                new { matches = matches.Take(MaxMatches).Select(c => new { name = c.Name, code = c.CustomerCode }).ToList() });

        var balance = await _ledger.GetCustomerBalanceAsync(matches[0].Id, caller.BusinessId, caller.BranchId);

        return AiFunctionResult.Ok(new
        {
            customer = balance.PartyName,
            code = matches[0].CustomerCode,
            balance = balance.Balance
        });
    }
}
