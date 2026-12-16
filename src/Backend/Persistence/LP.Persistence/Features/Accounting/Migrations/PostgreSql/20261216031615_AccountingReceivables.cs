using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Accounting.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AccountingReceivables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Customer",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    KraPin = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    PaymentTermsDays = table.Column<int>(type: "integer", nullable: false),
                    CreditLimit = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    ReceivablesAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customer", x => x.Id);
                    table.UniqueConstraint("AK_Customer_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_Customer_CreditLimit", "\"CreditLimit\" IS NULL OR \"CreditLimit\" >= 0");
                    table.CheckConstraint("CK_Customer_Terms", "\"PaymentTermsDays\" BETWEEN 0 AND 365");
                    table.ForeignKey(
                        name: "FK_Customer_Account_TenantId_ReceivablesAccountId",
                        columns: x => new { x.TenantId, x.ReceivablesAccountId },
                        principalSchema: "accounting",
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Customer_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SourcePosting",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LegalOwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    OriginalKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Reference = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    TransactionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Payload = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    StatusReason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    LastAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PostedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    JournalId = table.Column<Guid>(type: "uuid", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SourcePosting", x => x.Id);
                    table.UniqueConstraint("AK_SourcePosting_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_SourcePosting_Original", "(\"Kind\" = 'SaleReturn') = (\"OriginalKey\" IS NOT NULL)");
                    table.CheckConstraint("CK_SourcePosting_Posted", "(\"Status\" = 'Posted') = (\"PostedAt\" IS NOT NULL)");
                    table.CheckConstraint("CK_SourcePosting_Total", "\"Total\" >= 0");
                    table.ForeignKey(
                        name: "FK_SourcePosting_Journal_TenantId_JournalId",
                        columns: x => new { x.TenantId, x.JournalId },
                        principalSchema: "accounting",
                        principalTable: "Journal",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CustomerDocument",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SaleKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Reference = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    DocumentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PostingDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    OriginalDocumentId = table.Column<Guid>(type: "uuid", nullable: true),
                    JournalId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerDocument", x => x.Id);
                    table.UniqueConstraint("AK_CustomerDocument_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_CustomerDocument_Dates", "\"DueDate\" >= \"DocumentDate\" AND \"PostingDate\" >= \"DocumentDate\"");
                    table.CheckConstraint("CK_CustomerDocument_Original", "(\"Kind\" = 'CreditNote') = (\"OriginalDocumentId\" IS NOT NULL)");
                    table.CheckConstraint("CK_CustomerDocument_Total", "\"Total\" > 0");
                    table.ForeignKey(
                        name: "FK_CustomerDocument_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerDocument_CustomerDocument_TenantId_OriginalDocument~",
                        columns: x => new { x.TenantId, x.OriginalDocumentId },
                        principalSchema: "accounting",
                        principalTable: "CustomerDocument",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerDocument_Customer_TenantId_CustomerId",
                        columns: x => new { x.TenantId, x.CustomerId },
                        principalSchema: "accounting",
                        principalTable: "Customer",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerDocument_Journal_TenantId_JournalId",
                        columns: x => new { x.TenantId, x.JournalId },
                        principalSchema: "accounting",
                        principalTable: "Journal",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CustomerReceipt",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    MoneyAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreditAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReceiptDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reference = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    RefundOfId = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_CustomerReceipt", x => x.Id);
                    table.UniqueConstraint("AK_CustomerReceipt_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_CustomerReceipt_Amount", "\"Amount\" > 0");
                    table.CheckConstraint("CK_CustomerReceipt_MakerChecker", "\"PostedBy\" IS NULL OR \"PostedBy\" <> \"CreatedBy\"");
                    table.CheckConstraint("CK_CustomerReceipt_Posted", "(\"Status\" = 'Posted') = (\"JournalId\" IS NOT NULL AND \"PostedAt\" IS NOT NULL AND \"PostedBy\" IS NOT NULL)");
                    table.CheckConstraint("CK_CustomerReceipt_Refund", "(\"Kind\" = 'Refund') = (\"RefundOfId\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_CustomerReceipt_Account_TenantId_CreditAccountId",
                        columns: x => new { x.TenantId, x.CreditAccountId },
                        principalSchema: "accounting",
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerReceipt_Account_TenantId_MoneyAccountId",
                        columns: x => new { x.TenantId, x.MoneyAccountId },
                        principalSchema: "accounting",
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerReceipt_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerReceipt_CustomerReceipt_TenantId_RefundOfId",
                        columns: x => new { x.TenantId, x.RefundOfId },
                        principalSchema: "accounting",
                        principalTable: "CustomerReceipt",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerReceipt_Customer_TenantId_CustomerId",
                        columns: x => new { x.TenantId, x.CustomerId },
                        principalSchema: "accounting",
                        principalTable: "Customer",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerReceipt_Journal_TenantId_JournalId",
                        columns: x => new { x.TenantId, x.JournalId },
                        principalSchema: "accounting",
                        principalTable: "Journal",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CustomerAllocation",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    InvoiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Source = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    JournalId = table.Column<Guid>(type: "uuid", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerAllocation", x => x.Id);
                    table.UniqueConstraint("AK_CustomerAllocation_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_CustomerAllocation_Amount", "\"Amount\" > 0");
                    table.ForeignKey(
                        name: "FK_CustomerAllocation_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerAllocation_CustomerDocument_TenantId_InvoiceId",
                        columns: x => new { x.TenantId, x.InvoiceId },
                        principalSchema: "accounting",
                        principalTable: "CustomerDocument",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerAllocation_Customer_TenantId_CustomerId",
                        columns: x => new { x.TenantId, x.CustomerId },
                        principalSchema: "accounting",
                        principalTable: "Customer",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerAllocation_Journal_TenantId_JournalId",
                        columns: x => new { x.TenantId, x.JournalId },
                        principalSchema: "accounting",
                        principalTable: "Journal",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Customer_TenantId_BookId_Code",
                schema: "accounting",
                table: "Customer",
                columns: new[] { "TenantId", "BookId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Customer_TenantId_ReceivablesAccountId",
                schema: "accounting",
                table: "Customer",
                columns: new[] { "TenantId", "ReceivablesAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerAllocation_TenantId_BookId_CustomerId",
                schema: "accounting",
                table: "CustomerAllocation",
                columns: new[] { "TenantId", "BookId", "CustomerId" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerAllocation_TenantId_CustomerId",
                schema: "accounting",
                table: "CustomerAllocation",
                columns: new[] { "TenantId", "CustomerId" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerAllocation_TenantId_InvoiceId",
                schema: "accounting",
                table: "CustomerAllocation",
                columns: new[] { "TenantId", "InvoiceId" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerAllocation_TenantId_JournalId",
                schema: "accounting",
                table: "CustomerAllocation",
                columns: new[] { "TenantId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerAllocation_TenantId_SourceId",
                schema: "accounting",
                table: "CustomerAllocation",
                columns: new[] { "TenantId", "SourceId" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerDocument_TenantId_BookId_DocumentDate",
                schema: "accounting",
                table: "CustomerDocument",
                columns: new[] { "TenantId", "BookId", "DocumentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerDocument_TenantId_CustomerId_Kind_SaleKey",
                schema: "accounting",
                table: "CustomerDocument",
                columns: new[] { "TenantId", "CustomerId", "Kind", "SaleKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerDocument_TenantId_JournalId",
                schema: "accounting",
                table: "CustomerDocument",
                columns: new[] { "TenantId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerDocument_TenantId_OriginalDocumentId",
                schema: "accounting",
                table: "CustomerDocument",
                columns: new[] { "TenantId", "OriginalDocumentId" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerReceipt_TenantId_BookId_Status",
                schema: "accounting",
                table: "CustomerReceipt",
                columns: new[] { "TenantId", "BookId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerReceipt_TenantId_CreditAccountId",
                schema: "accounting",
                table: "CustomerReceipt",
                columns: new[] { "TenantId", "CreditAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerReceipt_TenantId_CustomerId_ReceiptDate",
                schema: "accounting",
                table: "CustomerReceipt",
                columns: new[] { "TenantId", "CustomerId", "ReceiptDate" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerReceipt_TenantId_JournalId",
                schema: "accounting",
                table: "CustomerReceipt",
                columns: new[] { "TenantId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerReceipt_TenantId_MoneyAccountId",
                schema: "accounting",
                table: "CustomerReceipt",
                columns: new[] { "TenantId", "MoneyAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerReceipt_TenantId_RefundOfId",
                schema: "accounting",
                table: "CustomerReceipt",
                columns: new[] { "TenantId", "RefundOfId" });

            migrationBuilder.CreateIndex(
                name: "IX_SourcePosting_TenantId_JournalId",
                schema: "accounting",
                table: "SourcePosting",
                columns: new[] { "TenantId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_SourcePosting_TenantId_Kind_SourceKey",
                schema: "accounting",
                table: "SourcePosting",
                columns: new[] { "TenantId", "Kind", "SourceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SourcePosting_TenantId_LegalOwnerId_Status_RecordedAt",
                schema: "accounting",
                table: "SourcePosting",
                columns: new[] { "TenantId", "LegalOwnerId", "Status", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SourcePosting_TenantId_OriginalKey",
                schema: "accounting",
                table: "SourcePosting",
                columns: new[] { "TenantId", "OriginalKey" });

            // Customer deposits get a subledger in this version, so the mapped account now takes postings only from it.
            migrationBuilder.Sql("""
                UPDATE accounting."Account" AS account
                SET "IsControl" = TRUE
                FROM accounting."PostingRole" AS mapping
                WHERE mapping."Role" = 'customer-deposits'
                  AND mapping."TenantId" = account."TenantId"
                  AND mapping."AccountId" = account."Id"
                  AND account."Type" = 'Liability'
                  AND NOT account."IsHeader";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomerAllocation",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "CustomerReceipt",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "SourcePosting",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "CustomerDocument",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "Customer",
                schema: "accounting");
        }
    }
}
