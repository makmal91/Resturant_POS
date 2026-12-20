using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using POSSystem.Application.Common.Constants;
using POSSystem.Domain;

namespace POSSystem.Infrastructure.Data;

public static class ModuleSettingsDatabaseInitializer
{
    private static readonly (string ModuleKey, string ModuleName, (string Key, string Value)[] Settings)[] Defaults =
    [
        (ModuleSettingKeys.Restaurant, "Restaurant",
        [
            (ModuleSettingKeys.RestaurantSettings.IsRestaurantEnabled, "false"),
            (ModuleSettingKeys.RestaurantSettings.EnableKitchenOrder, "false"),
            (ModuleSettingKeys.RestaurantSettings.EnableTableManagement, "false"),
            (ModuleSettingKeys.RestaurantSettings.EnableKotPrint, "false"),
            (ModuleSettingKeys.RestaurantSettings.EnableWaiter, "false"),
            (ModuleSettingKeys.RestaurantSettings.EnableSplitBill, "false"),
            (ModuleSettingKeys.RestaurantSettings.KotPrintOnSend, "true"),
            (ModuleSettingKeys.RestaurantSettings.KotAutoSendOnPay, "false"),
            (ModuleSettingKeys.RestaurantSettings.KotPrintOnPay, "true"),
            (ModuleSettingKeys.RestaurantSettings.AutoPrintReceipt, "true"),
            (ModuleSettingKeys.RestaurantSettings.CounterOrderStaysInKitchen, "true"),
            (ModuleSettingKeys.RestaurantSettings.KotSplitBySection, "false"),
        ]),
        (ModuleSettingKeys.Medical, "Medical",
        [
            (ModuleSettingKeys.MedicalSettings.IsMedicalEnabled, "false"),
            (ModuleSettingKeys.MedicalSettings.EnableBatchTracking, "true"),
            (ModuleSettingKeys.MedicalSettings.EnableExpiryTracking, "true"),
            (ModuleSettingKeys.MedicalSettings.EnableMRP, "true"),
            (ModuleSettingKeys.MedicalSettings.EnableCompany, "true"),
            (ModuleSettingKeys.MedicalSettings.EnableGeneric, "true"),
            (ModuleSettingKeys.MedicalSettings.EnableBrand, "true"),
            (ModuleSettingKeys.MedicalSettings.EnableRackLocation, "false"),
            (ModuleSettingKeys.MedicalSettings.EnableOpeningStockOnProductCreate, "true"),
        ]),
        (ModuleSettingKeys.Recipe, "Recipe",
        [
            (ModuleSettingKeys.RecipeSettings.EnableRecipeManagement, "false"),
            (ModuleSettingKeys.RecipeSettings.AllowSaleWithoutRecipe, "false"),
            (ModuleSettingKeys.RecipeSettings.AllowNegativeStock, "false"),
        ]),
        (ModuleSettingKeys.Product, "Product",
        [
            (ModuleSettingKeys.ProductSettings.EnableMultiUnit, "true"),
            (ModuleSettingKeys.ProductSettings.EnableVariants, "true"),
            (ModuleSettingKeys.ProductSettings.EnableStockTracking, "true"),
            (ModuleSettingKeys.ProductSettings.EnablePackages, "false"),
            (ModuleSettingKeys.ProductSettings.EnablePacking, "false"),
            (ModuleSettingKeys.ProductSettings.EnableTax, "false"),
            (ModuleSettingKeys.ProductSettings.TaxInclusive, "false"),
        ]),
    ];

    public static async Task EnsureSchemaAsync(POSDbContext context, ILogger logger)
    {
        const string sql = """
            IF OBJECT_ID(N'[dbo].[ModuleSettings]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[ModuleSettings] (
                    [Id] int NOT NULL IDENTITY,
                    [ModuleId] int NOT NULL,
                    [SettingKey] nvarchar(100) NOT NULL,
                    [SettingValue] nvarchar(50) NOT NULL,
                    [BranchId] int NULL,
                    [IsActive] bit NOT NULL CONSTRAINT [DF_ModuleSettings_IsActive] DEFAULT (1),
                    CONSTRAINT [PK_ModuleSettings] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_ModuleSettings_Modules_ModuleId]
                        FOREIGN KEY ([ModuleId]) REFERENCES [dbo].[Modules] ([Id])
                );

                CREATE UNIQUE INDEX [IX_ModuleSettings_ModuleId_SettingKey_BranchId]
                    ON [dbo].[ModuleSettings] ([ModuleId], [SettingKey], [BranchId]);
            END;
            """;

        try
        {
            await context.Database.ExecuteSqlRawAsync(sql);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "ModuleSettingsDatabaseInitializer schema batch skipped or partially applied.");
        }
    }

    public static async Task SeedDefaultSettingsAsync(POSDbContext context, ILogger logger)
    {
        await EnsureSchemaAsync(context, logger);

        foreach (var (moduleKey, moduleName, settings) in Defaults)
        {
            var module = await EnsureBusinessModuleAsync(context, logger, moduleKey, moduleName);
            if (module == null)
                continue;

            foreach (var (key, value) in settings)
            {
                var exists = await context.ModuleSettings
                    .IgnoreQueryFilters()
                    .AnyAsync(s =>
                        s.ModuleId == module.Id &&
                        s.SettingKey == key &&
                        s.BranchId == null);

                if (exists)
                    continue;

                context.ModuleSettings.Add(new ModuleSetting
                {
                    ModuleId = module.Id,
                    SettingKey = key,
                    SettingValue = value,
                    BranchId = null,
                    IsActive = true
                });

                logger.LogInformation(
                    "Seeded ModuleSetting {ModuleKey}.{SettingKey} = {SettingValue}",
                    moduleKey, key, value);
            }
        }

        await context.SaveChangesAsync();
    }

    private static async Task<PermissionModule?> EnsureBusinessModuleAsync(
        POSDbContext context,
        ILogger logger,
        string moduleKey,
        string moduleName)
    {
        var existing = await context.PermissionModules
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.ModuleKey == moduleKey);

        if (existing != null)
        {
            if (existing.IsDeleted)
            {
                existing.IsDeleted = false;
                existing.IsActive = true;
                existing.UpdatedAt = DateTime.UtcNow;
                await context.SaveChangesAsync();
            }

            return existing;
        }

        var module = new PermissionModule
        {
            ModuleName = moduleName,
            ModuleKey = moduleKey,
            ParentModuleId = null,
            DisplayOrder = 100,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };

        context.PermissionModules.Add(module);
        await context.SaveChangesAsync();
        logger.LogInformation("Seeded business module {ModuleKey} ({ModuleName})", moduleKey, moduleName);
        return module;
    }
}
