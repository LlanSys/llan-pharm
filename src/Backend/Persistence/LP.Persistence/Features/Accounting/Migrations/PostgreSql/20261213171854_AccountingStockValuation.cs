using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Accounting.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AccountingStockValuation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProductValuation",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LegalOwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Product = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    BaseUnit = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Quantity = table.Column<long>(type: "bigint", nullable: false),
                    Value = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    AverageCost = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductValuation", x => x.Id);
                    table.UniqueConstraint("AK_ProductValuation_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_ProductValuation_EmptyHasNoValue", "\"Quantity\" > 0 OR \"Value\" = 0");
                    table.CheckConstraint("CK_ProductValuation_NotNegative", "\"Quantity\" >= 0 AND \"Value\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "StockFeedCursor",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockFeedCursor", x => x.Id);
                    table.UniqueConstraint("AK_StockFeedCursor_TenantId_Id", x => new { x.TenantId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "StockPosting",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LegalOwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceKind = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ReasonCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    TransferId = table.Column<Guid>(type: "uuid", nullable: true),
                    FromBranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    ToBranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    TransactionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    StatusReason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    LastAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    JournalId = table.Column<Guid>(type: "uuid", nullable: true),
                    Value = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    ValuationApplied = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockPosting", x => x.Id);
                    table.UniqueConstraint("AK_StockPosting_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_StockPosting_Complete", "(\"Status\" IN ('Posted', 'Ignored')) = (\"ValuationApplied\" AND \"CompletedAt\" IS NOT NULL AND \"Value\" IS NOT NULL)");
                    table.CheckConstraint("CK_StockPosting_Journal", "\"JournalId\" IS NULL OR \"Status\" = 'Posted'");
                    table.ForeignKey(
                        name: "FK_StockPosting_Journal_TenantId_JournalId",
                        columns: x => new { x.TenantId, x.JournalId },
                        principalSchema: "accounting",
                        principalTable: "Journal",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockTransitLot",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LegalOwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransferId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromBranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    ToBranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<long>(type: "bigint", nullable: false),
                    Value = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockTransitLot", x => x.Id);
                    table.UniqueConstraint("AK_StockTransitLot_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_StockTransitLot_NotNegative", "\"Quantity\" >= 0 AND \"Value\" >= 0 AND (\"Quantity\" > 0 OR \"Value\" = 0)");
                });

            migrationBuilder.CreateTable(
                name: "StockWriteDown",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    LegalOwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Product = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TransactionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    JournalId = table.Column<Guid>(type: "uuid", nullable: true),
                    PostedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PostedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DiscardedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DiscardedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockWriteDown", x => x.Id);
                    table.UniqueConstraint("AK_StockWriteDown_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_StockWriteDown_Amount", "\"Amount\" > 0");
                    table.CheckConstraint("CK_StockWriteDown_MakerChecker", "\"PostedBy\" IS NULL OR \"PostedBy\" <> \"CreatedBy\"");
                    table.CheckConstraint("CK_StockWriteDown_Posted", "(\"Status\" = 'Posted') = (\"JournalId\" IS NOT NULL AND \"PostedAt\" IS NOT NULL AND \"PostedBy\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_StockWriteDown_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockWriteDown_Journal_TenantId_JournalId",
                        columns: x => new { x.TenantId, x.JournalId },
                        principalSchema: "accounting",
                        principalTable: "Journal",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockPostingLine",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    LineNumber = table.Column<int>(type: "integer", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Product = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    BaseUnit = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Delta = table.Column<long>(type: "bigint", nullable: false),
                    UnitCost = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    ReasonCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    SuppliedUnitCost = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    SuppliedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SuppliedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockPostingLine", x => x.Id);
                    table.UniqueConstraint("AK_StockPostingLine_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_StockPostingLine_Costs", "(\"UnitCost\" IS NULL OR \"UnitCost\" >= 0) AND (\"SuppliedUnitCost\" IS NULL OR \"SuppliedUnitCost\" >= 0)");
                    table.CheckConstraint("CK_StockPostingLine_Delta", "\"Delta\" <> 0");
                    table.ForeignKey(
                        name: "FK_StockPostingLine_StockPosting_TenantId_ItemId",
                        columns: x => new { x.TenantId, x.ItemId },
                        principalSchema: "accounting",
                        principalTable: "StockPosting",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductValuation_TenantId_LegalOwnerId_ProductId",
                schema: "accounting",
                table: "ProductValuation",
                columns: new[] { "TenantId", "LegalOwnerId", "ProductId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockFeedCursor_TenantId",
                schema: "accounting",
                table: "StockFeedCursor",
                column: "TenantId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockPosting_TenantId_JournalId",
                schema: "accounting",
                table: "StockPosting",
                columns: new[] { "TenantId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockPosting_TenantId_LegalOwnerId_TransferId",
                schema: "accounting",
                table: "StockPosting",
                columns: new[] { "TenantId", "LegalOwnerId", "TransferId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockPosting_TenantId_SourceKind_SourceKey",
                schema: "accounting",
                table: "StockPosting",
                columns: new[] { "TenantId", "SourceKind", "SourceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockPosting_TenantId_Status_RecordedAt",
                schema: "accounting",
                table: "StockPosting",
                columns: new[] { "TenantId", "Status", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StockPostingLine_TenantId_ItemId_LineNumber",
                schema: "accounting",
                table: "StockPostingLine",
                columns: new[] { "TenantId", "ItemId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockPostingLine_TenantId_ProductId",
                schema: "accounting",
                table: "StockPostingLine",
                columns: new[] { "TenantId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockTransitLot_TenantId_LegalOwnerId",
                schema: "accounting",
                table: "StockTransitLot",
                columns: new[] { "TenantId", "LegalOwnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockTransitLot_TenantId_TransferId_ProductId",
                schema: "accounting",
                table: "StockTransitLot",
                columns: new[] { "TenantId", "TransferId", "ProductId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockWriteDown_TenantId_BookId_Status",
                schema: "accounting",
                table: "StockWriteDown",
                columns: new[] { "TenantId", "BookId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_StockWriteDown_TenantId_JournalId",
                schema: "accounting",
                table: "StockWriteDown",
                columns: new[] { "TenantId", "JournalId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProductValuation",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "StockFeedCursor",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "StockPostingLine",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "StockTransitLot",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "StockWriteDown",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "StockPosting",
                schema: "accounting");
        }
    }
}
