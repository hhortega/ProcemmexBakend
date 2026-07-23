using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Procemmex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LinkScrapEventsToOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ProductionOrderOperationId",
                table: "ScrapEvents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql(@"
UPDATE se
SET ProductionOrderOperationId = (
    SELECT MIN(op.Id)
    FROM ProductionOrderOperations op
    WHERE op.ProductionOrderId = se.ProductionOrderId
      AND op.MachineId = se.MachineId)
FROM ScrapEvents se
WHERE se.ProductionOrderOperationId IS NULL
  AND 1 = (SELECT COUNT(*) FROM ProductionOrderOperations op
           WHERE op.ProductionOrderId = se.ProductionOrderId
             AND op.MachineId = se.MachineId);

;WITH ScrapTotals AS (
    SELECT ProductionOrderOperationId, SUM(Quantity) AS EventScrap
    FROM ScrapEvents
    WHERE ProductionOrderOperationId IS NOT NULL
    GROUP BY ProductionOrderOperationId)
UPDATE op
SET InputQuantity = op.InputQuantity +
        CASE WHEN totals.EventScrap > op.ScrapQuantity
               AND NOT EXISTS (SELECT 1 FROM RouteStepTransitions t
                               WHERE t.ToRouteStepId = op.RouteStepId AND t.IsEnabled = 1)
             THEN totals.EventScrap - op.ScrapQuantity ELSE 0 END,
    ScrapQuantity = CASE WHEN totals.EventScrap > op.ScrapQuantity
                         THEN totals.EventScrap ELSE op.ScrapQuantity END
FROM ProductionOrderOperations op
JOIN ScrapTotals totals ON totals.ProductionOrderOperationId = op.Id;");

            migrationBuilder.CreateIndex(
                name: "IX_ScrapEvents_ProductionOrderOperationId",
                table: "ScrapEvents",
                column: "ProductionOrderOperationId");

            migrationBuilder.AddForeignKey(
                name: "FK_ScrapEvents_ProductionOrderOperations_ProductionOrderOperationId",
                table: "ScrapEvents",
                column: "ProductionOrderOperationId",
                principalTable: "ProductionOrderOperations",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ScrapEvents_ProductionOrderOperations_ProductionOrderOperationId",
                table: "ScrapEvents");

            migrationBuilder.DropIndex(
                name: "IX_ScrapEvents_ProductionOrderOperationId",
                table: "ScrapEvents");

            migrationBuilder.DropColumn(
                name: "ProductionOrderOperationId",
                table: "ScrapEvents");
        }
    }
}
