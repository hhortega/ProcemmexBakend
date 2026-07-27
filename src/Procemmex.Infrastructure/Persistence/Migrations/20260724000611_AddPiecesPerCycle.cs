using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Procemmex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPiecesPerCycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PiecesPerCycle",
                table: "ProductionOrderOperations",
                type: "int",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PiecesPerCycle",
                table: "ProductionOrderOperations");
        }
    }
}
