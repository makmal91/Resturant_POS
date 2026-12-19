using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Users.DTOs;
using POSSystem.Application.Users.Interfaces;
using POSSystem.Domain;

namespace POSSystem.Application.Auth.Services;

public class PermissionService : IPermissionService
{
    private readonly IRoleRepository _roleRepository;

    public PermissionService(IRoleRepository roleRepository)
    {
        _roleRepository = roleRepository;
    }

    public bool IsBypassRole(string roleName) =>
        RoleNames.CanBypassPermissions(roleName);

    public Task<IReadOnlyList<RolePermissionDto>> GetPermissionsAsync(int roleId) =>
        _roleRepository.GetPermissionsAsync(roleId);

    public async Task<bool> HasPermissionAsync(int roleId, string roleName, string moduleName, string action)
    {
        if (IsBypassRole(roleName))
            return true;

        var permissions = await _roleRepository.GetPermissionsAsync(roleId);
        var normalizedModule = PermissionModuleResolver.Normalize(moduleName);
        // A sub-screen ("POS Billing.Kitchen") is checked against its own row only, and its row never
        // satisfies a check on the parent module either.
        var isSubScreen = moduleName.Contains('.');
        var matching = permissions
            .Where(p => isSubScreen
                ? string.Equals(p.ModuleName, moduleName, StringComparison.OrdinalIgnoreCase)
                : (!p.ModuleName.Contains('.') || string.Equals(p.ModuleName, moduleName, StringComparison.OrdinalIgnoreCase)) &&
                  PermissionModuleResolver.Matches(p.ModuleName, normalizedModule))
            .ToList();

        if (matching.Count == 0)
            return false;

        return action switch
        {
            PermissionActions.View => matching.Any(p => p.CanView),
            PermissionActions.Create => matching.Any(p => p.CanCreate),
            PermissionActions.Edit => matching.Any(p => p.CanEdit),
            PermissionActions.Delete => matching.Any(p => p.CanDelete),
            PermissionActions.Export => matching.Any(p => p.CanExport),
            PermissionActions.Upload => matching.Any(p => p.CanUpload),
            _ => false
        };
    }
}
