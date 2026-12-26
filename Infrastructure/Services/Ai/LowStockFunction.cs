using POSSystem.Application.Ai.DTOs;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Auth.Interfaces;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Dashboard;
using POSSystem.Application.ModuleSettings.Interfaces;

namespace POSSystem.Infrastructure.Services.Ai;

public sealed class LowStockFunction : IAiFunction
{
    /// <summary>Keeps the answer small enough for the model's input limit.</summary>
    private const int MaxItems = 20;

    private readonly IStockLevelReader _stockLevels;
    private readonly IPermissionService _permissions;
    private readonly IModuleSettingService _moduleSettings;

    public LowStockFunction(IStockLevelReader stockLevels, IPermissionService permissions, IModuleSettingService moduleSettings)
    {
        _stockLevels = stockLevels;
        _permissions = permissions;
        _moduleSettings = moduleSettings;
    }

    public string Name => "GetLowStock";
    public string Label => "Low stock items";
    public string LabelRomanUrdu => "Kam stock wali items";
    public string Description =>
        "Items whose stock is at or below their alert level (but not zero), lowest first, " +
        "and the number of items that are out of stock.";
    public IReadOnlyList<AiFunctionParameter> Parameters => Array.Empty<AiFunctionParameter>();

    public async Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default) =>
        await _moduleSettings.GetBool(
            ModuleSettingKeys.Product,
            ModuleSettingKeys.ProductSettings.EnableStockTracking,
            caller.BranchId > 0 ? caller.BranchId : null) &&
        await _permissions.CanViewAnyAsync(caller, PermissionModules.Stock, PermissionModules.StockReports);

    public async Task<AiFunctionResult> RunAsync(
        IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default)
    {
        var levels = await _stockLevels.GetAsync(caller.BusinessId, caller.BranchId, cancellationToken);
        var low = levels.Where(i => i.IsLowStock()).OrderBy(i => i.Quantity).ToList();

        return AiFunctionResult.Ok(new
        {
            lowStockCount = low.Count,
            outOfStockCount = levels.Count(i => i.Quantity <= 0),
            items = low.Take(MaxItems).Select(i => new
            {
                product = i.ProductName,
                variant = i.VariantName,
                warehouse = i.WarehouseName,
                quantity = i.Quantity,
                alertLevel = i.AlertLevel
            }).ToList()
        });
    }
}
