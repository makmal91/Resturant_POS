using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Accounting.Interfaces;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.CashFlow.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>Cash and bank balances from the books, and each register's drawer as on the Cash Flow screen.</summary>
public sealed class CashAndBankFunction : IAiFunction
{
    private readonly POSDbContext _context;
    private readonly IGlReportingRepository _glReporting;
    private readonly IPosRegisterService _registers;
    private readonly IPermissionService _permissions;

    public CashAndBankFunction(
        POSDbContext context, IGlReportingRepository glReporting,
        IPosRegisterService registers, IPermissionService permissions)
    {
        _context = context;
        _glReporting = glReporting;
        _registers = registers;
        _permissions = permissions;
    }

    public string Name => "GetCashAndBank";
    public string Label => "Cash and bank";
    public string LabelRomanUrdu => "Cash aur bank balance";
    public string Description =>
        "Cash in hand and bank balance now, and each cash register: open or closed, the cash expected in the drawer " +
        "and the shortage or excess at its last closing.";
    public IReadOnlyList<AiFunctionParameter> Parameters => Array.Empty<AiFunctionParameter>();

    public Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        _permissions.CanViewAnyAsync(caller, PermissionModules.CashFlow);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        int? branch = caller.BranchId > 0 ? caller.BranchId : null;
        var cash = await _glReporting.GetSubtreeBalanceAsync(branch, GlAccountDefaults.Cash, creditNormal: false, BusinessTime.Today);
        var bank = await _glReporting.GetSubtreeBalanceAsync(branch, GlAccountDefaults.Bank, creditNormal: false, BusinessTime.Today);

        var registers = new List<object>();
        // Registers belong to one branch; with all branches chosen only the balances are given.
        if (branch is int id)
        {
            var board = await _registers.GetDashboardAsync(id);
            foreach (var register in board.Registers.Where(r => r.IsActive || r.HasOpenSession))
            {
                var open = board.OpenSessions.FirstOrDefault(s => s.PosRegisterId == register.Id);
                var last = await _context.RegisterSessions.AsNoTracking()
                    .Where(s => !s.IsDeleted && s.IsClosed && s.BranchId == id && s.PosRegisterId == register.Id)
                    .OrderByDescending(s => s.ClosedAt)
                    .Select(s => new { s.ClosedAt, s.PhysicalCash, s.Difference })
                    .FirstOrDefaultAsync(cancellationToken);
                registers.Add(new
                {
                    name = register.Name,
                    status = open != null ? "Open" : "Closed",
                    openedOn = open != null ? BusinessTime.DayOf(open.OpenedAt).ToString("yyyy-MM-dd") : null,
                    expectedCash = open?.ExpectedClosing,
                    lastCountedCash = last?.PhysicalCash,
                    lastDifference = last?.Difference,
                    lastClosedOn = last?.ClosedAt is DateTime closed ? BusinessTime.DayOf(closed).ToString("yyyy-MM-dd") : null
                });
            }
        }

        return AiFunctionResult.Ok(new { cash, bank, total = cash + bank, registers });
    }
}
