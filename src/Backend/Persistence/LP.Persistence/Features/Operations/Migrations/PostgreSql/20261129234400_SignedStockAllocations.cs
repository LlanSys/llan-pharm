using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Operations.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class SignedStockAllocations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_Tills_TenantId_Id",
                schema: "operations",
                table: "Tills",
                columns: new[] { "TenantId", "Id" });

            migrationBuilder.CreateTable(
                name: "StockAuthorityWindow",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    LegalOwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    DeviceId = table.Column<Guid>(type: "uuid", nullable: false),
                    InstallationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Canonical = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    StartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ClosedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ClosureReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockAuthorityWindow", x => x.Id);
                    table.UniqueConstraint("AK_StockAuthorityWindow_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_StockAuthorityWindow_Lifetime", "\"ExpiresAt\" > \"StartsAt\" AND \"ExpiresAt\" <= \"StartsAt\" + INTERVAL '12 hours'");
                    table.ForeignKey(
                        name: "FK_StockAuthorityWindow_Branches_TenantId_BranchId",
                        columns: x => new { x.TenantId, x.BranchId },
                        principalSchema: "operations",
                        principalTable: "Branches",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockAuthorityWindow_Tills_TenantId_DeviceId",
                        columns: x => new { x.TenantId, x.DeviceId },
                        principalSchema: "operations",
                        principalTable: "Tills",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockAllocation",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WindowId = table.Column<Guid>(type: "uuid", nullable: false),
                    LocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<long>(type: "bigint", nullable: false),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Canonical = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    KeyId = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Payload = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
                    Signature = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IssuedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RevokedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RevocationReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockAllocation", x => x.Id);
                    table.UniqueConstraint("AK_StockAllocation_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_StockAllocation_QuantityLifetime", "\"Quantity\" > 0 AND \"Quantity\" <= 1000000000 AND \"ExpiresAt\" > \"IssuedAt\" AND \"ExpiresAt\" <= \"IssuedAt\" + INTERVAL '12 hours'");
                    table.ForeignKey(
                        name: "FK_StockAllocation_StockAuthorityWindow_TenantId_WindowId",
                        columns: x => new { x.TenantId, x.WindowId },
                        principalSchema: "operations",
                        principalTable: "StockAuthorityWindow",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockAllocation_StockBatch_TenantId_BatchId",
                        columns: x => new { x.TenantId, x.BatchId },
                        principalSchema: "operations",
                        principalTable: "StockBatch",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockAllocation_StockLocation_TenantId_LocationId",
                        columns: x => new { x.TenantId, x.LocationId },
                        principalSchema: "operations",
                        principalTable: "StockLocation",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockAllocation_TenantId_BatchId",
                schema: "operations",
                table: "StockAllocation",
                columns: new[] { "TenantId", "BatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockAllocation_TenantId_LocationId_BatchId",
                schema: "operations",
                table: "StockAllocation",
                columns: new[] { "TenantId", "LocationId", "BatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockAllocation_TenantId_WindowId_Reference",
                schema: "operations",
                table: "StockAllocation",
                columns: new[] { "TenantId", "WindowId", "Reference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockAuthorityWindow_TenantId_BranchId",
                schema: "operations",
                table: "StockAuthorityWindow",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockAuthorityWindow_TenantId_DeviceId",
                schema: "operations",
                table: "StockAuthorityWindow",
                columns: new[] { "TenantId", "DeviceId" },
                unique: true,
                filter: "\"ClosedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StockAuthorityWindow_TenantId_DeviceId_Reference",
                schema: "operations",
                table: "StockAuthorityWindow",
                columns: new[] { "TenantId", "DeviceId", "Reference" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StockAllocation",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "StockAuthorityWindow",
                schema: "operations");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Tills_TenantId_Id",
                schema: "operations",
                table: "Tills");
        }
    }
}
