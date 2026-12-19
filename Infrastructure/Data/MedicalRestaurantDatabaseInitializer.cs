using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace POSSystem.Infrastructure.Data;

/// <summary>
/// Idempotent schema patches for medical/restaurant optional columns and kitchen tables.
/// Does not alter stock calculation columns or existing required fields.
/// </summary>
public static class MedicalRestaurantDatabaseInitializer
{
    public static async Task EnsureSchemaAsync(POSDbContext context, ILogger logger)
    {
        var batches = new[]
        {
            // Product restaurant fields
            """
            IF COL_LENGTH(N'[dbo].[Products]', N'IsKitchenItem') IS NULL
                ALTER TABLE [dbo].[Products] ADD [IsKitchenItem] BIT NULL;
            """,
            """
            IF COL_LENGTH(N'[dbo].[Products]', N'KitchenSectionId') IS NULL
                ALTER TABLE [dbo].[Products] ADD [KitchenSectionId] INT NULL;
            """,
            """
            IF COL_LENGTH(N'[dbo].[Products]', N'PreparationTime') IS NULL
                ALTER TABLE [dbo].[Products] ADD [PreparationTime] INT NULL;
            """,
            // Product behaviour flags (module ON → show checkbox; product flag = runtime)
            """
            IF COL_LENGTH(N'[dbo].[Products]', N'HasBatch') IS NULL
                ALTER TABLE [dbo].[Products] ADD [HasBatch] BIT NOT NULL CONSTRAINT [DF_Products_HasBatch] DEFAULT 0;
            """,
            """
            IF COL_LENGTH(N'[dbo].[Products]', N'HasExpiry') IS NULL
                ALTER TABLE [dbo].[Products] ADD [HasExpiry] BIT NOT NULL CONSTRAINT [DF_Products_HasExpiry] DEFAULT 0;
            """,
            """
            IF COL_LENGTH(N'[dbo].[Products]', N'HasRecipe') IS NULL
                ALTER TABLE [dbo].[Products] ADD [HasRecipe] BIT NOT NULL CONSTRAINT [DF_Products_HasRecipe] DEFAULT 0;
            """,
            // TrackStock: NULL = legacy behaviour (derived from product type/recipe); true/false = user choice.
            """
            IF COL_LENGTH(N'[dbo].[Products]', N'TrackStock') IS NULL
                ALTER TABLE [dbo].[Products] ADD [TrackStock] BIT NULL;
            """,
            """
            IF COL_LENGTH(N'[dbo].[Products]', N'MakeByPacking') IS NULL
                ALTER TABLE [dbo].[Products] ADD [MakeByPacking] BIT NOT NULL CONSTRAINT [DF_Products_MakeByPacking] DEFAULT 0;
            """,
            """
            IF COL_LENGTH(N'[dbo].[Products]', N'MRP') IS NULL
                ALTER TABLE [dbo].[Products] ADD [MRP] DECIMAL(18,2) NULL;
            """,
            """
            IF COL_LENGTH(N'[dbo].[Products]', N'CompanyId') IS NULL
                ALTER TABLE [dbo].[Products] ADD [CompanyId] INT NULL;
            """,
            """
            IF COL_LENGTH(N'[dbo].[Products]', N'GenericId') IS NULL
                ALTER TABLE [dbo].[Products] ADD [GenericId] INT NULL;
            """,
            """
            IF OBJECT_ID(N'[dbo].[MedicineCompanies]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[MedicineCompanies] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [Name] NVARCHAR(200) NOT NULL,
                    [IsActive] BIT NOT NULL CONSTRAINT [DF_MedicineCompanies_IsActive] DEFAULT 1,
                    [BusinessId] INT NOT NULL,
                    [BranchId] INT NOT NULL,
                    [CreatedAt] DATETIME2 NOT NULL CONSTRAINT [DF_MedicineCompanies_CreatedDate] DEFAULT GETUTCDATE(),
                    [UpdatedAt] DATETIME2 NULL,
                    [CreatedBy] INT NULL,
                    [UpdatedBy] INT NULL,
                    [IsDeleted] BIT NOT NULL CONSTRAINT [DF_MedicineCompanies_IsDeleted] DEFAULT 0
                );
                CREATE INDEX [IX_MedicineCompanies_Business_Branch_Name]
                    ON [dbo].[MedicineCompanies]([BusinessId], [BranchId], [Name]);
            END
            """,
            """
            IF OBJECT_ID(N'[dbo].[MedicineGenerics]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[MedicineGenerics] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [Name] NVARCHAR(200) NOT NULL,
                    [Description] NVARCHAR(500) NOT NULL CONSTRAINT [DF_MedicineGenerics_Description] DEFAULT N'',
                    [IsActive] BIT NOT NULL CONSTRAINT [DF_MedicineGenerics_IsActive] DEFAULT 1,
                    [BusinessId] INT NOT NULL,
                    [BranchId] INT NOT NULL,
                    [CreatedAt] DATETIME2 NOT NULL CONSTRAINT [DF_MedicineGenerics_CreatedDate] DEFAULT GETUTCDATE(),
                    [UpdatedAt] DATETIME2 NULL,
                    [CreatedBy] INT NULL,
                    [UpdatedBy] INT NULL,
                    [IsDeleted] BIT NOT NULL CONSTRAINT [DF_MedicineGenerics_IsDeleted] DEFAULT 0
                );
                CREATE INDEX [IX_MedicineGenerics_Business_Branch_Name]
                    ON [dbo].[MedicineGenerics]([BusinessId], [BranchId], [Name]);
            END
            """,
            // Backfill from ProductTypes when present
            """
            IF OBJECT_ID(N'[dbo].[ProductTypes]', N'U') IS NOT NULL
               AND COL_LENGTH(N'[dbo].[Products]', N'HasBatch') IS NOT NULL
            BEGIN
                UPDATE p SET p.HasBatch = 1
                FROM [dbo].[Products] p
                INNER JOIN [dbo].[ProductTypes] t ON t.Id = p.ProductTypeId
                WHERE t.IsBatchRequired = 1 AND p.HasBatch = 0;
                UPDATE p SET p.HasRecipe = 1
                FROM [dbo].[Products] p
                INNER JOIN [dbo].[ProductTypes] t ON t.Id = p.ProductTypeId
                WHERE t.IsRecipeRequired = 1 AND p.HasRecipe = 0;
            END
            """,

            // Opening stock medical fields
            """
            IF COL_LENGTH(N'[dbo].[OpeningStockVoucherLines]', N'BatchNo') IS NULL
                ALTER TABLE [dbo].[OpeningStockVoucherLines] ADD [BatchNo] NVARCHAR(100) NULL;
            """,
            """
            IF COL_LENGTH(N'[dbo].[OpeningStockVoucherLines]', N'ExpiryDate') IS NULL
                ALTER TABLE [dbo].[OpeningStockVoucherLines] ADD [ExpiryDate] DATETIME2 NULL;
            """,
            """
            IF COL_LENGTH(N'[dbo].[OpeningStockVoucherLines]', N'MRP') IS NULL
                ALTER TABLE [dbo].[OpeningStockVoucherLines] ADD [MRP] DECIMAL(18,2) NULL;
            """,

            // Purchase detail medical fields
            """
            IF COL_LENGTH(N'[dbo].[PurchaseItems]', N'BatchNo') IS NULL
                ALTER TABLE [dbo].[PurchaseItems] ADD [BatchNo] NVARCHAR(100) NULL;
            """,
            """
            IF COL_LENGTH(N'[dbo].[PurchaseItems]', N'ExpiryDate') IS NULL
                ALTER TABLE [dbo].[PurchaseItems] ADD [ExpiryDate] DATETIME2 NULL;
            """,
            """
            IF COL_LENGTH(N'[dbo].[PurchaseItems]', N'MRP') IS NULL
                ALTER TABLE [dbo].[PurchaseItems] ADD [MRP] DECIMAL(18,2) NULL;
            """,

            // ProductBatches — batch-wise stock (medical)
            """
            IF OBJECT_ID(N'[dbo].[ProductBatches]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[ProductBatches] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [ProductId] INT NOT NULL,
                    [VariantId] INT NULL,
                    [WarehouseId] INT NOT NULL,
                    [BatchNo] NVARCHAR(100) NOT NULL,
                    [ExpiryDate] DATETIME2 NULL,
                    [PurchaseRate] DECIMAL(18,4) NOT NULL CONSTRAINT [DF_ProductBatches_PurchaseRate] DEFAULT 0,
                    [SaleRate] DECIMAL(18,4) NOT NULL CONSTRAINT [DF_ProductBatches_SaleRate] DEFAULT 0,
                    [Qty] DECIMAL(18,4) NOT NULL CONSTRAINT [DF_ProductBatches_Qty] DEFAULT 0,
                    [BusinessId] INT NOT NULL,
                    [BranchId] INT NOT NULL,
                    [CreatedAt] DATETIME2 NOT NULL CONSTRAINT [DF_ProductBatches_CreatedAt] DEFAULT GETUTCDATE(),
                    [CreatedBy] INT NOT NULL CONSTRAINT [DF_ProductBatches_CreatedBy] DEFAULT 1,
                    [UpdatedAt] DATETIME2 NULL,
                    [UpdatedBy] INT NULL,
                    CONSTRAINT [FK_ProductBatches_Products] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products]([Id]),
                    CONSTRAINT [FK_ProductBatches_Warehouses] FOREIGN KEY ([WarehouseId]) REFERENCES [dbo].[Warehouses]([Id])
                );
                CREATE UNIQUE INDEX [IX_ProductBatches_UniqueBatch]
                    ON [dbo].[ProductBatches]([BusinessId], [BranchId], [WarehouseId], [ProductId], [VariantId], [BatchNo]);
                CREATE INDEX [IX_ProductBatches_Product_Qty]
                    ON [dbo].[ProductBatches]([BusinessId], [BranchId], [ProductId], [Qty]);
            END
            """,

            // Sale invoice item batch fields
            """
            IF COL_LENGTH(N'[dbo].[SaleInvoiceItems]', N'ProductBatchId') IS NULL
                ALTER TABLE [dbo].[SaleInvoiceItems] ADD [ProductBatchId] INT NULL;
            """,
            """
            IF COL_LENGTH(N'[dbo].[SaleInvoiceItems]', N'BatchNo') IS NULL
                ALTER TABLE [dbo].[SaleInvoiceItems] ADD [BatchNo] NVARCHAR(100) NULL;
            """,
            """
            IF COL_LENGTH(N'[dbo].[SaleInvoiceItems]', N'ExpiryDate') IS NULL
                ALTER TABLE [dbo].[SaleInvoiceItems] ADD [ExpiryDate] DATETIME2 NULL;
            """,

            // Kitchen sections
            """
            IF OBJECT_ID(N'[dbo].[KitchenSections]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[KitchenSections] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [Name] NVARCHAR(100) NOT NULL,
                    [IsActive] BIT NOT NULL CONSTRAINT [DF_KitchenSections_IsActive] DEFAULT 1,
                    [DisplayOrder] INT NOT NULL CONSTRAINT [DF_KitchenSections_DisplayOrder] DEFAULT 0,
                    [BusinessId] INT NOT NULL CONSTRAINT [DF_KitchenSections_BusinessId] DEFAULT 1,
                    [BranchId] INT NOT NULL,
                    [CreatedAt] DATETIME2 NOT NULL CONSTRAINT [DF_KitchenSections_CreatedDate] DEFAULT GETUTCDATE(),
                    [CreatedBy] INT NULL,
                    [CreatedByName] NVARCHAR(MAX) NULL,
                    [UpdatedAt] DATETIME2 NULL,
                    [UpdatedBy] INT NULL,
                    [ModifiedByName] NVARCHAR(MAX) NULL,
                    [IsDeleted] BIT NOT NULL CONSTRAINT [DF_KitchenSections_IsDeleted] DEFAULT 0
                );
                CREATE UNIQUE INDEX [IX_KitchenSections_Business_Branch_Name]
                    ON [dbo].[KitchenSections]([BusinessId], [BranchId], [Name])
                    WHERE [IsDeleted] = 0;
            END
            """,

            // Kitchen orders
            """
            IF OBJECT_ID(N'[dbo].[KitchenOrders]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[KitchenOrders] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [OrderId] INT NULL,
                    [TableOrderId] INT NULL,
                    [TicketNo] NVARCHAR(30) NOT NULL CONSTRAINT [DF_KitchenOrders_TicketNo] DEFAULT N'',
                    [Status] INT NOT NULL CONSTRAINT [DF_KitchenOrders_Status] DEFAULT 0,
                    [CreatedAt] DATETIME2 NOT NULL CONSTRAINT [DF_KitchenOrders_CreatedAt] DEFAULT GETUTCDATE(),
                    [BusinessId] INT NOT NULL,
                    [BranchId] INT NOT NULL,
                    CONSTRAINT [FK_KitchenOrders_SaleInvoices_OrderId]
                        FOREIGN KEY ([OrderId]) REFERENCES [dbo].[SaleInvoices]([Id])
                );
                CREATE INDEX [IX_KitchenOrders_OrderId] ON [dbo].[KitchenOrders]([OrderId]);
                CREATE INDEX [IX_KitchenOrders_TableOrderId] ON [dbo].[KitchenOrders]([TableOrderId]);
                CREATE INDEX [IX_KitchenOrders_Branch_Status]
                    ON [dbo].[KitchenOrders]([BusinessId], [BranchId], [Status]);
            END
            """,
            """
            IF OBJECT_ID(N'[dbo].[KitchenOrderItems]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[KitchenOrderItems] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [KitchenOrderId] INT NOT NULL,
                    [ProductId] INT NOT NULL,
                    [Qty] DECIMAL(18,4) NOT NULL,
                    [Notes] NVARCHAR(500) NULL,
                    [Status] INT NOT NULL CONSTRAINT [DF_KitchenOrderItems_Status] DEFAULT 0,
                    CONSTRAINT [FK_KitchenOrderItems_KitchenOrders]
                        FOREIGN KEY ([KitchenOrderId]) REFERENCES [dbo].[KitchenOrders]([Id]) ON DELETE CASCADE,
                    CONSTRAINT [FK_KitchenOrderItems_Products]
                        FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products]([Id])
                );
            END
            """,

            // Upgrade KitchenOrders for table-fired KOTs + ticket number
            """
            IF COL_LENGTH(N'[dbo].[KitchenOrders]', N'TicketNo') IS NULL
                ALTER TABLE [dbo].[KitchenOrders] ADD [TicketNo] NVARCHAR(30) NOT NULL CONSTRAINT [DF_KitchenOrders_TicketNo] DEFAULT N'';
            """,
            """
            IF COL_LENGTH(N'[dbo].[KitchenOrders]', N'TableOrderId') IS NULL
                ALTER TABLE [dbo].[KitchenOrders] ADD [TableOrderId] INT NULL;
            """,
            """
            IF COL_LENGTH(N'[dbo].[KitchenOrders]', N'OrderId') IS NOT NULL
               AND EXISTS (
                   SELECT 1 FROM sys.columns
                   WHERE object_id = OBJECT_ID(N'[dbo].[KitchenOrders]') AND name = N'OrderId' AND is_nullable = 0)
            BEGIN
                DECLARE @fk NVARCHAR(200) = (
                    SELECT TOP 1 fk.name
                    FROM sys.foreign_keys fk
                    INNER JOIN sys.foreign_key_columns fkc ON fk.object_id = fkc.constraint_object_id
                    INNER JOIN sys.columns c ON fkc.parent_object_id = c.object_id AND fkc.parent_column_id = c.column_id
                    WHERE fk.parent_object_id = OBJECT_ID(N'[dbo].[KitchenOrders]') AND c.name = N'OrderId'
                );
                IF @fk IS NOT NULL EXEC(N'ALTER TABLE [dbo].[KitchenOrders] DROP CONSTRAINT [' + @fk + N']');
                ALTER TABLE [dbo].[KitchenOrders] ALTER COLUMN [OrderId] INT NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_KitchenOrders_SaleInvoices_OrderId')
                    ALTER TABLE [dbo].[KitchenOrders] WITH NOCHECK
                        ADD CONSTRAINT [FK_KitchenOrders_SaleInvoices_OrderId]
                        FOREIGN KEY ([OrderId]) REFERENCES [dbo].[SaleInvoices]([Id]);
            END
            """,
            """
            IF COL_LENGTH(N'[dbo].[KitchenOrderItems]', N'Notes') IS NULL
                ALTER TABLE [dbo].[KitchenOrderItems] ADD [Notes] NVARCHAR(500) NULL;
            """,
            """
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_KitchenOrders_TableOrderId' AND object_id = OBJECT_ID(N'[dbo].[KitchenOrders]'))
               AND COL_LENGTH(N'[dbo].[KitchenOrders]', N'TableOrderId') IS NOT NULL
                CREATE INDEX [IX_KitchenOrders_TableOrderId] ON [dbo].[KitchenOrders]([TableOrderId]);
            """,

            // Product FK to kitchen section (after KitchenSections exists)
            """
            IF COL_LENGTH(N'[dbo].[Products]', N'KitchenSectionId') IS NOT NULL
               AND NOT EXISTS (
                   SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Products_KitchenSections_KitchenSectionId')
               AND OBJECT_ID(N'[dbo].[KitchenSections]', N'U') IS NOT NULL
                ALTER TABLE [dbo].[Products] WITH NOCHECK
                    ADD CONSTRAINT [FK_Products_KitchenSections_KitchenSectionId]
                    FOREIGN KEY ([KitchenSectionId]) REFERENCES [dbo].[KitchenSections]([Id]);
            """,

            // Waiter assignment on sales / table orders
            """
            IF COL_LENGTH(N'[dbo].[SaleInvoices]', N'WaiterId') IS NULL
                ALTER TABLE [dbo].[SaleInvoices] ADD [WaiterId] INT NULL;
            """,
            """
            IF COL_LENGTH(N'[dbo].[SaleInvoices]', N'WaiterName') IS NULL
                ALTER TABLE [dbo].[SaleInvoices] ADD [WaiterName] NVARCHAR(200) NULL;
            """,
            """
            IF OBJECT_ID(N'[dbo].[TableOrders]', N'U') IS NOT NULL
               AND COL_LENGTH(N'[dbo].[TableOrders]', N'WaiterId') IS NULL
                ALTER TABLE [dbo].[TableOrders] ADD [WaiterId] INT NULL;
            """,
            """
            IF OBJECT_ID(N'[dbo].[TableOrders]', N'U') IS NOT NULL
               AND COL_LENGTH(N'[dbo].[TableOrders]', N'WaiterName') IS NULL
                ALTER TABLE [dbo].[TableOrders] ADD [WaiterName] NVARCHAR(200) NULL;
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
                logger.LogWarning(ex, "MedicalRestaurantDatabaseInitializer batch skipped or partially applied.");
            }
        }
    }

    public static async Task SeedDefaultKitchenSectionsAsync(POSDbContext context, ILogger logger)
    {
        await EnsureSchemaAsync(context, logger);

        var branches = await context.Branches
            .AsNoTracking()
            .Where(b => !b.IsDeleted)
            .Select(b => new { b.Id, b.BusinessId })
            .ToListAsync();

        var defaults = new[] { ("Hot", 1), ("Cold", 2), ("Grill", 3), ("Bar", 4) };

        foreach (var branch in branches)
        {
            foreach (var (name, order) in defaults)
            {
                var exists = await context.KitchenSections
                    .IgnoreQueryFilters()
                    .AnyAsync(s =>
                        s.BusinessId == branch.BusinessId &&
                        s.BranchId == branch.Id &&
                        s.Name == name &&
                        !s.IsDeleted);

                if (exists) continue;

                context.KitchenSections.Add(new Domain.KitchenSection
                {
                    Name = name,
                    DisplayOrder = order,
                    IsActive = true,
                    BusinessId = branch.BusinessId,
                    BranchId = branch.Id
                });
            }
        }

        await context.SaveChangesAsync();
        logger.LogInformation("Kitchen sections seed completed for {BranchCount} branch(es).", branches.Count);
    }
}
