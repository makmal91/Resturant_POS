using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace POSSystem.Infrastructure.Data;

/// <summary>
/// Standardizes audit columns across all user tables to:
/// CreatedAt, CreatedBy, UpdatedAt, UpdatedBy.
/// Maps legacy names then drops them. Safe to re-run.
/// </summary>
public static class AuditColumnStandardizer
{
    // Legacy SQL names kept as concatenations so source search/replace does not corrupt this script.
    private const string LegacyCreatedDate = "Created" + "Date";
    private const string LegacyUpdatedDate = "Updated" + "Date";
    private const string LegacyCreatedById = "CreatedBy" + "Id";
    private const string LegacyModifiedById = "ModifiedBy" + "Id";

    public static async Task EnsureStandardAuditColumnsAsync(POSDbContext context, ILogger logger)
    {
        var sql = $"""
            SET NOCOUNT ON;

            DECLARE @schema SYSNAME = N'dbo';
            DECLARE @tbl SYSNAME;
            DECLARE @sql NVARCHAR(MAX);
            DECLARE @legacyCreatedDate SYSNAME = N'{LegacyCreatedDate}';
            DECLARE @legacyUpdatedDate SYSNAME = N'{LegacyUpdatedDate}';
            DECLARE @legacyCreatedById SYSNAME = N'{LegacyCreatedById}';
            DECLARE @legacyModifiedById SYSNAME = N'{LegacyModifiedById}';

            DECLARE table_cursor CURSOR LOCAL FAST_FORWARD FOR
            SELECT t.name
            FROM sys.tables t
            INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
            WHERE s.name = @schema
              AND t.is_ms_shipped = 0
              AND t.name NOT LIKE '\_\_EFMigrationsHistory' ESCAPE '\'
              AND t.name NOT LIKE 'sys%';

            OPEN table_cursor;
            FETCH NEXT FROM table_cursor INTO @tbl;

            WHILE @@FETCH_STATUS = 0
            BEGIN
                -- CreatedAt
                IF COL_LENGTH(@schema + '.' + @tbl, 'CreatedAt') IS NULL
                BEGIN
                    IF COL_LENGTH(@schema + '.' + @tbl, @legacyCreatedDate) IS NOT NULL
                        SET @sql = N'EXEC sp_rename N''' + @schema + N'.' + @tbl + N'.' + @legacyCreatedDate + N''', N''CreatedAt'', ''COLUMN'';';
                    ELSE IF COL_LENGTH(@schema + '.' + @tbl, 'CreatedOn') IS NOT NULL
                        SET @sql = N'EXEC sp_rename N''' + @schema + N'.' + @tbl + N'.CreatedOn'', N''CreatedAt'', ''COLUMN'';';
                    ELSE IF COL_LENGTH(@schema + '.' + @tbl, 'InsertedDate') IS NOT NULL
                        SET @sql = N'EXEC sp_rename N''' + @schema + N'.' + @tbl + N'.InsertedDate'', N''CreatedAt'', ''COLUMN'';';
                    ELSE
                        SET @sql = N'ALTER TABLE [' + @schema + N'].[' + @tbl + N'] ADD [CreatedAt] DATETIME2 NOT NULL CONSTRAINT [DF_' + @tbl + N'_CreatedAt] DEFAULT SYSUTCDATETIME();';
                    BEGIN TRY EXEC sp_executesql @sql; END TRY BEGIN CATCH END CATCH;
                END

                -- CreatedBy
                IF COL_LENGTH(@schema + '.' + @tbl, 'CreatedBy') IS NULL
                BEGIN
                    IF COL_LENGTH(@schema + '.' + @tbl, @legacyCreatedById) IS NOT NULL
                        SET @sql = N'EXEC sp_rename N''' + @schema + N'.' + @tbl + N'.' + @legacyCreatedById + N''', N''CreatedBy'', ''COLUMN'';';
                    ELSE IF COL_LENGTH(@schema + '.' + @tbl, 'InsertedBy') IS NOT NULL
                        SET @sql = N'EXEC sp_rename N''' + @schema + N'.' + @tbl + N'.InsertedBy'', N''CreatedBy'', ''COLUMN'';';
                    ELSE
                        SET @sql = N'ALTER TABLE [' + @schema + N'].[' + @tbl + N'] ADD [CreatedBy] INT NOT NULL CONSTRAINT [DF_' + @tbl + N'_CreatedBy] DEFAULT 1;';
                    BEGIN TRY EXEC sp_executesql @sql; END TRY BEGIN CATCH END CATCH;
                END

                IF COL_LENGTH(@schema + '.' + @tbl, 'CreatedBy') IS NOT NULL
                BEGIN
                    SET @sql = N'UPDATE [' + @schema + N'].[' + @tbl + N'] SET [CreatedBy] = 1 WHERE [CreatedBy] IS NULL OR [CreatedBy] <= 0;';
                    BEGIN TRY EXEC sp_executesql @sql; END TRY BEGIN CATCH END CATCH;
                END

                -- UpdatedAt
                IF COL_LENGTH(@schema + '.' + @tbl, 'UpdatedAt') IS NULL
                BEGIN
                    IF COL_LENGTH(@schema + '.' + @tbl, @legacyUpdatedDate) IS NOT NULL
                        SET @sql = N'EXEC sp_rename N''' + @schema + N'.' + @tbl + N'.' + @legacyUpdatedDate + N''', N''UpdatedAt'', ''COLUMN'';';
                    ELSE IF COL_LENGTH(@schema + '.' + @tbl, 'ModifiedDate') IS NOT NULL
                        SET @sql = N'EXEC sp_rename N''' + @schema + N'.' + @tbl + N'.ModifiedDate'', N''UpdatedAt'', ''COLUMN'';';
                    ELSE IF COL_LENGTH(@schema + '.' + @tbl, 'UpdatedOn') IS NOT NULL
                        SET @sql = N'EXEC sp_rename N''' + @schema + N'.' + @tbl + N'.UpdatedOn'', N''UpdatedAt'', ''COLUMN'';';
                    ELSE IF COL_LENGTH(@schema + '.' + @tbl, 'UpdateDate') IS NOT NULL
                        SET @sql = N'EXEC sp_rename N''' + @schema + N'.' + @tbl + N'.UpdateDate'', N''UpdatedAt'', ''COLUMN'';';
                    ELSE IF COL_LENGTH(@schema + '.' + @tbl, 'LastUpdated') IS NOT NULL
                        SET @sql = N'EXEC sp_rename N''' + @schema + N'.' + @tbl + N'.LastUpdated'', N''UpdatedAt'', ''COLUMN'';';
                    ELSE
                        SET @sql = N'ALTER TABLE [' + @schema + N'].[' + @tbl + N'] ADD [UpdatedAt] DATETIME2 NULL;';
                    BEGIN TRY EXEC sp_executesql @sql; END TRY BEGIN CATCH END CATCH;
                END

                -- UpdatedBy
                IF COL_LENGTH(@schema + '.' + @tbl, 'UpdatedBy') IS NULL
                BEGIN
                    IF COL_LENGTH(@schema + '.' + @tbl, @legacyModifiedById) IS NOT NULL
                        SET @sql = N'EXEC sp_rename N''' + @schema + N'.' + @tbl + N'.' + @legacyModifiedById + N''', N''UpdatedBy'', ''COLUMN'';';
                    ELSE IF COL_LENGTH(@schema + '.' + @tbl, 'LastModifiedBy') IS NOT NULL
                        SET @sql = N'EXEC sp_rename N''' + @schema + N'.' + @tbl + N'.LastModifiedBy'', N''UpdatedBy'', ''COLUMN'';';
                    ELSE
                        SET @sql = N'ALTER TABLE [' + @schema + N'].[' + @tbl + N'] ADD [UpdatedBy] INT NULL;';
                    BEGIN TRY EXEC sp_executesql @sql; END TRY BEGIN CATCH END CATCH;
                END

                -- Drop display-name legacy columns
                IF COL_LENGTH(@schema + '.' + @tbl, 'CreatedByName') IS NOT NULL
                BEGIN
                    SET @sql = N'ALTER TABLE [' + @schema + N'].[' + @tbl + N'] DROP COLUMN [CreatedByName];';
                    BEGIN TRY EXEC sp_executesql @sql; END TRY BEGIN CATCH END CATCH;
                END
                IF COL_LENGTH(@schema + '.' + @tbl, 'ModifiedByName') IS NOT NULL
                BEGIN
                    SET @sql = N'ALTER TABLE [' + @schema + N'].[' + @tbl + N'] DROP COLUMN [ModifiedByName];';
                    BEGIN TRY EXEC sp_executesql @sql; END TRY BEGIN CATCH END CATCH;
                END

                -- If both legacy + standard remain, merge then drop legacy
                IF COL_LENGTH(@schema + '.' + @tbl, 'CreatedAt') IS NOT NULL AND COL_LENGTH(@schema + '.' + @tbl, @legacyCreatedDate) IS NOT NULL
                BEGIN
                    SET @sql = N'UPDATE [' + @schema + N'].[' + @tbl + N'] SET [CreatedAt] = COALESCE([CreatedAt], [' + @legacyCreatedDate + N']); ALTER TABLE [' + @schema + N'].[' + @tbl + N'] DROP COLUMN [' + @legacyCreatedDate + N'];';
                    BEGIN TRY EXEC sp_executesql @sql; END TRY BEGIN CATCH END CATCH;
                END
                IF COL_LENGTH(@schema + '.' + @tbl, 'CreatedBy') IS NOT NULL AND COL_LENGTH(@schema + '.' + @tbl, @legacyCreatedById) IS NOT NULL
                BEGIN
                    SET @sql = N'UPDATE [' + @schema + N'].[' + @tbl + N'] SET [CreatedBy] = COALESCE(NULLIF([CreatedBy],0), [' + @legacyCreatedById + N'], 1); ALTER TABLE [' + @schema + N'].[' + @tbl + N'] DROP COLUMN [' + @legacyCreatedById + N'];';
                    BEGIN TRY EXEC sp_executesql @sql; END TRY BEGIN CATCH END CATCH;
                END
                IF COL_LENGTH(@schema + '.' + @tbl, 'UpdatedAt') IS NOT NULL AND COL_LENGTH(@schema + '.' + @tbl, @legacyUpdatedDate) IS NOT NULL
                BEGIN
                    SET @sql = N'UPDATE [' + @schema + N'].[' + @tbl + N'] SET [UpdatedAt] = COALESCE([UpdatedAt], [' + @legacyUpdatedDate + N']); ALTER TABLE [' + @schema + N'].[' + @tbl + N'] DROP COLUMN [' + @legacyUpdatedDate + N'];';
                    BEGIN TRY EXEC sp_executesql @sql; END TRY BEGIN CATCH END CATCH;
                END
                IF COL_LENGTH(@schema + '.' + @tbl, 'UpdatedBy') IS NOT NULL AND COL_LENGTH(@schema + '.' + @tbl, @legacyModifiedById) IS NOT NULL
                BEGIN
                    SET @sql = N'UPDATE [' + @schema + N'].[' + @tbl + N'] SET [UpdatedBy] = COALESCE([UpdatedBy], [' + @legacyModifiedById + N']); ALTER TABLE [' + @schema + N'].[' + @tbl + N'] DROP COLUMN [' + @legacyModifiedById + N'];';
                    BEGIN TRY EXEC sp_executesql @sql; END TRY BEGIN CATCH END CATCH;
                END

                FETCH NEXT FROM table_cursor INTO @tbl;
            END

            CLOSE table_cursor;
            DEALLOCATE table_cursor;
            """;

        try
        {
            await context.Database.ExecuteSqlRawAsync(sql);
            logger.LogInformation("Audit column standardization completed (CreatedAt/CreatedBy/UpdatedAt/UpdatedBy).");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Audit column standardization skipped or partially applied.");
        }
    }
}
