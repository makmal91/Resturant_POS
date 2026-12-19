using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace POSSystem.Infrastructure.Data;

/// <summary>
/// ProductTypes, Product.ProductTypeId, and Product Recipe / RecipeDetails schema + seeds.
/// Additive only — does not alter stock ledger columns or existing required fields.
/// </summary>
public static class ProductTypeRecipeDatabaseInitializer
{
    public static async Task EnsureSchemaAsync(POSDbContext context, ILogger logger)
    {
        var batches = new[]
        {
            """
            IF OBJECT_ID(N'[dbo].[ProductTypes]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[ProductTypes] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [Name] NVARCHAR(100) NOT NULL,
                    [Code] NVARCHAR(50) NOT NULL,
                    [AllowDirectSale] BIT NOT NULL CONSTRAINT [DF_ProductTypes_AllowDirectSale] DEFAULT 0,
                    [AllowPurchase] BIT NOT NULL CONSTRAINT [DF_ProductTypes_AllowPurchase] DEFAULT 0,
                    [IsStockItem] BIT NOT NULL CONSTRAINT [DF_ProductTypes_IsStockItem] DEFAULT 1,
                    [IsRecipeRequired] BIT NOT NULL CONSTRAINT [DF_ProductTypes_IsRecipeRequired] DEFAULT 0,
                    [IsBatchRequired] BIT NOT NULL CONSTRAINT [DF_ProductTypes_IsBatchRequired] DEFAULT 0,
                    [IsService] BIT NOT NULL CONSTRAINT [DF_ProductTypes_IsService] DEFAULT 0,
                    [IsActive] BIT NOT NULL CONSTRAINT [DF_ProductTypes_IsActive] DEFAULT 1
                );
                CREATE UNIQUE INDEX [IX_ProductTypes_Code] ON [dbo].[ProductTypes]([Code]);
            END
            """,
            """
            IF COL_LENGTH(N'[dbo].[Products]', N'ProductTypeId') IS NULL
                ALTER TABLE [dbo].[Products] ADD [ProductTypeId] INT NULL;
            """,
            """
            IF OBJECT_ID(N'[dbo].[Recipe]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[Recipe] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [ProductId] INT NOT NULL,
                    [Name] NVARCHAR(200) NOT NULL,
                    [IsActive] BIT NOT NULL CONSTRAINT [DF_Recipe_IsActive] DEFAULT 1,
                    [BusinessId] INT NOT NULL,
                    [BranchId] INT NOT NULL,
                    [CreatedAt] DATETIME2 NOT NULL CONSTRAINT [DF_Recipe_CreatedAt] DEFAULT GETUTCDATE(),
                    [UpdatedAt] DATETIME2 NULL,
                    CONSTRAINT [FK_Recipe_Products] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products]([Id])
                );
                CREATE INDEX [IX_Recipe_Product_Active]
                    ON [dbo].[Recipe]([BusinessId], [BranchId], [ProductId], [IsActive]);
            END
            """,
            """
            IF OBJECT_ID(N'[dbo].[RecipeDetails]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[RecipeDetails] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [RecipeId] INT NOT NULL,
                    [RawMaterialProductId] INT NOT NULL,
                    [Quantity] DECIMAL(18,6) NOT NULL,
                    [UnitId] INT NULL,
                    CONSTRAINT [FK_RecipeDetails_Recipe] FOREIGN KEY ([RecipeId]) REFERENCES [dbo].[Recipe]([Id]) ON DELETE CASCADE,
                    CONSTRAINT [FK_RecipeDetails_RawMaterial] FOREIGN KEY ([RawMaterialProductId]) REFERENCES [dbo].[Products]([Id])
                );
                CREATE INDEX [IX_RecipeDetails_RecipeId] ON [dbo].[RecipeDetails]([RecipeId]);
            END
            """,
            """
            IF OBJECT_ID(N'[dbo].[ProductPackageItems]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[ProductPackageItems] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [PackageProductId] INT NOT NULL,
                    [ComponentProductId] INT NOT NULL,
                    [Quantity] DECIMAL(18,6) NOT NULL,
                    [BusinessId] INT NOT NULL,
                    [BranchId] INT NOT NULL,
                    CONSTRAINT [FK_ProductPackageItems_Package] FOREIGN KEY ([PackageProductId]) REFERENCES [dbo].[Products]([Id]),
                    CONSTRAINT [FK_ProductPackageItems_Component] FOREIGN KEY ([ComponentProductId]) REFERENCES [dbo].[Products]([Id])
                );
                CREATE INDEX [IX_ProductPackageItems_Package]
                    ON [dbo].[ProductPackageItems]([BusinessId], [BranchId], [PackageProductId]);
            END
            """,
            """
            IF OBJECT_ID(N'[dbo].[PackingEntries]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[PackingEntries] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [PackingNo] NVARCHAR(30) NOT NULL,
                    [ProductId] INT NOT NULL,
                    [WarehouseId] INT NOT NULL,
                    [Quantity] DECIMAL(18,4) NOT NULL,
                    [UnitCost] DECIMAL(18,4) NOT NULL,
                    [TotalCost] DECIMAL(18,2) NOT NULL,
                    [PackingDate] DATETIME2 NOT NULL,
                    [Remarks] NVARCHAR(500) NULL,
                    [IsCancelled] BIT NOT NULL CONSTRAINT [DF_PackingEntries_IsCancelled] DEFAULT (0),
                    [CancelledAt] DATETIME2 NULL,
                    [BusinessId] INT NOT NULL,
                    [BranchId] INT NOT NULL,
                    [CreatedAt] DATETIME2 NOT NULL,
                    CONSTRAINT [FK_PackingEntries_Products] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products]([Id]),
                    CONSTRAINT [FK_PackingEntries_Warehouses] FOREIGN KEY ([WarehouseId]) REFERENCES [dbo].[Warehouses]([Id])
                );
                CREATE INDEX [IX_PackingEntries_No]
                    ON [dbo].[PackingEntries]([BusinessId], [BranchId], [PackingNo]);
            END
            """
        };

        foreach (var sql in batches)
        {
            try
            {
                await context.Database.ExecuteSqlRawAsync(sql);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "ProductTypeRecipeDatabaseInitializer schema batch skipped.");
            }
        }

