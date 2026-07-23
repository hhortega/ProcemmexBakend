using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Procemmex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FlexibleRoutesTraceability : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Machines_Areas_AreaId",
                table: "Machines");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionOrderOperations_Areas_AreaId",
                table: "ProductionOrderOperations");

            migrationBuilder.RenameColumn(
                name: "AreaId",
                table: "ProductionOrderOperations",
                newName: "MachineId");

            migrationBuilder.RenameIndex(
                name: "IX_ProductionOrderOperations_AreaId",
                table: "ProductionOrderOperations",
                newName: "IX_ProductionOrderOperations_MachineId");

            migrationBuilder.RenameColumn(
                name: "AreaId",
                table: "Machines",
                newName: "StationId");

            migrationBuilder.RenameIndex(
                name: "IX_Machines_AreaId",
                table: "Machines",
                newName: "IX_Machines_StationId");

            migrationBuilder.AddColumn<bool>(
                name: "IsExtraordinary",
                table: "Shifts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "ProductionOrderOperationId",
                table: "ReworkEvents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RecoveredQuantity",
                table: "ReworkEvents",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ScrapQuantity",
                table: "ReworkEvents",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "FinalGoodQuantity",
                table: "ProductionOrders",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "HasAuthorizedRelease",
                table: "ProductionOrders",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "PartRouteId",
                table: "ProductionOrders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TraceabilityMode",
                table: "ProductionOrders",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<int>(
                name: "PlannedQuantity",
                table: "ProductionOrderOperations",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CompletedAt",
                table: "ProductionOrderOperations",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "InputQuantity",
                table: "ProductionOrderOperations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "OperationGoodQuantity",
                table: "ProductionOrderOperations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ReworkCycles",
                table: "ProductionOrderOperations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ReworkInputQuantity",
                table: "ProductionOrderOperations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ReworkRecoveredQuantity",
                table: "ProductionOrderOperations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ReworkScrapQuantity",
                table: "ProductionOrderOperations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "RouteStepId",
                table: "ProductionOrderOperations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ScrapQuantity",
                table: "ProductionOrderOperations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "StartedAt",
                table: "ProductionOrderOperations",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "StationId",
                table: "ProductionOrderOperations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "ProductionOrderOperations",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "TransferredQuantity",
                table: "ProductionOrderOperations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ShiftClassification",
                table: "ProductionEvents",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "ProductionOrderOperationId",
                table: "MachineAssignments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "TotalProducedQuantity",
                table: "ProductionOrders",
                type: "int",
                nullable: false,
                computedColumnSql: "[FinalGoodQuantity] + [ScrapQuantity]",
                stored: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldComputedColumnSql: "[GoodQuantity] + [ScrapQuantity] + [ReworkQuantity]",
                oldStored: true);

            migrationBuilder.CreateTable(
                name: "PartRoutes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PartNumber = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PartRoutes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PieceUnits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LotId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SerialNumber = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PieceUnits", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductionLots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LotNumber = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    InitialQuantity = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionLots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Stations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AreaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Stations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Stations_Areas_AreaId",
                        column: x => x.AreaId,
                        principalTable: "Areas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StationSkipReasons",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RequiresAuthorization = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StationSkipReasons", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TraceabilityEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LotId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PieceUnitId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProductionOrderOperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MachineId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OperatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EventType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    FromStationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ToStationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AuthorizedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ShiftId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ShiftClassification = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TraceabilityEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OperationTransfers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceOperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DestinationOperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    TransferType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsAutomatic = table.Column<bool>(type: "bit", nullable: false),
                    LotId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AuthorizedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperationTransfers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OperationTransfers_ProductionLots_LotId",
                        column: x => x.LotId,
                        principalTable: "ProductionLots",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OperationTransfers_ProductionOrderOperations_DestinationOperationId",
                        column: x => x.DestinationOperationId,
                        principalTable: "ProductionOrderOperations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperationTransfers_ProductionOrderOperations_SourceOperationId",
                        column: x => x.SourceOperationId,
                        principalTable: "ProductionOrderOperations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PartRouteSteps",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PartRouteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    StationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    AllowsSkip = table.Column<bool>(type: "bit", nullable: false),
                    AllowsRework = table.Column<bool>(type: "bit", nullable: false),
                    StandardCycleTimeSeconds = table.Column<int>(type: "int", nullable: false),
                    TransferBatchSize = table.Column<int>(type: "int", nullable: true),
                    IsFinalOperation = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PartRouteSteps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PartRouteSteps_PartRoutes_PartRouteId",
                        column: x => x.PartRouteId,
                        principalTable: "PartRoutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PartRouteSteps_Stations_StationId",
                        column: x => x.StationId,
                        principalTable: "Stations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "StationSkipEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceOperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SkippedStationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DestinationOperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    StationSkipReasonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Comments = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RequiresAuthorization = table.Column<bool>(type: "bit", nullable: false),
                    AuthorizedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StationSkipEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StationSkipEvents_StationSkipReasons_StationSkipReasonId",
                        column: x => x.StationSkipReasonId,
                        principalTable: "StationSkipReasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RouteStepTransitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromRouteStepId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ToRouteStepId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsAutomatic = table.Column<bool>(type: "bit", nullable: false),
                    RequiresAuthorization = table.Column<bool>(type: "bit", nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RouteStepTransitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RouteStepTransitions_PartRouteSteps_FromRouteStepId",
                        column: x => x.FromRouteStepId,
                        principalTable: "PartRouteSteps",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RouteStepTransitions_PartRouteSteps_ToRouteStepId",
                        column: x => x.ToRouteStepId,
                        principalTable: "PartRouteSteps",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "Machines",
                keyColumn: "Id",
                keyValue: new Guid("20000000-0000-0000-0000-000000000001"),
                column: "StationId",
                value: new Guid("11000000-0000-0000-0000-000000000001"));

            migrationBuilder.UpdateData(
                table: "Machines",
                keyColumn: "Id",
                keyValue: new Guid("20000000-0000-0000-0000-000000000002"),
                column: "StationId",
                value: new Guid("11000000-0000-0000-0000-000000000002"));

            migrationBuilder.UpdateData(
                table: "Machines",
                keyColumn: "Id",
                keyValue: new Guid("20000000-0000-0000-0000-000000000003"),
                column: "StationId",
                value: new Guid("11000000-0000-0000-0000-000000000003"));

            migrationBuilder.UpdateData(
                table: "Shifts",
                keyColumn: "Id",
                keyValue: new Guid("30000000-0000-0000-0000-000000000001"),
                column: "IsExtraordinary",
                value: false);

            migrationBuilder.UpdateData(
                table: "Shifts",
                keyColumn: "Id",
                keyValue: new Guid("30000000-0000-0000-0000-000000000002"),
                column: "IsExtraordinary",
                value: false);

            migrationBuilder.InsertData(
                table: "StationSkipReasons",
                columns: new[] { "Id", "Code", "IsActive", "Name", "RequiresAuthorization" },
                values: new object[] { new Guid("51000000-0000-0000-0000-000000000001"), "ING-AUTH", true, "Autorización de ingeniería", true });

            migrationBuilder.InsertData(
                table: "Stations",
                columns: new[] { "Id", "AreaId", "Code", "IsActive", "Name" },
                values: new object[,]
                {
                    { new Guid("11000000-0000-0000-0000-000000000001"), new Guid("10000000-0000-0000-0000-000000000001"), "LASER", true, "Láser" },
                    { new Guid("11000000-0000-0000-0000-000000000002"), new Guid("10000000-0000-0000-0000-000000000002"), "DOBLADO", true, "Dobladora" },
                    { new Guid("11000000-0000-0000-0000-000000000003"), new Guid("10000000-0000-0000-0000-000000000003"), "PUNZONADO", true, "Punzonadora" }
                });

            // Preserve user-created areas and machines: each pre-existing area receives a
            // default station and legacy AreaId values (renamed to StationId above) are remapped.
            migrationBuilder.Sql(@"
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
WHERE o.[MachineId] IS NOT NULL;");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_PartRouteId",
                table: "ProductionOrders",
                column: "PartRouteId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrderOperations_RouteStepId",
                table: "ProductionOrderOperations",
                column: "RouteStepId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrderOperations_StationId",
                table: "ProductionOrderOperations",
                column: "StationId");

            migrationBuilder.CreateIndex(
                name: "IX_MachineAssignments_ProductionOrderOperationId",
                table: "MachineAssignments",
                column: "ProductionOrderOperationId");

            migrationBuilder.CreateIndex(
                name: "IX_OperationTransfers_DestinationOperationId",
                table: "OperationTransfers",
                column: "DestinationOperationId");

            migrationBuilder.CreateIndex(
                name: "IX_OperationTransfers_LotId",
                table: "OperationTransfers",
                column: "LotId");

            migrationBuilder.CreateIndex(
                name: "IX_OperationTransfers_SourceOperationId",
                table: "OperationTransfers",
                column: "SourceOperationId");

            migrationBuilder.CreateIndex(
                name: "IX_PartRoutes_PartNumber_Version",
                table: "PartRoutes",
                columns: new[] { "PartNumber", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PartRouteSteps_PartRouteId_Sequence",
                table: "PartRouteSteps",
                columns: new[] { "PartRouteId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PartRouteSteps_StationId",
                table: "PartRouteSteps",
                column: "StationId");

            migrationBuilder.CreateIndex(
                name: "IX_PieceUnits_SerialNumber",
                table: "PieceUnits",
                column: "SerialNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionLots_ProductionOrderId_LotNumber",
                table: "ProductionLots",
                columns: new[] { "ProductionOrderId", "LotNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RouteStepTransitions_FromRouteStepId",
                table: "RouteStepTransitions",
                column: "FromRouteStepId");

            migrationBuilder.CreateIndex(
                name: "IX_RouteStepTransitions_ToRouteStepId",
                table: "RouteStepTransitions",
                column: "ToRouteStepId");

            migrationBuilder.CreateIndex(
                name: "IX_Stations_AreaId_Code",
                table: "Stations",
                columns: new[] { "AreaId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StationSkipEvents_StationSkipReasonId",
                table: "StationSkipEvents",
                column: "StationSkipReasonId");

            migrationBuilder.CreateIndex(
                name: "IX_StationSkipReasons_Code",
                table: "StationSkipReasons",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TraceabilityEvents_LotId_OccurredAt",
                table: "TraceabilityEvents",
                columns: new[] { "LotId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_TraceabilityEvents_PieceUnitId_OccurredAt",
                table: "TraceabilityEvents",
                columns: new[] { "PieceUnitId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_TraceabilityEvents_ProductionOrderId_OccurredAt",
                table: "TraceabilityEvents",
                columns: new[] { "ProductionOrderId", "OccurredAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_MachineAssignments_ProductionOrderOperations_ProductionOrderOperationId",
                table: "MachineAssignments",
                column: "ProductionOrderOperationId",
                principalTable: "ProductionOrderOperations",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Machines_Stations_StationId",
                table: "Machines",
                column: "StationId",
                principalTable: "Stations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionOrderOperations_Machines_MachineId",
                table: "ProductionOrderOperations",
                column: "MachineId",
                principalTable: "Machines",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionOrderOperations_PartRouteSteps_RouteStepId",
                table: "ProductionOrderOperations",
                column: "RouteStepId",
                principalTable: "PartRouteSteps",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionOrderOperations_Stations_StationId",
                table: "ProductionOrderOperations",
                column: "StationId",
                principalTable: "Stations",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionOrders_PartRoutes_PartRouteId",
                table: "ProductionOrders",
                column: "PartRouteId",
                principalTable: "PartRoutes",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MachineAssignments_ProductionOrderOperations_ProductionOrderOperationId",
                table: "MachineAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_Machines_Stations_StationId",
                table: "Machines");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionOrderOperations_Machines_MachineId",
                table: "ProductionOrderOperations");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionOrderOperations_PartRouteSteps_RouteStepId",
                table: "ProductionOrderOperations");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionOrderOperations_Stations_StationId",
                table: "ProductionOrderOperations");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionOrders_PartRoutes_PartRouteId",
                table: "ProductionOrders");

            migrationBuilder.DropTable(
                name: "OperationTransfers");

            migrationBuilder.DropTable(
                name: "PieceUnits");

            migrationBuilder.DropTable(
                name: "RouteStepTransitions");

            migrationBuilder.DropTable(
                name: "StationSkipEvents");

            migrationBuilder.DropTable(
                name: "TraceabilityEvents");

            migrationBuilder.DropTable(
                name: "ProductionLots");

            migrationBuilder.DropTable(
                name: "PartRouteSteps");

            migrationBuilder.DropTable(
                name: "StationSkipReasons");

            migrationBuilder.DropTable(
                name: "PartRoutes");

            migrationBuilder.DropTable(
                name: "Stations");

            migrationBuilder.DropIndex(
                name: "IX_ProductionOrders_PartRouteId",
                table: "ProductionOrders");

            migrationBuilder.DropIndex(
                name: "IX_ProductionOrderOperations_RouteStepId",
                table: "ProductionOrderOperations");

            migrationBuilder.DropIndex(
                name: "IX_ProductionOrderOperations_StationId",
                table: "ProductionOrderOperations");

            migrationBuilder.DropIndex(
                name: "IX_MachineAssignments_ProductionOrderOperationId",
                table: "MachineAssignments");

            migrationBuilder.DropColumn(
                name: "IsExtraordinary",
                table: "Shifts");

            migrationBuilder.DropColumn(
                name: "ProductionOrderOperationId",
                table: "ReworkEvents");

            migrationBuilder.DropColumn(
                name: "RecoveredQuantity",
                table: "ReworkEvents");

            migrationBuilder.DropColumn(
                name: "ScrapQuantity",
                table: "ReworkEvents");

            migrationBuilder.DropColumn(
                name: "FinalGoodQuantity",
                table: "ProductionOrders");

            migrationBuilder.DropColumn(
                name: "HasAuthorizedRelease",
                table: "ProductionOrders");

            migrationBuilder.DropColumn(
                name: "PartRouteId",
                table: "ProductionOrders");

            migrationBuilder.DropColumn(
                name: "TraceabilityMode",
                table: "ProductionOrders");

            migrationBuilder.DropColumn(
                name: "CompletedAt",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "InputQuantity",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "OperationGoodQuantity",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "ReworkCycles",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "ReworkInputQuantity",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "ReworkRecoveredQuantity",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "ReworkScrapQuantity",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "RouteStepId",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "ScrapQuantity",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "StartedAt",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "StationId",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "TransferredQuantity",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "ShiftClassification",
                table: "ProductionEvents");

            migrationBuilder.DropColumn(
                name: "ProductionOrderOperationId",
                table: "MachineAssignments");

            migrationBuilder.RenameColumn(
                name: "MachineId",
                table: "ProductionOrderOperations",
                newName: "AreaId");

            migrationBuilder.RenameIndex(
                name: "IX_ProductionOrderOperations_MachineId",
                table: "ProductionOrderOperations",
                newName: "IX_ProductionOrderOperations_AreaId");

            migrationBuilder.RenameColumn(
                name: "StationId",
                table: "Machines",
                newName: "AreaId");

            migrationBuilder.RenameIndex(
                name: "IX_Machines_StationId",
                table: "Machines",
                newName: "IX_Machines_AreaId");

            migrationBuilder.AlterColumn<int>(
                name: "PlannedQuantity",
                table: "ProductionOrderOperations",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "TotalProducedQuantity",
                table: "ProductionOrders",
                type: "int",
                nullable: false,
                computedColumnSql: "[GoodQuantity] + [ScrapQuantity] + [ReworkQuantity]",
                stored: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldComputedColumnSql: "[FinalGoodQuantity] + [ScrapQuantity]",
                oldStored: true);

            migrationBuilder.UpdateData(
                table: "Machines",
                keyColumn: "Id",
                keyValue: new Guid("20000000-0000-0000-0000-000000000001"),
                column: "AreaId",
                value: new Guid("10000000-0000-0000-0000-000000000001"));

            migrationBuilder.UpdateData(
                table: "Machines",
                keyColumn: "Id",
                keyValue: new Guid("20000000-0000-0000-0000-000000000002"),
                column: "AreaId",
                value: new Guid("10000000-0000-0000-0000-000000000002"));

            migrationBuilder.UpdateData(
                table: "Machines",
                keyColumn: "Id",
                keyValue: new Guid("20000000-0000-0000-0000-000000000003"),
                column: "AreaId",
                value: new Guid("10000000-0000-0000-0000-000000000003"));

            migrationBuilder.AddForeignKey(
                name: "FK_Machines_Areas_AreaId",
                table: "Machines",
                column: "AreaId",
                principalTable: "Areas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionOrderOperations_Areas_AreaId",
                table: "ProductionOrderOperations",
                column: "AreaId",
                principalTable: "Areas",
                principalColumn: "Id");
        }
    }
}
