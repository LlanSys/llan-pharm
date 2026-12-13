using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Operations.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AdjustmentReasonCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReasonCode",
                schema: "operations",
                table: "StockDocument",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryEvent_TenantId_CreatedAt",
                schema: "operations",
                table: "InventoryEvent",
                columns: new[] { "TenantId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_InventoryEvent_TenantId_CreatedAt",
                schema: "operations",
                table: "InventoryEvent");

            migrationBuilder.DropColumn(
                name: "ReasonCode",
                schema: "operations",
                table: "StockDocument");
        }
    }
}