        await SeedProductTypesAsync(context, logger);
        await BackfillProductTypeIdsAsync(context, logger);
    }

    private static async Task SeedProductTypesAsync(POSDbContext context, ILogger logger)
    {
        var seeds = new (string Code, string Name, bool AllowDirectSale, bool AllowPurchase, bool IsStockItem, bool IsRecipeRequired, bool IsBatchRequired, bool IsService)[]
        {
            ("Finished", "Finished", true, true, true, false, false, false),
            ("RawMaterial", "Raw Material", false, true, true, false, false, false),
            ("RecipeItem", "Recipe Item", true, false, true, true, false, false),
            ("BatchItem", "Batch Item", true, true, true, false, true, false),
            ("Service", "Service", true, false, false, false, false, true),
            // Package / deal: sold directly, has no stock of its own; its components go out when sold.
            ("Package", "Package", true, false, false, false, false, false),
        };

        try
        {
            foreach (var s in seeds)
            {
                var exists = await context.ProductTypes.IgnoreQueryFilters()
                    .AnyAsync(t => t.Code == s.Code);
                if (exists) continue;

                context.ProductTypes.Add(new Domain.ProductTypeDefinition
                {
                    Code = s.Code,
                    Name = s.Name,
                    AllowDirectSale = s.AllowDirectSale,
                    AllowPurchase = s.AllowPurchase,
                    IsStockItem = s.IsStockItem,
                    IsRecipeRequired = s.IsRecipeRequired,
                    IsBatchRequired = s.IsBatchRequired,
                    IsService = s.IsService,
                    IsActive = true
                });
            }

            await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "ProductTypes seed skipped or partially applied.");
        }
    }

    private static async Task BackfillProductTypeIdsAsync(POSDbContext context, ILogger logger)
    {
        try
        {
            // Existing products without a type behave as Finished (retail-compatible).
            await context.Database.ExecuteSqlRawAsync("""
                UPDATE p
                SET p.[ProductTypeId] = t.[Id]
                FROM [dbo].[Products] p
                INNER JOIN [dbo].[ProductTypes] t ON t.[Code] = N'Finished'
                WHERE p.[ProductTypeId] IS NULL AND p.[IsDeleted] = 0;
                """);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "ProductTypeId backfill skipped.");
        }
    }
}
