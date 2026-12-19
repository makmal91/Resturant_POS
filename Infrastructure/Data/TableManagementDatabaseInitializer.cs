using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace POSSystem.Infrastructure.Data;

public static class TableManagementDatabaseInitializer
{
    public static async Task EnsureSchemaAsync(POSDbContext context, ILogger logger)
    {
        var batches = new[]
        {
            """
            IF COL_LENGTH(N'[dbo].[Tables]', N'Name') IS NULL
                ALTER TABLE [dbo].[Tables] ADD [Name] NVARCHAR(50) NOT NULL CONSTRAINT [DF_Tables_Name] DEFAULT N'';
            """,
            """
            UPDATE t SET t.[Name] = N'T-' + RIGHT(N'00' + CAST(t.[TableNumber] AS NVARCHAR(10)), 2)
            FROM [dbo].[Tables] t
            WHERE (t.[Name] IS NULL OR t.[Name] = N'') AND t.[IsDeleted] = 0;
            """,
            """
            IF OBJECT_ID(N'[dbo].[TableOrders]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[TableOrders] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [TableId] INT NOT NULL,
                    [Status] INT NOT NULL CONSTRAINT [DF_TableOrders_Status] DEFAULT 0,
                    [OpenTime] DATETIME2 NOT NULL CONSTRAINT [DF_TableOrders_OpenTime] DEFAULT GETUTCDATE(),
                    [CloseTime] DATETIME2 NULL,
                    [GuestCount] INT NULL,
                    [Notes] NVARCHAR(500) NULL,
                    [SplitFromOrderId] INT NULL,
                    [MergedIntoOrderId] INT NULL,
                    [BusinessId] INT NOT NULL,
                    [BranchId] INT NOT NULL,
                    CONSTRAINT [FK_TableOrders_Tables_TableId]
                        FOREIGN KEY ([TableId]) REFERENCES [dbo].[Tables]([Id])
                );
                CREATE INDEX [IX_TableOrders_TableId] ON [dbo].[TableOrders]([TableId]);
                CREATE INDEX [IX_TableOrders_Branch_Status]
                    ON [dbo].[TableOrders]([BusinessId], [BranchId], [Status]);
            END
            """,
            """
            IF OBJECT_ID(N'[dbo].[TableOrderItems]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[TableOrderItems] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [TableOrderId] INT NOT NULL,
                    [ProductId] INT NOT NULL,
                    [VariantId] INT NULL,
                    [UnitId] INT NULL,
                    [Qty] DECIMAL(18,4) NOT NULL,
                    [UnitPrice] DECIMAL(18,2) NOT NULL CONSTRAINT [DF_TableOrderItems_UnitPrice] DEFAULT 0,
                    [DiscountAmount] DECIMAL(18,2) NOT NULL CONSTRAINT [DF_TableOrderItems_DiscountAmount] DEFAULT 0,
                    [TaxPercent] DECIMAL(18,2) NOT NULL CONSTRAINT [DF_TableOrderItems_TaxPercent] DEFAULT 0,
                    [LineTotal] DECIMAL(18,2) NOT NULL CONSTRAINT [DF_TableOrderItems_LineTotal] DEFAULT 0,
                    [ItemNote] NVARCHAR(500) NULL,
                    [IsDeleted] BIT NOT NULL CONSTRAINT [DF_TableOrderItems_IsDeleted] DEFAULT 0,
                    CONSTRAINT [FK_TableOrderItems_TableOrders]
                        FOREIGN KEY ([TableOrderId]) REFERENCES [dbo].[TableOrders]([Id]) ON DELETE CASCADE,
                    CONSTRAINT [FK_TableOrderItems_Products]
                        FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products]([Id])
                );
            END
            """,
            """
            IF COL_LENGTH(N'[dbo].[TableOrders]', N'SaleInvoiceId') IS NULL
                ALTER TABLE [dbo].[TableOrders] ADD [SaleInvoiceId] INT NULL;
            IF COL_LENGTH(N'[dbo].[TableOrders]', N'SaleInvoiceId') IS NOT NULL
               AND NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = N'IX_TableOrders_SaleInvoiceId'
                      AND object_id = OBJECT_ID(N'[dbo].[TableOrders]'))
                CREATE INDEX [IX_TableOrders_SaleInvoiceId] ON [dbo].[TableOrders]([SaleInvoiceId]);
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
                logger.LogWarning(ex, "TableManagementDatabaseInitializer batch skipped or partially applied.");
            }
        }
    }
}
