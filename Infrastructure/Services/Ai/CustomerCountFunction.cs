using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services.Ai;

/// <summary>How many customers there are. The walk-in customer is not one of them.</summary>
public sealed class CustomerCountFunction : IAiFunction
{
    private readonly POSDbContext _context;
    private readonly IPermissionService _permissions;

    public CustomerCountFunction(POSDbContext context, IPermissionService permissions)
    {
        _context = context;
        _permissions = permissions;
    }

    public string Name => "GetCustomerCount";
    public string Label => "Total customers";
    public string LabelRomanUrdu => "Total customers";
    public string Description => "How many customers the business has, and how many of them are active.";
    public IReadOnlyList<AiFunctionParameter> Parameters => Array.Empty<AiFunctionParameter>();

    public Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        _permissions.CanViewAnyAsync(caller, PermissionModules.Customers);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        var query = _context.Customers.AsNoTracking()
            .Where(c => c.BusinessId == caller.BusinessId && !c.IsDeleted && !c.IsWalkIn);
        if (caller.BranchId > 0)
            query = query.Where(c => c.BranchId == caller.BranchId);

        return AiFunctionResult.Ok(new
        {
            total = await query.CountAsync(cancellationToken),
            active = await query.CountAsync(c => c.Status, cancellationToken)
        });
    }
}
