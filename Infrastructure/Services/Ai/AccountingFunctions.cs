using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Accounting.DTOs;
using POSSystem.Application.Accounting.Interfaces;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Ledger.DTOs;
using POSSystem.Application.Ledger.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>Account balances, as on the Trial Balance report.</summary>
public sealed class AccountBalancesFunction : IAiFunction
{
    private const int MaxRows = 30;

    private readonly ITrialBalanceService _trialBalance;
    private readonly IPermissionService _permissions;

    public AccountBalancesFunction(ITrialBalanceService trialBalance, IPermissionService permissions)
    {
        _trialBalance = trialBalance;
        _permissions = permissions;
    }

    public string Name => "GetAccountBalances";
    public string Label => "Trial balance";
    public string LabelRomanUrdu => "Accounts ke balance";
    public string Description =>
        "Trial balance: debit, credit and balance per account up to a date, and whether it balances. " +
        "Give account for the accounts whose name contains it, with their sub-accounts. " +
        "The balance of the Cash account is the cash in hand according to the books.";
    public IReadOnlyList<AiFunctionParameter> Parameters { get; } =
    [
        new("account", "Only accounts whose name contains this, in Latin letters.", Required: false),
        new("to", "Balances up to this day, yyyy-MM-dd. Leave out for today.", Required: false)
    ];

    public Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        _permissions.CanViewAnyAsync(caller, PermissionModules.TrialBalanceReport);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        if (!AiPeriod.TryRead(arguments, out var period, out var error))
            return error!;
        arguments.TryGetValue("account", out var account);
        account = account?.Trim();

        var report = await _trialBalance.GetTrialBalanceAsync(new TrialBalanceFilterDto
        {
            BusinessId = caller.BusinessId,
            BranchId = caller.BranchId > 0 ? caller.BranchId : null,
            ToDate = period.To,
            // The screen's default level: each account's own entries, so the totals count nothing twice.
            AccountLevel = TrialBalanceAccountLevel.ParentAndChild
        });

        // Parents come before their children, so one pass also collects the accounts under a match.
        var wanted = new HashSet<int>();
        foreach (var row in report.Rows)
        {
            if (string.IsNullOrEmpty(account) || row.AccountName.Contains(account, StringComparison.OrdinalIgnoreCase)
                || (row.ParentAccountId is int parent && wanted.Contains(parent)))
                wanted.Add(row.AccountId);
        }
        var rows = report.Rows.Where(r => wanted.Contains(r.AccountId) && (r.Debit != 0m || r.Credit != 0m)).ToList();

        return AiFunctionResult.Ok(new
        {
            asOf = period.ToText,
            account,
            totalDebit = report.TotalDebit,
            totalCredit = report.TotalCredit,
            isBalanced = report.IsBalanced,
            matching = rows.Count,
            rows = rows.Take(MaxRows)
                .Select(r => new { name = r.AccountName, debit = r.Debit, credit = r.Credit, balance = r.Debit - r.Credit })
                .ToList()
        });
    }
}

/// <summary>The entries of one account, as on the Account Ledger screen.</summary>
public sealed class AccountLedgerFunction : IAiFunction
{
    private const int MaxEntries = 10;

    private readonly IAccountLedgerService _ledger;
    private readonly IPermissionService _permissions;

    public AccountLedgerFunction(IAccountLedgerService ledger, IPermissionService permissions)
    {
        _ledger = ledger;
        _permissions = permissions;
    }

    public string Name => "GetAccountLedger";
    public string Label => "Account ledger";
    public string LabelRomanUrdu => "Account ka khata";
    public string Description =>
        "Opening and closing balance, total debit and credit and the latest entries of one book account " +
        "(for example Cash, Bank, Sales, an expense account). For a customer or supplier use GetPartyLedger.";
    public IReadOnlyList<AiFunctionParameter> Parameters { get; } =
    [
        new("account", "Account name in Latin letters.", Required: true),
        .. AiPeriod.MonthParameters
    ];

    public Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        _permissions.CanViewAnyAsync(caller, PermissionModules.AccountLedger);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        if (!AiPeriod.TryRead(AiPeriod.OrThisMonth(arguments), out var period, out var error))
            return error!;

        var search = arguments["account"].Trim();
        var matches = (await _ledger.ListAccountsAsync())
            .Where(a => a.Name.Contains(search, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var exact = matches.Where(a => string.Equals(a.Name, search, StringComparison.OrdinalIgnoreCase)).ToList();
        if (exact.Count == 1)
            matches = exact;

        if (matches.Count == 0)
            return AiFunctionResult.Fail(AiFunctionStatus.NeedsInput,
                "No account matches that name.", "Is naam ka koi account nahi mila.");
        if (matches.Count > 1)
            return AiFunctionResult.Fail(AiFunctionStatus.NeedsInput,
                $"Several accounts match: {string.Join(", ", matches.Take(8).Select(a => a.Name))}. Say which one.",
                $"Ek se zyada account hain: {string.Join(", ", matches.Take(8).Select(a => a.Name))}. Batayein kaun sa.");

        var page = await _ledger.GetAccountLedgerAsync(new AccountLedgerFilterDto
        {
            AccountId = matches[0].Id,
            BusinessId = caller.BusinessId,
            BranchId = caller.BranchId > 0 ? caller.BranchId : null,
            FromDate = period.From,
            ToDate = period.To,
            Page = 1,
            PageSize = 500
        });

        return AiFunctionResult.Ok(new
        {
            account = page.AccountName,
            from = period.FromText,
            to = period.ToText,
            opening = page.OpeningBalance,
            totalDebit = page.TotalDebit,
            totalCredit = page.TotalCredit,
            closing = page.EffectiveClosingBalance,
            count = page.TotalRecords,
            entries = page.Entries.Where(e => !e.IsOpeningBalance).TakeLast(MaxEntries).Select(e => new
            {
                date = e.Date.ToString("yyyy-MM-dd"),
                description = e.Description,
                debit = e.Debit,
                credit = e.Credit
            }).ToList()
        });
    }
}

/// <summary>One customer's or supplier's statement, as on the Party Ledger screen.</summary>
public sealed class PartyLedgerFunction : IAiFunction
{
    private const int MaxEntries = 10;

