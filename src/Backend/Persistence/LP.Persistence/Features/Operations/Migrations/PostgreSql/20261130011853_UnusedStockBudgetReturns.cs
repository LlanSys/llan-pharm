using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Operations.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class UnusedStockBudgetReturns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BudgetReturnId",
                schema: "operations",
                table: "StockAuthorityWindow",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StockBudgetReturn",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WindowId = table.Column<Guid>(type: "uuid", nullable: false),
                    DeviceId = table.Column<Guid>(type: "uuid", nullable: false),
                    InstallationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ManifestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    AllocationCount = table.Column<int>(type: "integer", nullable: false),
                    Canonical = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    KeyId = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Payload = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Signature = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockBudgetReturn", x => x.Id);
                    table.UniqueConstraint("AK_StockBudgetReturn_TenantId_WindowId_Id", x => new { x.TenantId, x.WindowId, x.Id });
                    table.CheckConstraint("CK_StockBudgetReturn_Quantity", "\"AllocationCount\" BETWEEN 1 AND 5000 AND \"ManifestHash\" ~ '^[0-9A-F]{64}$'");
                    table.ForeignKey(
                        name: "FK_StockBudgetReturn_StockAuthorityWindow_TenantId_WindowId",
                        columns: x => new { x.TenantId, x.WindowId },
                        principalSchema: "operations",
                        principalTable: "StockAuthorityWindow",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockAuthorityWindow_TenantId_Id_BudgetReturnId",
                schema: "operations",
                table: "StockAuthorityWindow",
                columns: new[] { "TenantId", "Id", "BudgetReturnId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockAuthorityWindow_ReturnClosure",
                schema: "operations",
                table: "StockAuthorityWindow",
                sql: "\"BudgetReturnId\" IS NULL OR \"ClosedAt\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StockBudgetReturn_TenantId_DeviceId_CompletedAt",
                schema: "operations",
                table: "StockBudgetReturn",
                columns: new[] { "TenantId", "DeviceId", "CompletedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StockBudgetReturn_TenantId_WindowId",
                schema: "operations",
                table: "StockBudgetReturn",
                columns: new[] { "TenantId", "WindowId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_StockAuthorityWindow_StockBudgetReturn_TenantId_Id_BudgetRe~",
                schema: "operations",
                table: "StockAuthorityWindow",
                columns: new[] { "TenantId", "Id", "BudgetReturnId" },
                principalSchema: "operations",
                principalTable: "StockBudgetReturn",
                principalColumns: new[] { "TenantId", "WindowId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockAuthorityWindow_StockBudgetReturn_TenantId_Id_BudgetRe~",
                schema: "operations",
                table: "StockAuthorityWindow");

            migrationBuilder.DropTable(
                name: "StockBudgetReturn",
                schema: "operations");

            migrationBuilder.DropIndex(
                name: "IX_StockAuthorityWindow_TenantId_Id_BudgetReturnId",
                schema: "operations",
                table: "StockAuthorityWindow");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StockAuthorityWindow_ReturnClosure",
                schema: "operations",
                table: "StockAuthorityWindow");

            migrationBuilder.DropColumn(
                name: "BudgetReturnId",
                schema: "operations",
                table: "StockAuthorityWindow");
        }
    }
}
