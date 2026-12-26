using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.License.Interfaces;
using POSSystem.Domain;

namespace POSSystem.Application.Ai.Services;

/// <summary>
/// The single gate in front of every function: license, then permission to use the assistant,
/// then permission for the data. Turning AI off or reaching a limit does not block these,
/// because they cost nothing.
/// </summary>
public sealed class AiFunctionService : IAiFunctionService
{
    private const int MaxArgumentLength = 100;

    private readonly IEnumerable<IAiFunction> _functions;
    private readonly ILicenseService _licenseService;
    private readonly IPermissionService _permissions;

    public AiFunctionService(IEnumerable<IAiFunction> functions, ILicenseService licenseService, IPermissionService permissions)
    {
        _functions = functions;
        _licenseService = licenseService;
        _permissions = permissions;
    }

    public async Task<IReadOnlyList<AiFunctionInfoDto>> ListAsync(AiCaller caller, CancellationToken cancellationToken = default)
    {
        var list = new List<AiFunctionInfoDto>();
        if (!await CanUseAssistantAsync(caller))
            return list;

        foreach (var function in _functions)
        {
            if (!HasBranchScope(caller) || !await function.IsAllowedAsync(caller, cancellationToken))
                continue;

            list.Add(new AiFunctionInfoDto
            {
                Name = function.Name,
                Label = function.Label,
                LabelRomanUrdu = function.LabelRomanUrdu,
                Description = function.Description,
                Parameters = function.Parameters
            });
        }

        return list;
    }

    public async Task<AiFunctionResult> RunAsync(
        string name,
        IReadOnlyDictionary<string, string>? arguments,
        AiCaller caller,
        CancellationToken cancellationToken = default)
    {
        if (!await CanUseAssistantAsync(caller) || !HasBranchScope(caller))
            return Denied();

        var function = _functions.FirstOrDefault(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));
        if (function == null)
            return AiFunctionResult.Fail(AiFunctionStatus.NotFound, "Unknown question.", "Ye sawal maujood nahi.");

        if (!await function.IsAllowedAsync(caller, cancellationToken))
            return Denied();

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var parameter in function.Parameters)
        {
            var value = arguments?
                .FirstOrDefault(a => string.Equals(a.Key, parameter.Name, StringComparison.OrdinalIgnoreCase))
                .Value?.Trim();

            if (string.IsNullOrEmpty(value))
            {
                if (parameter.Required)
                    return AiFunctionResult.Fail(AiFunctionStatus.BadRequest,
                        $"'{parameter.Name}' is required.", $"'{parameter.Name}' batana zaroori hai.");
                continue;
            }

            if (value.Length > MaxArgumentLength)
                return AiFunctionResult.Fail(AiFunctionStatus.BadRequest,
                    $"'{parameter.Name}' is too long.", $"'{parameter.Name}' bohat lamba hai.");

            values[parameter.Name] = value;
        }

        return await function.RunAsync(values, caller, cancellationToken);
    }

    public async Task<bool> CanUseAssistantAsync(AiCaller caller) =>
        _licenseService.GetActivePayload()?.AiAllowed == true &&
        caller.UserId > 0 &&
        await _permissions.HasPermissionAsync(caller.RoleId, caller.RoleName, PermissionModules.AiAssistant, PermissionActions.View);

    private static bool HasBranchScope(AiCaller caller) =>
        caller.BranchId > 0 || (caller.BranchId == 0 && RoleNames.HasGlobalBranchAccess(caller.RoleName));

    private static AiFunctionResult Denied() => AiFunctionResult.Fail(AiFunctionStatus.Forbidden,
        "You do not have permission for this question.", "Aap ko is sawal ki ijazat nahi hai.");
}
