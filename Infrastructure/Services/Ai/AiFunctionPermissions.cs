using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;

namespace POSSystem.Infrastructure.Services.Ai;

internal static class AiFunctionPermissions
{
    public static async Task<bool> CanViewAnyAsync(this IPermissionService permissions, AiCaller caller, params string[] modules)
    {
        foreach (var module in modules)
        {
            if (await permissions.HasPermissionAsync(caller.RoleId, caller.RoleName, module, PermissionActions.View))
                return true;
        }

        return false;
    }
}