    private readonly POSDbContext _context;
    private readonly IPartyLedgerService _ledger;
    private readonly IPermissionService _permissions;

    public PartyLedgerFunction(POSDbContext context, IPartyLedgerService ledger, IPermissionService permissions)
    {
        _context = context;
        _ledger = ledger;
        _permissions = permissions;
    }

    public string Name => "GetPartyLedger";
    public string Label => "Party statement";
    public string LabelRomanUrdu => "Customer ya supplier ka khata";
    public string Description =>
        "Statement of one customer or supplier: balance now, and their latest entries in a period.";
    public IReadOnlyList<AiFunctionParameter> Parameters { get; } =
    [
        new("party", "Customer or supplier name, in Latin letters.", Required: true),
        new("type", "customer (default) or supplier.", Required: false),
        .. AiPeriod.MonthParameters
    ];

    private Task<bool> MaySeeAsync(AiCaller caller, bool supplier) => supplier
        ? _permissions.CanViewAnyAsync(caller, PermissionModules.PartyLedger, "PartyLedger.SupplierLedger")
        : _permissions.CanViewAnyAsync(caller, PermissionModules.PartyLedger, "PartyLedger.CustomerLedger");

    public async Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        await MaySeeAsync(caller, false) || await MaySeeAsync(caller, true);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        arguments.TryGetValue("type", out var type);
        var supplier = string.Equals(type?.Trim(), "supplier", StringComparison.OrdinalIgnoreCase);
        if (!await MaySeeAsync(caller, supplier))
            return AiFunctionResult.Fail(AiFunctionStatus.Forbidden,
                "You do not have permission for this.", "Aap ko is ki ijazat nahi hai.");
        if (!AiPeriod.TryRead(AiPeriod.OrThisMonth(arguments), out var period, out var error))
            return error!;
        // Ledgers are kept per branch, as on the ledger screen.
        if (caller.BranchId <= 0)
            return AiFunctionResult.Fail(AiFunctionStatus.NeedsInput,
                "Select a branch to see a statement.", "Khata dekhne ke liye pehle branch select karein.");

        var search = arguments["party"].Trim();
        var found = supplier
            ? await _context.Suppliers.AsNoTracking()
                .Where(s => s.BusinessId == caller.BusinessId && s.BranchId == caller.BranchId && !s.IsDeleted && s.Name.Contains(search))
                .Select(s => new { s.Id, s.Name }).Take(9).ToListAsync(cancellationToken)
            : await _context.Customers.AsNoTracking()
                .Where(c => c.BusinessId == caller.BusinessId && c.BranchId == caller.BranchId && !c.IsDeleted && !c.IsWalkIn && c.Name.Contains(search))
                .Select(c => new { c.Id, c.Name }).Take(9).ToListAsync(cancellationToken);
        var exact = found.Where(p => string.Equals(p.Name, search, StringComparison.OrdinalIgnoreCase)).ToList();
        if (exact.Count == 1)
            found = exact;

        if (found.Count == 0)
            return AiFunctionResult.Fail(AiFunctionStatus.NeedsInput,
                supplier ? "No supplier matches that name." : "No customer matches that name.",
                supplier ? "Is naam ka koi supplier nahi mila." : "Is naam ka koi customer nahi mila.");
        if (found.Count > 1)
            return AiFunctionResult.Fail(AiFunctionStatus.NeedsInput,
                $"Several match: {string.Join(", ", found.Select(p => p.Name))}. Say which one.",
                $"Ek se zyada hain: {string.Join(", ", found.Select(p => p.Name))}. Batayein kaun sa.");

        var filter = new PartyLedgerFilterDto
        {
            BusinessId = caller.BusinessId,
            BranchId = caller.BranchId,
            PartyId = found[0].Id,
            FromDate = period.From,
            ToDate = period.To,
            Page = 1,
            PageSize = 500
        };
        var page = supplier ? await _ledger.GetSupplierLedgerAsync(filter) : await _ledger.GetCustomerLedgerAsync(filter);

        return AiFunctionResult.Ok(new
        {
            party = page.PartyName,
            type = supplier ? "supplier" : "customer",
            from = period.FromText,
            to = period.ToText,
            balance = page.CurrentBalance,
            totalDebit = page.TotalDebit,
            totalCredit = page.TotalCredit,
            count = page.TotalRecords,
            entries = page.Entries.OrderByDescending(e => e.Date).Take(MaxEntries).Select(e => new
            {
                date = BusinessTime.DayOf(e.Date).ToString("yyyy-MM-dd"),
                description = string.IsNullOrWhiteSpace(e.Description) ? e.Type : e.Description,
                debit = e.Debit,
                credit = e.Credit
            }).ToList()
        });
    }
}
