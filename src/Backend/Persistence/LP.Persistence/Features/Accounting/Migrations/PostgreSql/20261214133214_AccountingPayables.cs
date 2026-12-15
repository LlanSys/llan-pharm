using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Accounting.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AccountingPayables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Supplier",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    KraPin = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    PaymentTermsDays = table.Column<int>(type: "integer", nullable: false),
                    DefaultExpenseAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    PayablesAccountId = table.Column<Guid>(type: "uuid", nullable: false),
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
                    table.PrimaryKey("PK_Supplier", x => x.Id);
                    table.UniqueConstraint("AK_Supplier_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_Supplier_Terms", "\"PaymentTermsDays\" BETWEEN 0 AND 365");
                    table.ForeignKey(
                        name: "FK_Supplier_Account_TenantId_DefaultExpenseAccountId",
                        columns: x => new { x.TenantId, x.DefaultExpenseAccountId },
                        principalSchema: "accounting",
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Supplier_Account_TenantId_PayablesAccountId",
                        columns: x => new { x.TenantId, x.PayablesAccountId },
                        principalSchema: "accounting",
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Supplier_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupplierDocument",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SupplierReference = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    EtimsInvoiceNumber = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    DocumentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Narration = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    OriginalDocumentId = table.Column<Guid>(type: "uuid", nullable: true),
                    NetAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    RecoverableTax = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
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
                    table.PrimaryKey("PK_SupplierDocument", x => x.Id);
                    table.UniqueConstraint("AK_SupplierDocument_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_SupplierDocument_Amounts", "\"NetAmount\" >= 0 AND \"TaxAmount\" >= 0 AND \"RecoverableTax\" >= 0 AND \"RecoverableTax\" <= \"TaxAmount\" AND \"Total\" = \"NetAmount\" + \"TaxAmount\"");
                    table.CheckConstraint("CK_SupplierDocument_Due", "\"DueDate\" >= \"DocumentDate\"");
                    table.CheckConstraint("CK_SupplierDocument_MakerChecker", "\"PostedBy\" IS NULL OR \"PostedBy\" <> \"CreatedBy\"");
                    table.CheckConstraint("CK_SupplierDocument_Original", "(\"Kind\" = 'CreditNote') = (\"OriginalDocumentId\" IS NOT NULL)");
                    table.CheckConstraint("CK_SupplierDocument_Posted", "(\"Status\" = 'Posted') = (\"JournalId\" IS NOT NULL AND \"PostedAt\" IS NOT NULL AND \"PostedBy\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_SupplierDocument_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierDocument_Journal_TenantId_JournalId",
                        columns: x => new { x.TenantId, x.JournalId },
                        principalSchema: "accounting",
                        principalTable: "Journal",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierDocument_SupplierDocument_TenantId_OriginalDocument~",
                        columns: x => new { x.TenantId, x.OriginalDocumentId },
                        principalSchema: "accounting",
                        principalTable: "SupplierDocument",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierDocument_Supplier_TenantId_SupplierId",
                        columns: x => new { x.TenantId, x.SupplierId },
                        principalSchema: "accounting",
                        principalTable: "Supplier",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupplierPayment",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: false),
                    PaymentAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    PaymentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reference = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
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
                    table.PrimaryKey("PK_SupplierPayment", x => x.Id);
                    table.UniqueConstraint("AK_SupplierPayment_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_SupplierPayment_Amount", "\"Amount\" > 0");
                    table.CheckConstraint("CK_SupplierPayment_MakerChecker", "\"PostedBy\" IS NULL OR \"PostedBy\" <> \"CreatedBy\"");
                    table.CheckConstraint("CK_SupplierPayment_Posted", "(\"Status\" = 'Posted') = (\"JournalId\" IS NOT NULL AND \"PostedAt\" IS NOT NULL AND \"PostedBy\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_SupplierPayment_Account_TenantId_PaymentAccountId",
                        columns: x => new { x.TenantId, x.PaymentAccountId },
                        principalSchema: "accounting",
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierPayment_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierPayment_Journal_TenantId_JournalId",
                        columns: x => new { x.TenantId, x.JournalId },
                        principalSchema: "accounting",
                        principalTable: "Journal",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierPayment_Supplier_TenantId_SupplierId",
                        columns: x => new { x.TenantId, x.SupplierId },
                        principalSchema: "accounting",
                        principalTable: "Supplier",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupplierAllocation",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: false),
                    InvoiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Source = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierAllocation", x => x.Id);
                    table.UniqueConstraint("AK_SupplierAllocation_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_SupplierAllocation_Amount", "\"Amount\" > 0");
                    table.ForeignKey(
                        name: "FK_SupplierAllocation_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierAllocation_SupplierDocument_TenantId_InvoiceId",
                        columns: x => new { x.TenantId, x.InvoiceId },
                        principalSchema: "accounting",
                        principalTable: "SupplierDocument",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierAllocation_Supplier_TenantId_SupplierId",
                        columns: x => new { x.TenantId, x.SupplierId },
                        principalSchema: "accounting",
                        principalTable: "Supplier",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupplierDocumentLine",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    LineNumber = table.Column<int>(type: "integer", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    Description = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    NetAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxCodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    TaxCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TaxRatePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: false),
                    TaxRounding = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxRecoverable = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierDocumentLine", x => x.Id);
                    table.UniqueConstraint("AK_SupplierDocumentLine_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_SupplierDocumentLine_Amounts", "\"NetAmount\" > 0 AND \"TaxAmount\" >= 0");
                    table.ForeignKey(
                        name: "FK_SupplierDocumentLine_Account_TenantId_AccountId",
                        columns: x => new { x.TenantId, x.AccountId },
                        principalSchema: "accounting",
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierDocumentLine_SupplierDocument_TenantId_DocumentId",
                        columns: x => new { x.TenantId, x.DocumentId },
                        principalSchema: "accounting",
                        principalTable: "SupplierDocument",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierDocumentLine_TaxCode_TenantId_TaxCodeId",
                        columns: x => new { x.TenantId, x.TaxCodeId },
                        principalSchema: "accounting",
                        principalTable: "TaxCode",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Supplier_TenantId_BookId_Code",
                schema: "accounting",
                table: "Supplier",
                columns: new[] { "TenantId", "BookId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Supplier_TenantId_DefaultExpenseAccountId",
                schema: "accounting",
                table: "Supplier",
                columns: new[] { "TenantId", "DefaultExpenseAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Supplier_TenantId_PayablesAccountId",
                schema: "accounting",
                table: "Supplier",
                columns: new[] { "TenantId", "PayablesAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierAllocation_TenantId_BookId_SupplierId",
                schema: "accounting",
                table: "SupplierAllocation",
                columns: new[] { "TenantId", "BookId", "SupplierId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierAllocation_TenantId_InvoiceId",
                schema: "accounting",
                table: "SupplierAllocation",
                columns: new[] { "TenantId", "InvoiceId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierAllocation_TenantId_SourceId",
                schema: "accounting",
                table: "SupplierAllocation",
                columns: new[] { "TenantId", "SourceId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierAllocation_TenantId_SupplierId",
                schema: "accounting",
                table: "SupplierAllocation",
                columns: new[] { "TenantId", "SupplierId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierDocument_TenantId_BookId_Status",
                schema: "accounting",
                table: "SupplierDocument",
                columns: new[] { "TenantId", "BookId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierDocument_TenantId_JournalId",
                schema: "accounting",
                table: "SupplierDocument",
                columns: new[] { "TenantId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierDocument_TenantId_OriginalDocumentId",
                schema: "accounting",
                table: "SupplierDocument",
                columns: new[] { "TenantId", "OriginalDocumentId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierDocument_TenantId_SupplierId_DocumentDate",
                schema: "accounting",
                table: "SupplierDocument",
                columns: new[] { "TenantId", "SupplierId", "DocumentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierDocument_TenantId_SupplierId_Kind_SupplierReference",
                schema: "accounting",
                table: "SupplierDocument",
                columns: new[] { "TenantId", "SupplierId", "Kind", "SupplierReference" },
                unique: true,
                filter: "\"Status\" <> 'Discarded'");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierDocumentLine_TenantId_AccountId",
                schema: "accounting",
                table: "SupplierDocumentLine",
                columns: new[] { "TenantId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierDocumentLine_TenantId_DocumentId_LineNumber",
                schema: "accounting",
                table: "SupplierDocumentLine",
                columns: new[] { "TenantId", "DocumentId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupplierDocumentLine_TenantId_TaxCodeId",
                schema: "accounting",
                table: "SupplierDocumentLine",
                columns: new[] { "TenantId", "TaxCodeId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayment_TenantId_BookId_Status",
                schema: "accounting",
                table: "SupplierPayment",
                columns: new[] { "TenantId", "BookId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayment_TenantId_JournalId",
                schema: "accounting",
                table: "SupplierPayment",
                columns: new[] { "TenantId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayment_TenantId_PaymentAccountId",
                schema: "accounting",
                table: "SupplierPayment",
                columns: new[] { "TenantId", "PaymentAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayment_TenantId_SupplierId_PaymentDate",
                schema: "accounting",
                table: "SupplierPayment",
                columns: new[] { "TenantId", "SupplierId", "PaymentDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SupplierAllocation",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "SupplierDocumentLine",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "SupplierPayment",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "SupplierDocument",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "Supplier",
                schema: "accounting");
        }
    }
}
