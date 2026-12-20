using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace POSSystem.Infrastructure.Data;

public static class TaxRateDatabaseInitializer
{
    public static async Task EnsureSchemaAsync(POSDbContext context, ILogger logger)
    {
        var batches = new[]
        {
            """
            IF OBJECT_ID(N'[dbo].[Branches]', N'U') IS NOT NULL
               AND OBJECT_ID(N'[dbo].[TaxRates]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[TaxRates] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [Name] NVARCHAR(100) NOT NULL,
                    [Rate] DECIMAL(9,4) NOT NULL CONSTRAINT [DF_TaxRates_Rate] DEFAULT 0,
                    [Description] NVARCHAR(250) NULL,
                    [IsActive] BIT NOT NULL CONSTRAINT [DF_TaxRates_IsActive] DEFAULT 1,
                    [BusinessId] INT NOT NULL CONSTRAINT [DF_TaxRates_BusinessId] DEFAULT 1,
                    [BranchId] INT NOT NULL,
                    [CreatedAt] DATETIME2 NOT NULL CONSTRAINT [DF_TaxRates_CreatedDate] DEFAULT GETUTCDATE(),
                    [CreatedBy] INT NULL,
                    [UpdatedAt] DATETIME2 NULL,
                    [UpdatedBy] INT NULL,
                    [IsDeleted] BIT NOT NULL CONSTRAINT [DF_TaxRates_IsDeleted] DEFAULT 0,
                    CONSTRAINT [FK_TaxRates_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [dbo].[Branches]([Id])
                );
            END
            """,
            """
            IF OBJECT_ID(N'[dbo].[TaxRates]', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'idx_taxrate_business_branch_name' AND object_id = OBJECT_ID(N'[dbo].[TaxRates]'))
                CREATE UNIQUE INDEX [idx_taxrate_business_branch_name] ON [dbo].[TaxRates]([BusinessId], [BranchId], [Name]) WHERE [IsDeleted] = 0;
            """,
            """
            IF OBJECT_ID(N'[dbo].[Products]', N'U') IS NOT NULL
               AND OBJECT_ID(N'[dbo].[TaxRates]', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Products]') AND name = N'TaxRateId')
                ALTER TABLE [dbo].[Products] ADD [TaxRateId] INT NULL;
            """,
            """
            IF OBJECT_ID(N'[dbo].[Products]', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.Products', N'TaxRateId') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Products_TaxRates_TaxRateId')
                ALTER TABLE [dbo].[Products] ADD CONSTRAINT [FK_Products_TaxRates_TaxRateId]
                    FOREIGN KEY ([TaxRateId]) REFERENCES [dbo].[TaxRates]([Id]);
            """
        };

        foreach (var batch in batches)
        {
            try
            {
                await context.Database.ExecuteSqlRawAsync(batch);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "TaxRate schema batch skipped or partially applied.");
            }
        }
    }
}
