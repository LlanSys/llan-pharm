using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Operations.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class ReviewedProductPackLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProductPack_TenantId_ProductId",
                schema: "operations",
                table: "ProductPack");

            migrationBuilder.AddColumn<Guid>(
                name: "PackId",
                schema: "operations",
                table: "StockDocumentLine",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EndedAt",
                schema: "operations",
                table: "ProductPack",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EndedBy",
                schema: "operations",
                table: "ProductPack",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReplacesId",
                schema: "operations",
                table: "ProductPack",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SeriesRootId",
                schema: "operations",
                table: "ProductPack",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Version",
                schema: "operations",
                table: "ProductPack",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_ProductPack_TenantId_ProductId_Id",
                schema: "operations",
                table: "ProductPack",
                columns: new[] { "TenantId", "ProductId", "Id" });

            migrationBuilder.CreateTable(
                name: "ProductPackChange",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PackId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ProposedName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ProposedUnits = table.Column<long>(type: "bigint", nullable: true),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ReviewOperationId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewEvidence = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Approved = table.Column<bool>(type: "boolean", nullable: true),
                    ReplacementId = table.Column<Guid>(type: "uuid", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductPackChange", x => x.Id);
                    table.CheckConstraint("CK_ProductPackChange_Proposal", "(\"Action\" = 'Revise' AND \"ProposedName\" IS NOT NULL AND \"ProposedUnits\" IS NOT NULL AND \"ProposedUnits\" BETWEEN 1 AND 1000000000)\r\nOR (\"Action\" = 'Retire' AND \"ProposedName\" IS NULL AND \"ProposedUnits\" IS NULL)");
                    table.CheckConstraint("CK_ProductPackChange_Review", "(\"ReviewOperationId\" IS NULL AND \"Approved\" IS NULL AND \"ReviewedBy\" IS NULL AND \"ReviewedAt\" IS NULL AND \"ReviewEvidence\" IS NULL AND \"ReplacementId\" IS NULL)\r\nOR (\"ReviewOperationId\" IS NOT NULL AND \"Approved\" IS NOT NULL AND \"ReviewedBy\" IS NOT NULL AND \"ReviewedBy\" <> \"CreatedBy\"\r\n    AND \"ReviewedAt\" IS NOT NULL AND \"ReviewEvidence\" IS NOT NULL\r\n    AND ((\"Action\" = 'Revise' AND \"Approved\" AND \"ReplacementId\" IS NOT NULL)\r\n        OR ((\"Action\" = 'Retire' OR NOT \"Approved\") AND \"ReplacementId\" IS NULL)))");
                    table.ForeignKey(
                        name: "FK_ProductPackChange_ProductPack_TenantId_PackId",
                        columns: x => new { x.TenantId, x.PackId },
                        principalSchema: "operations",
                        principalTable: "ProductPack",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductPackChange_ProductPack_TenantId_ReplacementId",
                        columns: x => new { x.TenantId, x.ReplacementId },
                        principalSchema: "operations",
                        principalTable: "ProductPack",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockDocumentLine_TenantId_PackId",
                schema: "operations",
                table: "StockDocumentLine",
                columns: new[] { "TenantId", "PackId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductPack_TenantId_ProductId_ReplacesId",
                schema: "operations",
                table: "ProductPack",
                columns: new[] { "TenantId", "ProductId", "ReplacesId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductPack_TenantId_ProductId_SeriesRootId",
                schema: "operations",
                table: "ProductPack",
                columns: new[] { "TenantId", "ProductId", "SeriesRootId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductPack_TenantId_ReplacesId",
                schema: "operations",
                table: "ProductPack",
                columns: new[] { "TenantId", "ReplacesId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductPack_TenantId_SeriesRootId_Version",
                schema: "operations",
                table: "ProductPack",
                columns: new[] { "TenantId", "SeriesRootId", "Version" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProductPack_End",
                schema: "operations",
                table: "ProductPack",
                sql: "(\"EndedAt\" IS NULL AND \"EndedBy\" IS NULL) OR (\"EndedAt\" IS NOT NULL AND \"EndedBy\" IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProductPack_Lineage",
                schema: "operations",
                table: "ProductPack",
                sql: "(\"Version\" = 1 AND \"SeriesRootId\" IS NULL AND \"ReplacesId\" IS NULL)\r\nOR (\"Version\" > 1 AND \"SeriesRootId\" IS NOT NULL AND \"ReplacesId\" IS NOT NULL AND \"Barcode\" IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_ProductPackChange_TenantId_OperationId",
                schema: "operations",
                table: "ProductPackChange",
                columns: new[] { "TenantId", "OperationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductPackChange_TenantId_PackId_Id",
                schema: "operations",
                table: "ProductPackChange",
                columns: new[] { "TenantId", "PackId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductPackChange_TenantId_ReplacementId",
                schema: "operations",
                table: "ProductPackChange",
                columns: new[] { "TenantId", "ReplacementId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductPackChange_TenantId_ReviewOperationId",
                schema: "operations",
                table: "ProductPackChange",
                columns: new[] { "TenantId", "ReviewOperationId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductPack_ProductPack_TenantId_ProductId_ReplacesId",
                schema: "operations",
                table: "ProductPack",
                columns: new[] { "TenantId", "ProductId", "ReplacesId" },
                principalSchema: "operations",
                principalTable: "ProductPack",
                principalColumns: new[] { "TenantId", "ProductId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductPack_ProductPack_TenantId_ProductId_SeriesRootId",
                schema: "operations",
                table: "ProductPack",
                columns: new[] { "TenantId", "ProductId", "SeriesRootId" },
                principalSchema: "operations",
                principalTable: "ProductPack",
                principalColumns: new[] { "TenantId", "ProductId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StockDocumentLine_ProductPack_TenantId_PackId",
                schema: "operations",
                table: "StockDocumentLine",
                columns: new[] { "TenantId", "PackId" },
                principalSchema: "operations",
                principalTable: "ProductPack",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductPack_ProductPack_TenantId_ProductId_ReplacesId",
                schema: "operations",
                table: "ProductPack");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductPack_ProductPack_TenantId_ProductId_SeriesRootId",
                schema: "operations",
                table: "ProductPack");

            migrationBuilder.DropForeignKey(
                name: "FK_StockDocumentLine_ProductPack_TenantId_PackId",
                schema: "operations",
                table: "StockDocumentLine");

            migrationBuilder.DropTable(
                name: "ProductPackChange",
                schema: "operations");

            migrationBuilder.DropIndex(
                name: "IX_StockDocumentLine_TenantId_PackId",
                schema: "operations",
                table: "StockDocumentLine");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_ProductPack_TenantId_ProductId_Id",
                schema: "operations",
                table: "ProductPack");

            migrationBuilder.DropIndex(
                name: "IX_ProductPack_TenantId_ProductId_ReplacesId",
                schema: "operations",
                table: "ProductPack");

            migrationBuilder.DropIndex(
                name: "IX_ProductPack_TenantId_ProductId_SeriesRootId",
                schema: "operations",
                table: "ProductPack");

            migrationBuilder.DropIndex(
                name: "IX_ProductPack_TenantId_ReplacesId",
                schema: "operations",
                table: "ProductPack");

            migrationBuilder.DropIndex(
                name: "IX_ProductPack_TenantId_SeriesRootId_Version",
                schema: "operations",
                table: "ProductPack");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProductPack_End",
                schema: "operations",
                table: "ProductPack");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProductPack_Lineage",
                schema: "operations",
                table: "ProductPack");

            migrationBuilder.DropColumn(
                name: "PackId",
                schema: "operations",
                table: "StockDocumentLine");

            migrationBuilder.DropColumn(
                name: "EndedAt",
                schema: "operations",
                table: "ProductPack");

            migrationBuilder.DropColumn(
                name: "EndedBy",
                schema: "operations",
                table: "ProductPack");

            migrationBuilder.DropColumn(
                name: "ReplacesId",
                schema: "operations",
                table: "ProductPack");

            migrationBuilder.DropColumn(
                name: "SeriesRootId",
                schema: "operations",
                table: "ProductPack");

            migrationBuilder.DropColumn(
                name: "Version",
                schema: "operations",
                table: "ProductPack");

            migrationBuilder.CreateIndex(
                name: "IX_ProductPack_TenantId_ProductId",
                schema: "operations",
                table: "ProductPack",
                columns: new[] { "TenantId", "ProductId" });
        }
    }
}
