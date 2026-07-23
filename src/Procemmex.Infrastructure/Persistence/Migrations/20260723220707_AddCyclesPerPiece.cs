using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Procemmex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCyclesPerPiece : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PendingOpcCycles",
                table: "ProductionOrderOperations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CyclesPerPiece",
                table: "PartRouteSteps",
                type: "int",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PendingOpcCycles",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "CyclesPerPiece",
                table: "PartRouteSteps");
        }
    }
}
