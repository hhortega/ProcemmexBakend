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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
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
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
)
BEGIN
    CREATE INDEX [IX_MachineAssignments_ProductionOrderId] ON [MachineAssignments] ([ProductionOrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
)
BEGIN
    CREATE INDEX [IX_Machines_AreaId] ON [Machines] ([AreaId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Machines_Code] ON [Machines] ([Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
)
BEGIN
    CREATE INDEX [IX_ProductionOrderOperations_AreaId] ON [ProductionOrderOperations] ([AreaId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
)
BEGIN
    CREATE INDEX [IX_ProductionOrderOperations_ProductionOrderId] ON [ProductionOrderOperations] ([ProductionOrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductionOrders_ErpOrderNumber] ON [ProductionOrders] ([ErpOrderNumber]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713225045_InitialLegacy'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260713225045_InitialLegacy', N'8.0.18');
END;
GO

COMMIT;
GO

