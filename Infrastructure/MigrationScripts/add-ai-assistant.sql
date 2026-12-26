BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225180049_AddAiAssistant'
)
BEGIN
    CREATE TABLE [AiSettings] (
        [Id] int NOT NULL IDENTITY,
        [IsEnabled] bit NOT NULL,
        [Model] nvarchar(100) NOT NULL,
        [ApiKeyProtected] nvarchar(max) NULL,
        [ApiKeyUpdatedAt] datetime2 NULL,
        [MonthlyQuestionLimit] int NOT NULL,
        [DailyLimit] int NOT NULL,
        [MonthlyCostLimitUsd] decimal(18,6) NOT NULL,
        [MaxInputTokens] int NOT NULL,
        [MaxOutputTokens] int NOT NULL,
        [WarningPercent] int NOT NULL,
        [InputPricePerMillionUsd] decimal(18,6) NOT NULL,
        [OutputPricePerMillionUsd] decimal(18,6) NOT NULL,
        [UsdPkrRate] decimal(18,4) NOT NULL,
        [TimeZoneId] nvarchar(100) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedBy] int NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [UpdatedBy] int NULL,
        CONSTRAINT [PK_AiSettings] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225180049_AddAiAssistant'
)
BEGIN
    CREATE TABLE [AiUsageLogs] (
        [Id] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [Model] nvarchar(100) NOT NULL,
        [InputTokens] int NOT NULL,
        [OutputTokens] int NOT NULL,
        [CostUsd] decimal(18,8) NOT NULL,
        [Status] int NOT NULL,
        [BusinessId] int NOT NULL DEFAULT 1,
        [BranchId] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (GETUTCDATE()),
        [CreatedBy] int NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [UpdatedBy] int NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_AiUsageLogs] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225180049_AddAiAssistant'
)
BEGIN
    CREATE INDEX [idx_aiusagelogs_branchid] ON [AiUsageLogs] ([BranchId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225180049_AddAiAssistant'
)
BEGIN
    CREATE INDEX [idx_aiusagelogs_business_branch] ON [AiUsageLogs] ([BusinessId], [BranchId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225180049_AddAiAssistant'
)
BEGIN
    CREATE INDEX [idx_aiusagelogs_businessid] ON [AiUsageLogs] ([BusinessId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225180049_AddAiAssistant'
)
BEGIN
    CREATE INDEX [idx_aiusagelogs_createdat] ON [AiUsageLogs] ([CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225180049_AddAiAssistant'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225180049_AddAiAssistant', N'8.0.0');
END;
GO

COMMIT;
GO

