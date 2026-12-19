using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services;

public class ModuleSettingService : IModuleSettingService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(30);
    private static readonly ConcurrentDictionary<string, ConcurrentDictionary<string, byte>> CachedKeysByModule = new(StringComparer.OrdinalIgnoreCase);

    private readonly POSDbContext _context;
    private readonly IMemoryCache _cache;

    public ModuleSettingService(POSDbContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<bool> GetBool(string moduleKey, string settingKey, int? branchId)
    {
        var all = await GetAll(moduleKey, branchId);
        if (!all.TryGetValue(settingKey, out var value) || string.IsNullOrWhiteSpace(value))
            return false;

        return string.Equals(value.Trim(), "true", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<Dictionary<string, string>> GetAll(string moduleKey, int? branchId)
    {
        if (string.IsNullOrWhiteSpace(moduleKey))
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        var cacheKey = BuildCacheKey(moduleKey, branchId);
        if (_cache.TryGetValue(cacheKey, out Dictionary<string, string>? cached) && cached != null)
            return new Dictionary<string, string>(cached, StringComparer.OrdinalIgnoreCase);

        var module = await FindModuleAsync(moduleKey);
        if (module == null)
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        var rows = await _context.ModuleSettings
            .AsNoTracking()
            .Where(s => s.ModuleId == module.Id && s.IsActive &&
                        (s.BranchId == null || (branchId.HasValue && s.BranchId == branchId.Value)))
            .ToListAsync();

        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows.Where(r => r.BranchId == null))
            result[row.SettingKey] = row.SettingValue;

        if (branchId.HasValue)
        {
            foreach (var row in rows.Where(r => r.BranchId == branchId.Value))
                result[row.SettingKey] = row.SettingValue;
        }

        _cache.Set(cacheKey, new Dictionary<string, string>(result, StringComparer.OrdinalIgnoreCase), CacheDuration);
        TrackCacheKey(moduleKey, cacheKey);

        return result;
    }

    public async Task Set(string moduleKey, string settingKey, string value, int? branchId)
    {
        if (string.IsNullOrWhiteSpace(moduleKey))
            throw new ArgumentException("Module key is required.", nameof(moduleKey));
        if (string.IsNullOrWhiteSpace(settingKey))
            throw new ArgumentException("Setting key is required.", nameof(settingKey));

        var module = await FindModuleAsync(moduleKey)
            ?? throw new InvalidOperationException($"Module '{moduleKey}' was not found.");

        var normalizedKey = settingKey.Trim();
        var normalizedValue = (value ?? string.Empty).Trim();
        if (normalizedValue.Length > 50)
            normalizedValue = normalizedValue[..50];

        var existing = await _context.ModuleSettings
            .FirstOrDefaultAsync(s =>
                s.ModuleId == module.Id &&
                s.SettingKey == normalizedKey &&
                s.BranchId == branchId);

        if (existing == null)
        {
            _context.ModuleSettings.Add(new ModuleSetting
            {
                ModuleId = module.Id,
                SettingKey = normalizedKey,
                SettingValue = normalizedValue,
                BranchId = branchId,
                IsActive = true
            });
        }
        else
        {
            existing.SettingValue = normalizedValue;
            existing.IsActive = true;
        }

        await _context.SaveChangesAsync();
        InvalidateCache(moduleKey);
    }

    private async Task<PermissionModule?> FindModuleAsync(string moduleKey)
    {
        var key = moduleKey.Trim();
        return await _context.PermissionModules
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.ModuleKey == key && m.IsActive);
    }

    private static string BuildCacheKey(string moduleKey, int? branchId) =>
        $"ModuleSettings_{moduleKey.Trim()}_{branchId?.ToString() ?? "null"}";

    private static void TrackCacheKey(string moduleKey, string cacheKey)
    {
        var bucket = CachedKeysByModule.GetOrAdd(moduleKey.Trim(), _ => new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase));
        bucket[cacheKey] = 0;
    }

    private void InvalidateCache(string moduleKey)
    {
        var normalized = moduleKey.Trim();
        if (CachedKeysByModule.TryGetValue(normalized, out var keys))
        {
            foreach (var key in keys.Keys)
                _cache.Remove(key);
            keys.Clear();
        }

        // Also clear common keys in case tracking was empty after restart
        _cache.Remove(BuildCacheKey(normalized, null));
    }
}
