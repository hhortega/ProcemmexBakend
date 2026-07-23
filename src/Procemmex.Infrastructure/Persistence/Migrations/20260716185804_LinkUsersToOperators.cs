using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Procemmex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LinkUsersToOperators : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OperatorId",
                table: "Users",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_OperatorId",
                table: "Users",
                column: "OperatorId");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Operators_OperatorId",
                table: "Users",
                column: "OperatorId",
                principalTable: "Operators",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_Operators_OperatorId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_OperatorId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "OperatorId",
                table: "Users");
        }
    }
}
