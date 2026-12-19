namespace POSSystem.Domain;

public class ModuleSetting
{
    public int Id { get; set; }
    public int ModuleId { get; set; }
    public string SettingKey { get; set; } = string.Empty;
    public string SettingValue { get; set; } = string.Empty;
    public int? BranchId { get; set; }
    public bool IsActive { get; set; } = true;

    public PermissionModule Module { get; set; } = null!;
}
