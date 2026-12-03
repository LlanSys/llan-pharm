using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Operations.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class InventoryReviewAndCustody : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StockTransferLine_Invariant",
                schema: "operations",
                table: "StockTransferLine");

            migrationBuilder.DropIndex(
                name: "IX_StockMovement_TenantId_LocationId",
                schema: "operations",
                table: "StockMovement");

            migrationBuilder.AddColumn<long>(
                name: "Dispatched",
                schema: "operations",
                table: "StockTransferLine",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "Disputed",
                schema: "operations",
                table: "StockTransferLine",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "Lost",
                schema: "operations",
                table: "StockTransferLine",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateTable(
                name: "Stocktake",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Cutoff = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CheckpointId = table.Column<Guid>(type: "uuid", nullable: false),
                    CheckpointAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ReviewEvidence = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Approved = table.Column<bool>(type: "boolean", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Stocktake", x => x.Id);
                    table.UniqueConstraint("AK_Stocktake_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_Stocktake_Review", "(\"ReviewedAt\" IS NULL AND \"ReviewedBy\" IS NULL AND \"ReviewEvidence\" IS NULL AND \"Approved\" IS NULL)\nOR (\"ReviewedAt\" IS NOT NULL AND \"ReviewedBy\" IS NOT NULL AND \"ReviewedBy\" <> \"CreatedBy\"\n    AND \"ReviewEvidence\" IS NOT NULL AND \"Approved\" IS NOT NULL AND (NOT \"Approved\" OR \"SubmittedAt\" IS NOT NULL))");
                    table.ForeignKey(
                        name: "FK_Stocktake_StockLocation_TenantId_LocationId",
                        columns: x => new { x.TenantId, x.LocationId },
                        principalSchema: "operations",
                        principalTable: "StockLocation",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransferDiscrepancy",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TransferLineId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<long>(type: "bigint", nullable: false),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ReportedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ConfirmedLoss = table.Column<bool>(type: "boolean", nullable: true),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ReviewEvidence = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransferDiscrepancy", x => x.Id);
                    table.CheckConstraint("CK_TransferDiscrepancy_Review", "\"Quantity\" > 0 AND (\n    (\"ReviewedAt\" IS NULL AND \"ReviewedBy\" IS NULL AND \"ReviewEvidence\" IS NULL AND \"ConfirmedLoss\" IS NULL)\n    OR (\"ReviewedAt\" IS NOT NULL AND \"ReviewedBy\" IS NOT NULL AND \"ReviewedBy\" <> \"CreatedBy\"\n        AND \"ReviewEvidence\" IS NOT NULL AND \"ConfirmedLoss\" IS NOT NULL))");
                    table.ForeignKey(
                        name: "FK_TransferDiscrepancy_StockTransferLine_TenantId_TransferLine~",
                        columns: x => new { x.TenantId, x.TransferLineId },
                        principalSchema: "operations",
                        principalTable: "StockTransferLine",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StocktakeLine",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StocktakeId = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    Lot = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    BaseUnit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CutoffQuantity = table.Column<long>(type: "bigint", nullable: false),
                    ObservationExpected = table.Column<long>(type: "bigint", nullable: false),
                    ObservationMovementCount = table.Column<long>(type: "bigint", nullable: false),
                    CountedQuantity = table.Column<long>(type: "bigint", nullable: true),
                    Reason = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StocktakeLine", x => x.Id);
                    table.CheckConstraint("CK_StocktakeLine_Count", "\"CutoffQuantity\" >= 0 AND \"ObservationExpected\" >= 0 AND \"ObservationMovementCount\" >= 0\nAND (\"CountedQuantity\" IS NULL OR \"CountedQuantity\" >= 0)\nAND (\"Reason\" IS NULL OR (\"CountedQuantity\" IS NOT NULL AND \"CountedQuantity\" <> \"ObservationExpected\"))");
                    table.ForeignKey(
                        name: "FK_StocktakeLine_StockBatch_TenantId_BatchId",
                        columns: x => new { x.TenantId, x.BatchId },
                        principalSchema: "operations",
                        principalTable: "StockBatch",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StocktakeLine_Stocktake_TenantId_StocktakeId",
                        columns: x => new { x.TenantId, x.StocktakeId },
                        principalSchema: "operations",
                        principalTable: "Stocktake",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockTransferLine_Invariant",
                schema: "operations",
                table: "StockTransferLine",
                sql: "\"Quantity\" > 0 AND (\"Dispatched\" IS NULL OR \"Dispatched\" BETWEEN 0 AND \"Quantity\")\nAND \"Received\" >= 0 AND \"Lost\" >= 0 AND \"Disputed\" >= 0\nAND \"Received\" + \"Lost\" + \"Disputed\" <= COALESCE(\"Dispatched\", \"Quantity\")");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovement_TenantId_LocationId_BatchId",
                schema: "operations",
                table: "StockMovement",
                columns: new[] { "TenantId", "LocationId", "BatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_Stocktake_TenantId_LocationId",
                schema: "operations",
                table: "Stocktake",
                columns: new[] { "TenantId", "LocationId" },
                unique: true,
                filter: "\"ReviewedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Stocktake_TenantId_LocationId_Reference",
                schema: "operations",
                table: "Stocktake",
                columns: new[] { "TenantId", "LocationId", "Reference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StocktakeLine_TenantId_BatchId",
                schema: "operations",
                table: "StocktakeLine",
                columns: new[] { "TenantId", "BatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_StocktakeLine_TenantId_StocktakeId_BatchId",
                schema: "operations",
                table: "StocktakeLine",
                columns: new[] { "TenantId", "StocktakeId", "BatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransferDiscrepancy_TenantId_TransferLineId",
                schema: "operations",
                table: "TransferDiscrepancy",
                columns: new[] { "TenantId", "TransferLineId" },
                unique: true,
                filter: "\"ReviewedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TransferDiscrepancy_TenantId_TransferLineId_Reference",
                schema: "operations",
                table: "TransferDiscrepancy",
                columns: new[] { "TenantId", "TransferLineId", "Reference" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $inventory_review$
                BEGIN
                    IF EXISTS (SELECT 1 FROM operations."Stocktake")
                        OR EXISTS (SELECT 1 FROM operations."TransferDiscrepancy")
                        OR EXISTS (SELECT 1 FROM operations."StockTransferLine" WHERE "Dispatched" <> "Quantity") THEN
                        RAISE EXCEPTION 'Inventory review and partial dispatch facts require this schema.';
                    END IF;
                END
                $inventory_review$;
                """);

            migrationBuilder.DropTable(
                name: "StocktakeLine",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "TransferDiscrepancy",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "Stocktake",
                schema: "operations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StockTransferLine_Invariant",
                schema: "operations",
                table: "StockTransferLine");

            migrationBuilder.DropIndex(
                name: "IX_StockMovement_TenantId_LocationId_BatchId",
                schema: "operations",
                table: "StockMovement");

            migrationBuilder.DropColumn(
                name: "Dispatched",
                schema: "operations",
                table: "StockTransferLine");

            migrationBuilder.DropColumn(
                name: "Disputed",
                schema: "operations",
                table: "StockTransferLine");

            migrationBuilder.DropColumn(
                name: "Lost",
                schema: "operations",
                table: "StockTransferLine");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockTransferLine_Invariant",
                schema: "operations",
                table: "StockTransferLine",
                sql: "\"Quantity\" > 0 AND \"Received\" >= 0 AND \"Received\" <= \"Quantity\"");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovement_TenantId_LocationId",
                schema: "operations",
                table: "StockMovement",
                columns: new[] { "TenantId", "LocationId" });
        }
    }
}
