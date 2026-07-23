using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Procemmex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeIndividualTraceabilityToQuantity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE [Products] SET [TraceabilityMode] = 0 WHERE [TraceabilityMode] = 2;");
            migrationBuilder.Sql("UPDATE [ProductionOrders] SET [TraceabilityMode] = 'Quantity' WHERE [TraceabilityMode] = 'IndividualPiece';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Data migration is intentionally irreversible: the original per-row intent cannot be reconstructed safely.
        }
    }
}
