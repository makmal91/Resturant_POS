namespace POSSystem.Application.ModuleSettings.Interfaces;

public interface IModuleSettingService
{
    Task<bool> GetBool(string moduleKey, string settingKey, int? branchId);
    Task<Dictionary<string, string>> GetAll(string moduleKey, int? branchId);
    Task Set(string moduleKey, string settingKey, string value, int? branchId);
}
