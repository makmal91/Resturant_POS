using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Reports.DTOs;
using POSSystem.Application.Reports.Interfaces;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>How old the unpaid invoices are, as on the two aging reports.</summary>
public sealed class CreditAgingFunction : IAiFunction
{
    private const int MaxInvoices = 5;
    private const string Suppliers = "suppliers";

    private readonly IReportService _reports;
    private readonly IPermissionService _permissions;

    public CreditAgingFunction(IReportService reports, IPermissionService permissions)
    {
        _reports = reports;
        _permissions = permissions;
    }

    public string Name => "GetCreditAging";
    public string Label => "How old is the credit";
    public string LabelRomanUrdu => "Udhaar kitna purana";
    public string Description =>
        "Unpaid invoices by age (0-30, 31-60, 61-90, over 90 days) and the 5 oldest, " +
        "for money customers owe or money owed to suppliers.";
    public IReadOnlyList<AiFunctionParameter> Parameters { get; } =
        [new("of", "customers (default) or suppliers.", Required: false)];

    public async Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        await MayViewCustomers(caller) || await MayViewSuppliers(caller);

    private Task<bool> MayViewCustomers(AiCaller caller) =>
        _permissions.CanViewAnyAsync(caller, PermissionModules.CustomerReceivableAgingReport);

    private Task<bool> MayViewSuppliers(AiCaller caller) =>
        _permissions.CanViewAnyAsync(caller, PermissionModules.SupplierPayableAgingReport);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        arguments.TryGetValue("of", out var of);
        var suppliers = string.Equals(of?.Trim(), Suppliers, StringComparison.OrdinalIgnoreCase);
        // Without a choice, show the side this user is allowed to see.
        if (string.IsNullOrWhiteSpace(of) && !await MayViewCustomers(caller))
            suppliers = true;

        if (!await (suppliers ? MayViewSuppliers(caller) : MayViewCustomers(caller)))
            return AiFunctionResult.Fail(AiFunctionStatus.Forbidden,
                "You do not have permission to see this.", "Aap ko ye dekhne ki permission nahi hai.");

        var filter = new ReportFilterDto
        {
            BusinessId = caller.BusinessId,
            BranchId = caller.BranchId,
            PageNumber = 1,
            PageSize = MaxInvoices,
            SortColumn = "daysOverdue",
            SortDirection = "desc"
        };

        if (suppliers)
        {
            var report = await _reports.GetPayableAgingReportAsync(filter);
            return Result(Suppliers, report.Summary, report.TotalRecords, report.Data
                .Select(r => new Invoice(r.SupplierName, r.InvoiceNo, r.Outstanding, r.DaysOverdue)));
        }
        else
        {
            var report = await _reports.GetReceivableAgingReportAsync(filter);
            return Result("customers", report.Summary, report.TotalRecords, report.Data
                .Select(r => new Invoice(r.CustomerName, r.InvoiceNo, r.Outstanding, r.DaysOverdue)));
        }
    }

    private sealed record Invoice(string Name, string InvoiceNo, decimal Outstanding, int Days);

    private static AiFunctionResult Result(string of, AgingReportSummaryDto summary, int invoices, IEnumerable<Invoice> oldest) =>
        AiFunctionResult.Ok(new
        {
            of,
            total = summary.TotalOutstanding,
            unpaidInvoices = invoices,
            days0To30 = summary.Bucket0To30,
            days31To60 = summary.Bucket31To60,
            days61To90 = summary.Bucket61To90,
            daysOver90 = summary.Bucket90Plus,
            oldest = oldest.ToList()
        });
}
