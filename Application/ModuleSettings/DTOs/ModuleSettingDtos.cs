namespace POSSystem.Application.ModuleSettings.DTOs;

public sealed class UpdateModuleSettingRequest
{
    public string ModuleKey { get; set; } = string.Empty;
    public string SettingKey { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public int? BranchId { get; set; }
}
