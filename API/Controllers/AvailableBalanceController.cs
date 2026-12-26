using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POSSystem.API.Extensions;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.CashFlow.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Domain;

namespace POSSystem.API.Controllers;

/// <summary>Cash or bank balance, read before money is paid out so the screen can warn about a shortfall.</summary>
[Authorize]
[ApiController]
[Route("api/available-balance")]
public class AvailableBalanceController : ControllerBase
{
    // Anyone who may record one of these payments needs the figure, with or without Cash Flow access.
    private static readonly string[] PayingModules =
    [
        PermissionModules.Purchase,
        PermissionModules.Expenses,
        PermissionModules.PartyLedger,
        PermissionModules.CashFlow,
    ];

    private readonly ICashFlowService _cashFlow;
    private readonly IPermissionService _permissions;

    public AvailableBalanceController(ICashFlowService cashFlow, IPermissionService permissions)
    {
        _cashFlow = cashFlow;
        _permissions = permissions;
    }

    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] int? branchId,
        [FromQuery] string account = "cash",
        [FromQuery] DateTime? date = null)
    {
        var branch = this.ResolveBranchId(branchId);
        if (branch <= 0)
            return BadRequest(new { message = "BranchId is required." });

        if (!await MayPayAsync())
            return Forbid();

        var isBank = string.Equals(account, "bank", StringComparison.OrdinalIgnoreCase);
        return Ok(new { balance = await _cashFlow.GetAvailableBalanceAsync(branch, isBank, date) });
    }

    private async Task<bool> MayPayAsync()
    {
        var roleName = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        if (RoleNames.CanBypassPermissions(roleName))
            return true;
        if (!int.TryParse(User.FindFirstValue("roleId"), out var roleId))
            return false;

        foreach (var module in PayingModules)
        {
            if (await _permissions.HasPermissionAsync(roleId, roleName, module, PermissionActions.View))
                return true;
        }

        return false;
    }
}
