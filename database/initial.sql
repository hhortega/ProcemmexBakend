IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [Alerts] (
            [Id] uniqueidentifier NOT NULL,
            [MachineId] uniqueidentifier NULL,
            [Code] nvarchar(max) NOT NULL,
            [Message] nvarchar(max) NOT NULL,
            [Severity] nvarchar(max) NOT NULL,
            [CreatedAt] datetimeoffset NOT NULL,
            [AcknowledgedAt] datetimeoffset NULL,
            [AcknowledgedByUserId] uniqueidentifier NULL,
            CONSTRAINT [PK_Alerts] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [Areas] (
            [Id] uniqueidentifier NOT NULL,
            [Name] nvarchar(max) NOT NULL,
            [Description] nvarchar(max) NULL,
            [IsActive] bit NOT NULL,
            CONSTRAINT [PK_Areas] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [DowntimeEvents] (
            [Id] uniqueidentifier NOT NULL,
            [MachineId] uniqueidentifier NOT NULL,
            [ProductionOrderId] uniqueidentifier NULL,
            [OperatorId] uniqueidentifier NULL,
            [ShiftId] uniqueidentifier NULL,
            [DowntimeReasonId] uniqueidentifier NULL,
            [StartedAt] datetimeoffset NOT NULL,
            [EndedAt] datetimeoffset NULL,
            [IsAutomatic] bit NOT NULL,
            [Notes] nvarchar(max) NULL,
            CONSTRAINT [PK_DowntimeEvents] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [DowntimeReasons] (
            [Id] uniqueidentifier NOT NULL,
            [Code] nvarchar(max) NOT NULL,
            [Name] nvarchar(max) NOT NULL,
            [IsPlanned] bit NOT NULL,
            [IsActive] bit NOT NULL,
            CONSTRAINT [PK_DowntimeReasons] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [ErpIntegrationSettings] (
            [Id] uniqueidentifier NOT NULL,
            [Name] nvarchar(max) NOT NULL,
            [ConnectorType] nvarchar(max) NOT NULL,
            [ConfigurationJson] nvarchar(max) NOT NULL,
            [IsEnabled] bit NOT NULL,
            [LastSyncAt] datetimeoffset NULL,
            CONSTRAINT [PK_ErpIntegrationSettings] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [GoodPieces] (
            [Id] uniqueidentifier NOT NULL,
            [ProductionOrderId] uniqueidentifier NOT NULL,
            [MachineId] uniqueidentifier NOT NULL,
            [OperatorId] uniqueidentifier NULL,
            [ShiftId] uniqueidentifier NULL,
            [Quantity] int NOT NULL,
            [OccurredAt] datetimeoffset NOT NULL,
            CONSTRAINT [PK_GoodPieces] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [OpcServers] (
            [Id] uniqueidentifier NOT NULL,
            [Name] nvarchar(max) NOT NULL,
            [EndpointUrl] nvarchar(max) NOT NULL,
            [UseSecurity] bit NOT NULL,
            [Username] nvarchar(max) NULL,
            [ProtectedPassword] nvarchar(max) NULL,
            [IsEnabled] bit NOT NULL,
            CONSTRAINT [PK_OpcServers] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [OpcTags] (
            [Id] uniqueidentifier NOT NULL,
            [OpcServerId] uniqueidentifier NOT NULL,
            [MachineId] uniqueidentifier NOT NULL,
            [NodeId] nvarchar(max) NOT NULL,
            [Name] nvarchar(max) NOT NULL,
            [Purpose] nvarchar(max) NOT NULL,
            [SamplingIntervalMs] int NOT NULL,
            [IsEnabled] bit NOT NULL,
            CONSTRAINT [PK_OpcTags] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [Operators] (
            [Id] uniqueidentifier NOT NULL,
            [EmployeeNumber] nvarchar(max) NOT NULL,
            [Name] nvarchar(max) NOT NULL,
            [IsActive] bit NOT NULL,
            CONSTRAINT [PK_Operators] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [ProductionEvents] (
            [Id] uniqueidentifier NOT NULL,
            [ProductionOrderId] uniqueidentifier NOT NULL,
            [MachineId] uniqueidentifier NOT NULL,
            [OperatorId] uniqueidentifier NULL,
            [ShiftId] uniqueidentifier NULL,
            [Type] nvarchar(max) NOT NULL,
            [Quantity] int NOT NULL,
            [OccurredAt] datetimeoffset NOT NULL,
            [Source] nvarchar(max) NULL,
            [CorrelationId] nvarchar(max) NULL,
            CONSTRAINT [PK_ProductionEvents] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [ProductionOrders] (
            [Id] uniqueidentifier NOT NULL,
            [ErpOrderNumber] nvarchar(450) NOT NULL,
            [PartNumber] nvarchar(max) NOT NULL,
            [PartDescription] nvarchar(max) NOT NULL,
            [RequiredQuantity] int NOT NULL,
            [GoodQuantity] int NOT NULL,
            [ScrapQuantity] int NOT NULL,
            [ReworkQuantity] int NOT NULL,
            [TotalProducedQuantity] AS [GoodQuantity] + [ScrapQuantity] + [ReworkQuantity] PERSISTED,
            [Status] nvarchar(max) NOT NULL,
            [DueDate] datetimeoffset NULL,
            [CreatedAt] datetimeoffset NOT NULL,
            [UpdatedAt] datetimeoffset NOT NULL,
            CONSTRAINT [PK_ProductionOrders] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [ReworkEvents] (
            [Id] uniqueidentifier NOT NULL,
            [ProductionOrderId] uniqueidentifier NOT NULL,
            [MachineId] uniqueidentifier NOT NULL,
            [OperatorId] uniqueidentifier NULL,
            [ShiftId] uniqueidentifier NULL,
            [Quantity] int NOT NULL,
            [Reason] nvarchar(max) NULL,
            [OccurredAt] datetimeoffset NOT NULL,
            CONSTRAINT [PK_ReworkEvents] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [Roles] (
            [Id] uniqueidentifier NOT NULL,
            [Name] nvarchar(max) NOT NULL,
            CONSTRAINT [PK_Roles] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [ScrapEvents] (
            [Id] uniqueidentifier NOT NULL,
            [ProductionOrderId] uniqueidentifier NOT NULL,
            [MachineId] uniqueidentifier NOT NULL,
            [ScrapTypeId] uniqueidentifier NOT NULL,
            [OperatorId] uniqueidentifier NULL,
            [ShiftId] uniqueidentifier NULL,
            [Quantity] int NOT NULL,
            [Notes] nvarchar(max) NULL,
            [OccurredAt] datetimeoffset NOT NULL,
            CONSTRAINT [PK_ScrapEvents] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [ScrapTypes] (
            [Id] uniqueidentifier NOT NULL,
            [Code] nvarchar(max) NOT NULL,
            [Name] nvarchar(max) NOT NULL,
            [IsActive] bit NOT NULL,
            CONSTRAINT [PK_ScrapTypes] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [Shifts] (
            [Id] uniqueidentifier NOT NULL,
            [Name] nvarchar(max) NOT NULL,
            [StartTime] time NOT NULL,
            [EndTime] time NOT NULL,
            [IsActive] bit NOT NULL,
            CONSTRAINT [PK_Shifts] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [TagReadings] (
            [Id] uniqueidentifier NOT NULL,
            [OpcTagId] uniqueidentifier NOT NULL,
            [Value] nvarchar(max) NOT NULL,
            [StatusCode] bigint NOT NULL,
            [IsGoodQuality] bit NOT NULL,
            [SourceTimestamp] datetimeoffset NOT NULL,
            [ReceivedAt] datetimeoffset NOT NULL,
            CONSTRAINT [PK_TagReadings] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [Users] (
            [Id] uniqueidentifier NOT NULL,
            [UserName] nvarchar(max) NOT NULL,
            [PasswordHash] nvarchar(max) NOT NULL,
            [IsActive] bit NOT NULL,
            [RoleId] uniqueidentifier NOT NULL,
            CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [Machines] (
            [Id] uniqueidentifier NOT NULL,
            [Code] nvarchar(450) NOT NULL,
            [Name] nvarchar(max) NOT NULL,
            [AreaId] uniqueidentifier NOT NULL,
            [Status] nvarchar(max) NOT NULL,
            [LastCommunicationAt] datetimeoffset NULL,
            [StopDetectionSeconds] int NOT NULL,
            [CommunicationTimeoutSeconds] int NOT NULL,
            [IsActive] bit NOT NULL,
            CONSTRAINT [PK_Machines] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_Machines_Areas_AreaId] FOREIGN KEY ([AreaId]) REFERENCES [Areas] ([Id]) ON DELETE NO ACTION
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [MachineAssignments] (
            [Id] uniqueidentifier NOT NULL,
            [ProductionOrderId] uniqueidentifier NOT NULL,
            [MachineId] uniqueidentifier NOT NULL,
            [OperatorId] uniqueidentifier NULL,
            [AssignedAt] datetimeoffset NOT NULL,
            [StartedAt] datetimeoffset NULL,
            [EndedAt] datetimeoffset NULL,
            [IsActive] bit NOT NULL,
            CONSTRAINT [PK_MachineAssignments] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_MachineAssignments_ProductionOrders_ProductionOrderId] FOREIGN KEY ([ProductionOrderId]) REFERENCES [ProductionOrders] ([Id]) ON DELETE CASCADE
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE TABLE [ProductionOrderOperations] (
            [Id] uniqueidentifier NOT NULL,
            [ProductionOrderId] uniqueidentifier NOT NULL,
            [Sequence] int NOT NULL,
            [OperationCode] nvarchar(max) NOT NULL,
            [Description] nvarchar(max) NOT NULL,
            [AreaId] uniqueidentifier NULL,
            [PlannedQuantity] int NULL,
            CONSTRAINT [PK_ProductionOrderOperations] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_ProductionOrderOperations_Areas_AreaId] FOREIGN KEY ([AreaId]) REFERENCES [Areas] ([Id]),
            CONSTRAINT [FK_ProductionOrderOperations_ProductionOrders_ProductionOrderId] FOREIGN KEY ([ProductionOrderId]) REFERENCES [ProductionOrders] ([Id]) ON DELETE CASCADE
        );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Description', N'IsActive', N'Name') AND [object_id] = OBJECT_ID(N'[Areas]'))
            SET IDENTITY_INSERT [Areas] ON;
        EXEC(N'INSERT INTO [Areas] ([Id], [Description], [IsActive], [Name])
        VALUES (''10000000-0000-0000-0000-000000000001'', NULL, CAST(1 AS bit), N''Láser''),
        (''10000000-0000-0000-0000-000000000002'', NULL, CAST(1 AS bit), N''Dobladora''),
        (''10000000-0000-0000-0000-000000000003'', NULL, CAST(1 AS bit), N''Punzonadora'')');
        IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Description', N'IsActive', N'Name') AND [object_id] = OBJECT_ID(N'[Areas]'))
            SET IDENTITY_INSERT [Areas] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'EndTime', N'IsActive', N'Name', N'StartTime') AND [object_id] = OBJECT_ID(N'[Shifts]'))
            SET IDENTITY_INSERT [Shifts] ON;
        EXEC(N'INSERT INTO [Shifts] ([Id], [EndTime], [IsActive], [Name], [StartTime])
        VALUES (''30000000-0000-0000-0000-000000000001'', ''17:00:00'', CAST(1 AS bit), N''Turno 1'', ''07:00:00''),
        (''30000000-0000-0000-0000-000000000002'', ''07:00:00'', CAST(1 AS bit), N''Turno 2'', ''22:00:00'')');
        IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'EndTime', N'IsActive', N'Name', N'StartTime') AND [object_id] = OBJECT_ID(N'[Shifts]'))
            SET IDENTITY_INSERT [Shifts] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'AreaId', N'Code', N'CommunicationTimeoutSeconds', N'IsActive', N'LastCommunicationAt', N'Name', N'Status', N'StopDetectionSeconds') AND [object_id] = OBJECT_ID(N'[Machines]'))
            SET IDENTITY_INSERT [Machines] ON;
        EXEC(N'INSERT INTO [Machines] ([Id], [AreaId], [Code], [CommunicationTimeoutSeconds], [IsActive], [LastCommunicationAt], [Name], [Status], [StopDetectionSeconds])
        VALUES (''20000000-0000-0000-0000-000000000001'', ''10000000-0000-0000-0000-000000000001'', N''LASER-01'', 60, CAST(1 AS bit), NULL, N''Láser'', N''Unknown'', 300),
        (''20000000-0000-0000-0000-000000000002'', ''10000000-0000-0000-0000-000000000002'', N''DOBLADORA-01'', 60, CAST(1 AS bit), NULL, N''Dobladora'', N''Unknown'', 300),
        (''20000000-0000-0000-0000-000000000003'', ''10000000-0000-0000-0000-000000000003'', N''PUNZONADORA-01'', 60, CAST(1 AS bit), NULL, N''Punzonadora'', N''Unknown'', 300)');
        IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'AreaId', N'Code', N'CommunicationTimeoutSeconds', N'IsActive', N'LastCommunicationAt', N'Name', N'Status', N'StopDetectionSeconds') AND [object_id] = OBJECT_ID(N'[Machines]'))
            SET IDENTITY_INSERT [Machines] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_MachineAssignments_ProductionOrderId] ON [MachineAssignments] ([ProductionOrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Machines_AreaId] ON [Machines] ([AreaId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Machines_Code] ON [Machines] ([Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ProductionOrderOperations_AreaId] ON [ProductionOrderOperations] ([AreaId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ProductionOrderOperations_ProductionOrderId] ON [ProductionOrderOperations] ([ProductionOrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductionOrders_ErpOrderNumber] ON [ProductionOrders] ([ErpOrderNumber]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713220656_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260713220656_InitialCreate', N'8.0.18');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [Machines] DROP CONSTRAINT [FK_Machines_Areas_AreaId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrderOperations] DROP CONSTRAINT [FK_ProductionOrderOperations_Areas_AreaId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    EXEC sp_rename N'[ProductionOrderOperations].[AreaId]', N'MachineId', N'COLUMN';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    EXEC sp_rename N'[ProductionOrderOperations].[IX_ProductionOrderOperations_AreaId]', N'IX_ProductionOrderOperations_MachineId', N'INDEX';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    EXEC sp_rename N'[Machines].[AreaId]', N'StationId', N'COLUMN';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    EXEC sp_rename N'[Machines].[IX_Machines_AreaId]', N'IX_Machines_StationId', N'INDEX';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [Shifts] ADD [IsExtraordinary] bit NOT NULL DEFAULT CAST(0 AS bit);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ReworkEvents] ADD [ProductionOrderOperationId] uniqueidentifier NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ReworkEvents] ADD [RecoveredQuantity] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ReworkEvents] ADD [ScrapQuantity] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrders] ADD [FinalGoodQuantity] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrders] ADD [HasAuthorizedRelease] bit NOT NULL DEFAULT CAST(0 AS bit);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrders] ADD [PartRouteId] uniqueidentifier NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrders] ADD [TraceabilityMode] nvarchar(30) NOT NULL DEFAULT N'';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    DECLARE @var0 sysname;
    SELECT @var0 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ProductionOrderOperations]') AND [c].[name] = N'PlannedQuantity');
    IF @var0 IS NOT NULL EXEC(N'ALTER TABLE [ProductionOrderOperations] DROP CONSTRAINT [' + @var0 + '];');
    EXEC(N'UPDATE [ProductionOrderOperations] SET [PlannedQuantity] = 0 WHERE [PlannedQuantity] IS NULL');
    ALTER TABLE [ProductionOrderOperations] ALTER COLUMN [PlannedQuantity] int NOT NULL;
    ALTER TABLE [ProductionOrderOperations] ADD DEFAULT 0 FOR [PlannedQuantity];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrderOperations] ADD [CompletedAt] datetimeoffset NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrderOperations] ADD [InputQuantity] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrderOperations] ADD [OperationGoodQuantity] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrderOperations] ADD [ReworkCycles] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrderOperations] ADD [ReworkInputQuantity] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrderOperations] ADD [ReworkRecoveredQuantity] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrderOperations] ADD [ReworkScrapQuantity] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrderOperations] ADD [RouteStepId] uniqueidentifier NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrderOperations] ADD [ScrapQuantity] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrderOperations] ADD [StartedAt] datetimeoffset NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrderOperations] ADD [StationId] uniqueidentifier NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrderOperations] ADD [Status] nvarchar(30) NOT NULL DEFAULT N'';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrderOperations] ADD [TransferredQuantity] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionEvents] ADD [ShiftClassification] nvarchar(30) NOT NULL DEFAULT N'';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [MachineAssignments] ADD [ProductionOrderOperationId] uniqueidentifier NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    DECLARE @var1 sysname;
    SELECT @var1 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ProductionOrders]') AND [c].[name] = N'TotalProducedQuantity');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [ProductionOrders] DROP CONSTRAINT [' + @var1 + '];');
    ALTER TABLE [ProductionOrders] DROP COLUMN [TotalProducedQuantity];
    EXEC(N'ALTER TABLE [ProductionOrders] ADD [TotalProducedQuantity] AS [FinalGoodQuantity] + [ScrapQuantity] PERSISTED');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE TABLE [PartRoutes] (
        [Id] uniqueidentifier NOT NULL,
        [PartNumber] nvarchar(450) NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Version] int NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_PartRoutes] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE TABLE [PieceUnits] (
        [Id] uniqueidentifier NOT NULL,
        [ProductionOrderId] uniqueidentifier NOT NULL,
        [LotId] uniqueidentifier NULL,
        [SerialNumber] nvarchar(450) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_PieceUnits] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE TABLE [ProductionLots] (
        [Id] uniqueidentifier NOT NULL,
        [ProductionOrderId] uniqueidentifier NOT NULL,
        [LotNumber] nvarchar(450) NOT NULL,
        [InitialQuantity] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_ProductionLots] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE TABLE [Stations] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(450) NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [AreaId] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Stations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Stations_Areas_AreaId] FOREIGN KEY ([AreaId]) REFERENCES [Areas] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE TABLE [StationSkipReasons] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(450) NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [RequiresAuthorization] bit NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_StationSkipReasons] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE TABLE [TraceabilityEvents] (
        [Id] uniqueidentifier NOT NULL,
        [ProductionOrderId] uniqueidentifier NOT NULL,
        [LotId] uniqueidentifier NULL,
        [PieceUnitId] uniqueidentifier NULL,
        [ProductionOrderOperationId] uniqueidentifier NOT NULL,
        [StationId] uniqueidentifier NOT NULL,
        [MachineId] uniqueidentifier NULL,
        [OperatorId] uniqueidentifier NULL,
        [EventType] nvarchar(40) NOT NULL,
        [Quantity] int NOT NULL,
        [FromStationId] uniqueidentifier NULL,
        [ToStationId] uniqueidentifier NULL,
        [Reason] nvarchar(max) NULL,
        [AuthorizedByUserId] uniqueidentifier NULL,
        [ShiftId] uniqueidentifier NULL,
        [ShiftClassification] nvarchar(30) NOT NULL,
        [OccurredAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_TraceabilityEvents] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE TABLE [OperationTransfers] (
        [Id] uniqueidentifier NOT NULL,
        [SourceOperationId] uniqueidentifier NOT NULL,
        [DestinationOperationId] uniqueidentifier NOT NULL,
        [Quantity] int NOT NULL,
        [TransferType] nvarchar(30) NOT NULL,
        [IsAutomatic] bit NOT NULL,
        [LotId] uniqueidentifier NULL,
        [AuthorizedByUserId] uniqueidentifier NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_OperationTransfers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OperationTransfers_ProductionLots_LotId] FOREIGN KEY ([LotId]) REFERENCES [ProductionLots] ([Id]),
        CONSTRAINT [FK_OperationTransfers_ProductionOrderOperations_DestinationOperationId] FOREIGN KEY ([DestinationOperationId]) REFERENCES [ProductionOrderOperations] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OperationTransfers_ProductionOrderOperations_SourceOperationId] FOREIGN KEY ([SourceOperationId]) REFERENCES [ProductionOrderOperations] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE TABLE [PartRouteSteps] (
        [Id] uniqueidentifier NOT NULL,
        [PartRouteId] uniqueidentifier NOT NULL,
        [Sequence] int NOT NULL,
        [StationId] uniqueidentifier NOT NULL,
        [IsRequired] bit NOT NULL,
        [AllowsSkip] bit NOT NULL,
        [AllowsRework] bit NOT NULL,
        [StandardCycleTimeSeconds] int NOT NULL,
        [TransferBatchSize] int NULL,
        [IsFinalOperation] bit NOT NULL,
        CONSTRAINT [PK_PartRouteSteps] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PartRouteSteps_PartRoutes_PartRouteId] FOREIGN KEY ([PartRouteId]) REFERENCES [PartRoutes] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_PartRouteSteps_Stations_StationId] FOREIGN KEY ([StationId]) REFERENCES [Stations] ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE TABLE [StationSkipEvents] (
        [Id] uniqueidentifier NOT NULL,
        [ProductionOrderId] uniqueidentifier NOT NULL,
        [SourceOperationId] uniqueidentifier NOT NULL,
        [SkippedStationId] uniqueidentifier NOT NULL,
        [DestinationOperationId] uniqueidentifier NOT NULL,
        [Quantity] int NOT NULL,
        [StationSkipReasonId] uniqueidentifier NOT NULL,
        [Comments] nvarchar(max) NULL,
        [RequiresAuthorization] bit NOT NULL,
        [AuthorizedByUserId] uniqueidentifier NULL,
        [OccurredAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_StationSkipEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StationSkipEvents_StationSkipReasons_StationSkipReasonId] FOREIGN KEY ([StationSkipReasonId]) REFERENCES [StationSkipReasons] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE TABLE [RouteStepTransitions] (
        [Id] uniqueidentifier NOT NULL,
        [FromRouteStepId] uniqueidentifier NOT NULL,
        [ToRouteStepId] uniqueidentifier NOT NULL,
        [IsAutomatic] bit NOT NULL,
        [RequiresAuthorization] bit NOT NULL,
        [Priority] int NOT NULL,
        [IsEnabled] bit NOT NULL,
        CONSTRAINT [PK_RouteStepTransitions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RouteStepTransitions_PartRouteSteps_FromRouteStepId] FOREIGN KEY ([FromRouteStepId]) REFERENCES [PartRouteSteps] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RouteStepTransitions_PartRouteSteps_ToRouteStepId] FOREIGN KEY ([ToRouteStepId]) REFERENCES [PartRouteSteps] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    EXEC(N'UPDATE [Machines] SET [StationId] = ''11000000-0000-0000-0000-000000000001''
    WHERE [Id] = ''20000000-0000-0000-0000-000000000001'';
    SELECT @@ROWCOUNT');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    EXEC(N'UPDATE [Machines] SET [StationId] = ''11000000-0000-0000-0000-000000000002''
    WHERE [Id] = ''20000000-0000-0000-0000-000000000002'';
    SELECT @@ROWCOUNT');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    EXEC(N'UPDATE [Machines] SET [StationId] = ''11000000-0000-0000-0000-000000000003''
    WHERE [Id] = ''20000000-0000-0000-0000-000000000003'';
    SELECT @@ROWCOUNT');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    EXEC(N'UPDATE [Shifts] SET [IsExtraordinary] = CAST(0 AS bit)
    WHERE [Id] = ''30000000-0000-0000-0000-000000000001'';
    SELECT @@ROWCOUNT');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    EXEC(N'UPDATE [Shifts] SET [IsExtraordinary] = CAST(0 AS bit)
    WHERE [Id] = ''30000000-0000-0000-0000-000000000002'';
    SELECT @@ROWCOUNT');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'IsActive', N'Name', N'RequiresAuthorization') AND [object_id] = OBJECT_ID(N'[StationSkipReasons]'))
        SET IDENTITY_INSERT [StationSkipReasons] ON;
    EXEC(N'INSERT INTO [StationSkipReasons] ([Id], [Code], [IsActive], [Name], [RequiresAuthorization])
    VALUES (''51000000-0000-0000-0000-000000000001'', N''ING-AUTH'', CAST(1 AS bit), N''Autorización de ingeniería'', CAST(1 AS bit))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'IsActive', N'Name', N'RequiresAuthorization') AND [object_id] = OBJECT_ID(N'[StationSkipReasons]'))
        SET IDENTITY_INSERT [StationSkipReasons] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'AreaId', N'Code', N'IsActive', N'Name') AND [object_id] = OBJECT_ID(N'[Stations]'))
        SET IDENTITY_INSERT [Stations] ON;
    EXEC(N'INSERT INTO [Stations] ([Id], [AreaId], [Code], [IsActive], [Name])
    VALUES (''11000000-0000-0000-0000-000000000001'', ''10000000-0000-0000-0000-000000000001'', N''LASER'', CAST(1 AS bit), N''Láser''),
    (''11000000-0000-0000-0000-000000000002'', ''10000000-0000-0000-0000-000000000002'', N''DOBLADO'', CAST(1 AS bit), N''Dobladora''),
    (''11000000-0000-0000-0000-000000000003'', ''10000000-0000-0000-0000-000000000003'', N''PUNZONADO'', CAST(1 AS bit), N''Punzonadora'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'AreaId', N'Code', N'IsActive', N'Name') AND [object_id] = OBJECT_ID(N'[Stations]'))
        SET IDENTITY_INSERT [Stations] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN

    INSERT INTO [Stations] ([Id], [AreaId], [Code], [Name], [IsActive])
    SELECT NEWID(), a.[Id], 'DEFAULT', a.[Name], 1
    FROM [Areas] a
    WHERE NOT EXISTS (SELECT 1 FROM [Stations] s WHERE s.[AreaId] = a.[Id]);

    UPDATE m SET m.[StationId] = s.[Id]
    FROM [Machines] m
    INNER JOIN [Stations] s ON s.[AreaId] = m.[StationId]
    WHERE NOT EXISTS (SELECT 1 FROM [Stations] currentStation WHERE currentStation.[Id] = m.[StationId]);

    UPDATE o SET o.[StationId] = s.[Id], o.[MachineId] = NULL
    FROM [ProductionOrderOperations] o
    INNER JOIN [Stations] s ON s.[AreaId] = o.[MachineId]
    WHERE o.[MachineId] IS NOT NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_PartRouteId] ON [ProductionOrders] ([PartRouteId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE INDEX [IX_ProductionOrderOperations_RouteStepId] ON [ProductionOrderOperations] ([RouteStepId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE INDEX [IX_ProductionOrderOperations_StationId] ON [ProductionOrderOperations] ([StationId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE INDEX [IX_MachineAssignments_ProductionOrderOperationId] ON [MachineAssignments] ([ProductionOrderOperationId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE INDEX [IX_OperationTransfers_DestinationOperationId] ON [OperationTransfers] ([DestinationOperationId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE INDEX [IX_OperationTransfers_LotId] ON [OperationTransfers] ([LotId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE INDEX [IX_OperationTransfers_SourceOperationId] ON [OperationTransfers] ([SourceOperationId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PartRoutes_PartNumber_Version] ON [PartRoutes] ([PartNumber], [Version]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PartRouteSteps_PartRouteId_Sequence] ON [PartRouteSteps] ([PartRouteId], [Sequence]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE INDEX [IX_PartRouteSteps_StationId] ON [PartRouteSteps] ([StationId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PieceUnits_SerialNumber] ON [PieceUnits] ([SerialNumber]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductionLots_ProductionOrderId_LotNumber] ON [ProductionLots] ([ProductionOrderId], [LotNumber]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE INDEX [IX_RouteStepTransitions_FromRouteStepId] ON [RouteStepTransitions] ([FromRouteStepId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE INDEX [IX_RouteStepTransitions_ToRouteStepId] ON [RouteStepTransitions] ([ToRouteStepId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Stations_AreaId_Code] ON [Stations] ([AreaId], [Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE INDEX [IX_StationSkipEvents_StationSkipReasonId] ON [StationSkipEvents] ([StationSkipReasonId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE UNIQUE INDEX [IX_StationSkipReasons_Code] ON [StationSkipReasons] ([Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE INDEX [IX_TraceabilityEvents_LotId_OccurredAt] ON [TraceabilityEvents] ([LotId], [OccurredAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE INDEX [IX_TraceabilityEvents_PieceUnitId_OccurredAt] ON [TraceabilityEvents] ([PieceUnitId], [OccurredAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    CREATE INDEX [IX_TraceabilityEvents_ProductionOrderId_OccurredAt] ON [TraceabilityEvents] ([ProductionOrderId], [OccurredAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [MachineAssignments] ADD CONSTRAINT [FK_MachineAssignments_ProductionOrderOperations_ProductionOrderOperationId] FOREIGN KEY ([ProductionOrderOperationId]) REFERENCES [ProductionOrderOperations] ([Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [Machines] ADD CONSTRAINT [FK_Machines_Stations_StationId] FOREIGN KEY ([StationId]) REFERENCES [Stations] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrderOperations] ADD CONSTRAINT [FK_ProductionOrderOperations_Machines_MachineId] FOREIGN KEY ([MachineId]) REFERENCES [Machines] ([Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrderOperations] ADD CONSTRAINT [FK_ProductionOrderOperations_PartRouteSteps_RouteStepId] FOREIGN KEY ([RouteStepId]) REFERENCES [PartRouteSteps] ([Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrderOperations] ADD CONSTRAINT [FK_ProductionOrderOperations_Stations_StationId] FOREIGN KEY ([StationId]) REFERENCES [Stations] ([Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    ALTER TABLE [ProductionOrders] ADD CONSTRAINT [FK_ProductionOrders_PartRoutes_PartRouteId] FOREIGN KEY ([PartRouteId]) REFERENCES [PartRoutes] ([Id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713223905_FlexibleRoutesTraceability'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260713223905_FlexibleRoutesTraceability', N'8.0.18');
END;
GO

COMMIT;
GO

