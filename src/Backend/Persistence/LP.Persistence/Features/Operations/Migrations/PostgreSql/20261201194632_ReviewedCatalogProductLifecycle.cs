using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Operations.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class ReviewedCatalogProductLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateOnly>(
                name: "ExpiryDate",
                schema: "operations",
                table: "StockBatch",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AddColumn<int>(
                name: "CatalogVersion",
                schema: "operations",
                table: "PrescriptionSupplyRule",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<bool>(
                name: "AllowsOpenedContainerReview",
                schema: "operations",
                table: "CatalogProduct",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "AllowsUndatedLots",
                schema: "operations",
                table: "CatalogProduct",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RetiredAt",
                schema: "operations",
                table: "CatalogProduct",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SealedContainerUnits",
                schema: "operations",
                table: "CatalogProduct",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SupplyPackUnits",
                schema: "operations",
                table: "CatalogProduct",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Version",
                schema: "operations",
                table: "CatalogProduct",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "CatalogProductChange",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExpectedVersion = table.Column<int>(type: "integer", nullable: false),
                    PreviousTerms = table.Column<string>(type: "character varying(6000)", maxLength: 6000, nullable: false),
                    ProposedTerms = table.Column<string>(type: "character varying(6000)", maxLength: 6000, nullable: true),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ReviewOperationId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewEvidence = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Approved = table.Column<bool>(type: "boolean", nullable: true),
                    PublishedVersion = table.Column<int>(type: "integer", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogProductChange", x => x.Id);
                    table.CheckConstraint("CK_CatalogProductChange_Review", "(\"ReviewOperationId\" IS NULL AND \"Approved\" IS NULL AND \"ReviewedBy\" IS NULL AND \"ReviewedAt\" IS NULL AND \"ReviewEvidence\" IS NULL AND \"PublishedVersion\" IS NULL)\r\nOR (\"ReviewOperationId\" IS NOT NULL AND \"Approved\" IS NOT NULL AND \"ReviewedBy\" IS NOT NULL AND \"ReviewedBy\" <> \"CreatedBy\"\r\n    AND \"ReviewedAt\" IS NOT NULL AND \"ReviewEvidence\" IS NOT NULL AND \"Approved\" = (\"PublishedVersion\" IS NOT NULL))");
                    table.CheckConstraint("CK_CatalogProductChange_Version", "\"ExpectedVersion\" BETWEEN 1 AND 2147483646\r\nAND (\"PublishedVersion\" IS NULL OR \"PublishedVersion\" = \"ExpectedVersion\" + 1)");
                    table.ForeignKey(
                        name: "FK_CatalogProductChange_CatalogProduct_TenantId_ProductId",
                        columns: x => new { x.TenantId, x.ProductId },
                        principalSchema: "operations",
                        principalTable: "CatalogProduct",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_CatalogProduct_Lifecycle",
                schema: "operations",
                table: "CatalogProduct",
                sql: "\"Version\" > 0 AND (\"RetiredAt\" IS NULL OR \"ApprovedAt\" IS NOT NULL)\r\nAND (NOT \"AllowsUndatedLots\" OR \"Category\" <> 'Medicine')\r\nAND (\"SealedContainerUnits\" IS NULL OR (\"WholeContainerOnly\" AND \"SealedContainerUnits\" BETWEEN 1 AND 1000000000))\r\nAND (\"SupplyPackUnits\" IS NULL OR \"SupplyPackUnits\" BETWEEN 1 AND 1000000000)\r\nAND (\"SealedContainerUnits\" IS NULL OR \"SupplyPackUnits\" IS NULL OR \"SupplyPackUnits\" % NULLIF(\"SealedContainerUnits\", 0) = 0)");

            migrationBuilder.CreateIndex(
                name: "IX_CatalogProductChange_TenantId_OperationId",
                schema: "operations",
                table: "CatalogProductChange",
                columns: new[] { "TenantId", "OperationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CatalogProductChange_TenantId_ProductId_Id",
                schema: "operations",
                table: "CatalogProductChange",
                columns: new[] { "TenantId", "ProductId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_CatalogProductChange_TenantId_ProductId_PublishedVersion",
                schema: "operations",
                table: "CatalogProductChange",
                columns: new[] { "TenantId", "ProductId", "PublishedVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CatalogProductChange_TenantId_ReviewOperationId",
                schema: "operations",
                table: "CatalogProductChange",
                columns: new[] { "TenantId", "ReviewOperationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CatalogProductChange",
                schema: "operations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CatalogProduct_Lifecycle",
                schema: "operations",
                table: "CatalogProduct");

            migrationBuilder.DropColumn(
                name: "CatalogVersion",
                schema: "operations",
                table: "PrescriptionSupplyRule");

            migrationBuilder.DropColumn(
                name: "AllowsOpenedContainerReview",
                schema: "operations",
                table: "CatalogProduct");

            migrationBuilder.DropColumn(
                name: "AllowsUndatedLots",
                schema: "operations",
                table: "CatalogProduct");

            migrationBuilder.DropColumn(
                name: "RetiredAt",
                schema: "operations",
                table: "CatalogProduct");

            migrationBuilder.DropColumn(
                name: "SealedContainerUnits",
                schema: "operations",
                table: "CatalogProduct");

            migrationBuilder.DropColumn(
                name: "SupplyPackUnits",
                schema: "operations",
                table: "CatalogProduct");

            migrationBuilder.DropColumn(
                name: "Version",
                schema: "operations",
                table: "CatalogProduct");

            // PostgreSQL must reject undated rows here rather than invent an expiry date.
            migrationBuilder.AlterColumn<DateOnly>(
                name: "ExpiryDate",
                schema: "operations",
                table: "StockBatch",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);
        }
    }
}
