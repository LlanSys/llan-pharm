using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Operations.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class OfflineInventoryJournal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "JournalHash",
                schema: "operations",
                table: "StockAuthorityWindow",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "0000000000000000000000000000000000000000000000000000000000000000");

            migrationBuilder.AddColumn<long>(
                name: "JournalSequence",
                schema: "operations",
                table: "StockAuthorityWindow",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "Purpose",
                schema: "operations",
                table: "StockAuthorityWindow",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "stock-budget-only");

            migrationBuilder.AddColumn<Guid>(
                name: "SettlementId",
                schema: "operations",
                table: "StockAuthorityWindow",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ConsumedQuantity",
                schema: "operations",
                table: "StockAllocation",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateTable(
                name: "OfflineStaffAssignment",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    GrantedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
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
                    table.PrimaryKey("PK_OfflineStaffAssignment", x => x.Id);
                    table.UniqueConstraint("AK_OfflineStaffAssignment_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_OfflineStaffAssignment_Branches_TenantId_BranchId",
                        columns: x => new { x.TenantId, x.BranchId },
                        principalSchema: "operations",
                        principalTable: "Branches",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockWindowSettlement",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WindowId = table.Column<Guid>(type: "uuid", nullable: false),
                    Canonical = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    ManifestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    AllocationCount = table.Column<int>(type: "integer", nullable: false),
                    FinalSequence = table.Column<long>(type: "bigint", nullable: false),
                    FinalHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    KeyId = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Payload = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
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
                    table.PrimaryKey("PK_StockWindowSettlement", x => x.Id);
                    table.UniqueConstraint("AK_StockWindowSettlement_TenantId_WindowId_Id", x => new { x.TenantId, x.WindowId, x.Id });
                    table.CheckConstraint("CK_StockWindowSettlement_Bounds", "\"FinalSequence\" BETWEEN 0 AND 10000 AND \"AllocationCount\" BETWEEN 1 AND 5000 AND \"ManifestHash\" ~ '^[0-9A-F]{64}$' AND \"FinalHash\" ~ '^[0-9A-F]{64}$'");
                    table.ForeignKey(
                        name: "FK_StockWindowSettlement_StockAuthorityWindow_TenantId_WindowId",
                        columns: x => new { x.TenantId, x.WindowId },
                        principalSchema: "operations",
                        principalTable: "StockAuthorityWindow",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OfflineStaffAuthority",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    WindowId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PublicKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Canonical = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    IssuedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    KeyId = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Payload = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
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
                    table.PrimaryKey("PK_OfflineStaffAuthority", x => x.Id);
                    table.UniqueConstraint("AK_OfflineStaffAuthority_TenantId_WindowId_Id", x => new { x.TenantId, x.WindowId, x.Id });
                    table.CheckConstraint("CK_OfflineStaffAuthority_Lifetime", "\"ExpiresAt\" > \"IssuedAt\" AND \"ExpiresAt\" <= \"IssuedAt\" + INTERVAL '12 hours'");
                    table.ForeignKey(
                        name: "FK_OfflineStaffAuthority_OfflineStaffAssignment_TenantId_Assig~",
                        columns: x => new { x.TenantId, x.AssignmentId },
                        principalSchema: "operations",
                        principalTable: "OfflineStaffAssignment",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OfflineStaffAuthority_StockAuthorityWindow_TenantId_WindowId",
                        columns: x => new { x.TenantId, x.WindowId },
                        principalSchema: "operations",
                        principalTable: "StockAuthorityWindow",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockConsumptionEntry",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    WindowId = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorityId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<long>(type: "bigint", nullable: false),
                    PreviousHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Payload = table.Column<string>(type: "character varying(40000)", maxLength: 40000, nullable: false),
                    Signature = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    AcceptedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockConsumptionEntry", x => x.Id);
                    table.CheckConstraint("CK_StockConsumptionEntry_Sequence", "\"Sequence\" BETWEEN 1 AND 10000 AND \"Hash\" ~ '^[0-9A-F]{64}$' AND \"PreviousHash\" ~ '^[0-9A-F]{64}$'");
                    table.ForeignKey(
                        name: "FK_StockConsumptionEntry_OfflineStaffAuthority_TenantId_Window~",
                        columns: x => new { x.TenantId, x.WindowId, x.AuthorityId },
                        principalSchema: "operations",
                        principalTable: "OfflineStaffAuthority",
                        principalColumns: new[] { "TenantId", "WindowId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockAuthorityWindow_TenantId_Id_SettlementId",
                schema: "operations",
                table: "StockAuthorityWindow",
                columns: new[] { "TenantId", "Id", "SettlementId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockAuthorityWindow_Journal",
                schema: "operations",
                table: "StockAuthorityWindow",
                sql: "\"Purpose\" IN ('stock-budget-only','inventory-consumption') AND \"JournalSequence\" BETWEEN 0 AND 10000 AND \"JournalHash\" ~ '^[0-9A-F]{64}$' AND (\"SettlementId\" IS NULL OR (\"ClosedAt\" IS NOT NULL AND \"Purpose\" = 'inventory-consumption' AND \"BudgetReturnId\" IS NULL))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockAllocation_Consumed",
                schema: "operations",
                table: "StockAllocation",
                sql: "\"ConsumedQuantity\" >= 0 AND \"ConsumedQuantity\" <= \"Quantity\"");

            migrationBuilder.CreateIndex(
                name: "IX_OfflineStaffAssignment_TenantId_BranchId_ActorId",
                schema: "operations",
                table: "OfflineStaffAssignment",
                columns: new[] { "TenantId", "BranchId", "ActorId" },
                unique: true,
                filter: "\"RevokedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_OfflineStaffAuthority_TenantId_AssignmentId",
                schema: "operations",
                table: "OfflineStaffAuthority",
                columns: new[] { "TenantId", "AssignmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_OfflineStaffAuthority_TenantId_WindowId_ActorId",
                schema: "operations",
                table: "OfflineStaffAuthority",
                columns: new[] { "TenantId", "WindowId", "ActorId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockConsumptionEntry_TenantId_WindowId_AuthorityId",
                schema: "operations",
                table: "StockConsumptionEntry",
                columns: new[] { "TenantId", "WindowId", "AuthorityId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockConsumptionEntry_TenantId_WindowId_Reference",
                schema: "operations",
                table: "StockConsumptionEntry",
                columns: new[] { "TenantId", "WindowId", "Reference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockConsumptionEntry_TenantId_WindowId_Sequence",
                schema: "operations",
                table: "StockConsumptionEntry",
                columns: new[] { "TenantId", "WindowId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockWindowSettlement_TenantId_WindowId",
                schema: "operations",
                table: "StockWindowSettlement",
                columns: new[] { "TenantId", "WindowId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_StockAuthorityWindow_StockWindowSettlement_TenantId_Id_Sett~",
                schema: "operations",
                table: "StockAuthorityWindow",
                columns: new[] { "TenantId", "Id", "SettlementId" },
                principalSchema: "operations",
                principalTable: "StockWindowSettlement",
                principalColumns: new[] { "TenantId", "WindowId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockAuthorityWindow_StockWindowSettlement_TenantId_Id_Sett~",
                schema: "operations",
                table: "StockAuthorityWindow");

            migrationBuilder.DropTable(
                name: "StockConsumptionEntry",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "StockWindowSettlement",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "OfflineStaffAuthority",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "OfflineStaffAssignment",
                schema: "operations");

            migrationBuilder.DropIndex(
                name: "IX_StockAuthorityWindow_TenantId_Id_SettlementId",
                schema: "operations",
                table: "StockAuthorityWindow");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StockAuthorityWindow_Journal",
                schema: "operations",
                table: "StockAuthorityWindow");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StockAllocation_Consumed",
                schema: "operations",
                table: "StockAllocation");

            migrationBuilder.DropColumn(
                name: "JournalHash",
                schema: "operations",
                table: "StockAuthorityWindow");

            migrationBuilder.DropColumn(
                name: "JournalSequence",
                schema: "operations",
                table: "StockAuthorityWindow");

            migrationBuilder.DropColumn(
                name: "Purpose",
                schema: "operations",
                table: "StockAuthorityWindow");

            migrationBuilder.DropColumn(
                name: "SettlementId",
                schema: "operations",
                table: "StockAuthorityWindow");

            migrationBuilder.DropColumn(
                name: "ConsumedQuantity",
                schema: "operations",
                table: "StockAllocation");
        }
    }
}
