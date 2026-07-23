using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Procemmex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SystemConfigurationPersistence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PartRouteSteps_Stations_StationId",
                table: "PartRouteSteps");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionOrderOperations_PartRouteSteps_RouteStepId",
                table: "ProductionOrderOperations");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionOrderOperations_Stations_StationId",
                table: "ProductionOrderOperations");

            migrationBuilder.CreateTable(
                name: "AlertRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ThresholdPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    MachineId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlertRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AlertRules_Machines_MachineId",
                        column: x => x.MachineId,
                        principalTable: "Machines",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AlertRules_Code",
                table: "AlertRules",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AlertRules_MachineId",
                table: "AlertRules",
                column: "MachineId");

            migrationBuilder.AddForeignKey(
                name: "FK_PartRouteSteps_Stations_StationId",
                table: "PartRouteSteps",
                column: "StationId",
                principalTable: "Stations",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionOrderOperations_PartRouteSteps_RouteStepId",
                table: "ProductionOrderOperations",
                column: "RouteStepId",
                principalTable: "PartRouteSteps",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionOrderOperations_Stations_StationId",
                table: "ProductionOrderOperations",
                column: "StationId",
                principalTable: "Stations",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PartRouteSteps_Stations_StationId",
                table: "PartRouteSteps");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionOrderOperations_PartRouteSteps_RouteStepId",
                table: "ProductionOrderOperations");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionOrderOperations_Stations_StationId",
                table: "ProductionOrderOperations");

            migrationBuilder.DropTable(
                name: "AlertRules");

            migrationBuilder.AddForeignKey(
                name: "FK_PartRouteSteps_Stations_StationId",
                table: "PartRouteSteps",
                column: "StationId",
                principalTable: "Stations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionOrderOperations_PartRouteSteps_RouteStepId",
                table: "ProductionOrderOperations",
                column: "RouteStepId",
                principalTable: "PartRouteSteps",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionOrderOperations_Stations_StationId",
                table: "ProductionOrderOperations",
                column: "StationId",
                principalTable: "Stations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
