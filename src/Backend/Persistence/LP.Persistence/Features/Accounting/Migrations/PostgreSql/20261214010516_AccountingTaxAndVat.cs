using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Accounting.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AccountingTaxAndVat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "TaxAmount",
                schema: "accounting",
                table: "JournalLine",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TaxCode",
                schema: "accounting",
                table: "JournalLine",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TaxCodeId",
                schema: "accounting",
                table: "JournalLine",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TaxDirection",
                schema: "accounting",
                table: "JournalLine",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TaxProductId",
                schema: "accounting",
                table: "JournalLine",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxRatePercent",
                schema: "accounting",
                table: "JournalLine",
                type: "numeric(7,4)",
                precision: 7,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "TaxRecoverable",
                schema: "accounting",
                table: "JournalLine",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TaxRounding",
                schema: "accounting",
                table: "JournalLine",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableAmount",
                schema: "accounting",
                table: "JournalLine",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TaxCode",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Treatment = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    InputRecoverable = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    KraTaxType = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: true),
                    KraConfirmedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    KraConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxCode", x => x.Id);
                    table.UniqueConstraint("AK_TaxCode_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_TaxCode_KraConfirmed", "\"KraConfirmedAt\" IS NULL OR (\"KraTaxType\" IS NOT NULL AND \"KraConfirmedBy\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_TaxCode_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VatAdjustment",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    Side = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Increase = table.Column<bool>(type: "boolean", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CounterAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_VatAdjustment", x => x.Id);
                    table.UniqueConstraint("AK_VatAdjustment_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_VatAdjustment_Amount", "\"Amount\" > 0");
                    table.CheckConstraint("CK_VatAdjustment_MakerChecker", "\"PostedBy\" IS NULL OR \"PostedBy\" <> \"CreatedBy\"");
                    table.CheckConstraint("CK_VatAdjustment_Posted", "(\"Status\" = 'Posted') = (\"JournalId\" IS NOT NULL AND \"PostedAt\" IS NOT NULL AND \"PostedBy\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_VatAdjustment_Account_TenantId_CounterAccountId",
                        columns: x => new { x.TenantId, x.CounterAccountId },
                        principalSchema: "accounting",
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VatAdjustment_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VatAdjustment_Journal_TenantId_JournalId",
                        columns: x => new { x.TenantId, x.JournalId },
                        principalSchema: "accounting",
                        principalTable: "Journal",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VatSettlement",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    PeriodId = table.Column<Guid>(type: "uuid", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    PeriodNumber = table.Column<int>(type: "integer", nullable: false),
                    PeriodEnd = table.Column<DateOnly>(type: "date", nullable: false),
                    OutputBalance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    InputBalance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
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
                    table.PrimaryKey("PK_VatSettlement", x => x.Id);
                    table.UniqueConstraint("AK_VatSettlement_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_VatSettlement_MakerChecker", "\"PostedBy\" IS NULL OR \"PostedBy\" <> \"CreatedBy\"");
                    table.CheckConstraint("CK_VatSettlement_Posted", "(\"Status\" = 'Posted') = (\"JournalId\" IS NOT NULL AND \"PostedAt\" IS NOT NULL AND \"PostedBy\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_VatSettlement_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VatSettlement_FiscalPeriod_TenantId_PeriodId",
                        columns: x => new { x.TenantId, x.PeriodId },
                        principalSchema: "accounting",
                        principalTable: "FiscalPeriod",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VatSettlement_Journal_TenantId_JournalId",
                        columns: x => new { x.TenantId, x.JournalId },
                        principalSchema: "accounting",
                        principalTable: "Journal",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductTaxClass",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Product = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    TaxCodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ItemClassCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ItemTypeCode = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: true),
                    PackagingUnitCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    QuantityUnitCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    OriginCountryCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductTaxClass", x => x.Id);
                    table.UniqueConstraint("AK_ProductTaxClass_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_ProductTaxClass_TaxCode_TenantId_TaxCodeId",
                        columns: x => new { x.TenantId, x.TaxCodeId },
                        principalSchema: "accounting",
                        principalTable: "TaxCode",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TaxRate",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    TaxCodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    RatePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: false),
                    Rounding = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxRate", x => x.Id);
                    table.UniqueConstraint("AK_TaxRate_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_TaxRate_Range", "\"RatePercent\" >= 0 AND \"RatePercent\" <= 100");
                    table.ForeignKey(
                        name: "FK_TaxRate_TaxCode_TenantId_TaxCodeId",
                        columns: x => new { x.TenantId, x.TaxCodeId },
                        principalSchema: "accounting",
                        principalTable: "TaxCode",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_JournalLine_TenantId_TaxCodeId",
                schema: "accounting",
                table: "JournalLine",
                columns: new[] { "TenantId", "TaxCodeId" },
                filter: "\"TaxCodeId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_JournalLine_TaxSnapshot",
                schema: "accounting",
                table: "JournalLine",
                sql: "(\"TaxCodeId\" IS NULL AND \"TaxCode\" IS NULL AND \"TaxDirection\" IS NULL AND \"TaxRatePercent\" IS NULL AND \"TaxRounding\" IS NULL AND \"TaxableAmount\" IS NULL AND \"TaxAmount\" IS NULL AND \"TaxRecoverable\" IS NULL AND \"TaxProductId\" IS NULL) OR (\"TaxCodeId\" IS NOT NULL AND \"TaxCode\" IS NOT NULL AND \"TaxDirection\" IS NOT NULL AND \"TaxRatePercent\" IS NOT NULL AND \"TaxRounding\" IS NOT NULL AND \"TaxableAmount\" >= 0 AND \"TaxAmount\" >= 0 AND \"TaxRecoverable\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_ProductTaxClass_TenantId_BookId_ProductId_EffectiveFrom",
                schema: "accounting",
                table: "ProductTaxClass",
                columns: new[] { "TenantId", "BookId", "ProductId", "EffectiveFrom" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductTaxClass_TenantId_TaxCodeId",
                schema: "accounting",
                table: "ProductTaxClass",
                columns: new[] { "TenantId", "TaxCodeId" });

            migrationBuilder.CreateIndex(
                name: "IX_TaxCode_TenantId_BookId_Code",
                schema: "accounting",
                table: "TaxCode",
                columns: new[] { "TenantId", "BookId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxRate_TenantId_BookId",
                schema: "accounting",
                table: "TaxRate",
                columns: new[] { "TenantId", "BookId" });

            migrationBuilder.CreateIndex(
                name: "IX_TaxRate_TenantId_TaxCodeId_EffectiveFrom",
                schema: "accounting",
                table: "TaxRate",
                columns: new[] { "TenantId", "TaxCodeId", "EffectiveFrom" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VatAdjustment_TenantId_BookId_Status",
                schema: "accounting",
                table: "VatAdjustment",
                columns: new[] { "TenantId", "BookId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_VatAdjustment_TenantId_CounterAccountId",
                schema: "accounting",
                table: "VatAdjustment",
                columns: new[] { "TenantId", "CounterAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_VatAdjustment_TenantId_JournalId",
                schema: "accounting",
                table: "VatAdjustment",
                columns: new[] { "TenantId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_VatSettlement_TenantId_BookId_PeriodId",
                schema: "accounting",
                table: "VatSettlement",
                columns: new[] { "TenantId", "BookId", "PeriodId" },
                unique: true,
                filter: "\"Status\" <> 'Discarded'");

            migrationBuilder.CreateIndex(
                name: "IX_VatSettlement_TenantId_JournalId",
                schema: "accounting",
                table: "VatSettlement",
                columns: new[] { "TenantId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_VatSettlement_TenantId_PeriodId",
                schema: "accounting",
                table: "VatSettlement",
                columns: new[] { "TenantId", "PeriodId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProductTaxClass",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "TaxRate",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "VatAdjustment",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "VatSettlement",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "TaxCode",
                schema: "accounting");

            migrationBuilder.DropIndex(
                name: "IX_JournalLine_TenantId_TaxCodeId",
                schema: "accounting",
                table: "JournalLine");

            migrationBuilder.DropCheckConstraint(
                name: "CK_JournalLine_TaxSnapshot",
                schema: "accounting",
                table: "JournalLine");

            migrationBuilder.DropColumn(
                name: "TaxAmount",
                schema: "accounting",
                table: "JournalLine");

            migrationBuilder.DropColumn(
                name: "TaxCode",
                schema: "accounting",
                table: "JournalLine");

            migrationBuilder.DropColumn(
                name: "TaxCodeId",
                schema: "accounting",
                table: "JournalLine");

            migrationBuilder.DropColumn(
                name: "TaxDirection",
                schema: "accounting",
                table: "JournalLine");

            migrationBuilder.DropColumn(
                name: "TaxProductId",
                schema: "accounting",
                table: "JournalLine");

            migrationBuilder.DropColumn(
                name: "TaxRatePercent",
                schema: "accounting",
                table: "JournalLine");

            migrationBuilder.DropColumn(
                name: "TaxRecoverable",
                schema: "accounting",
                table: "JournalLine");

            migrationBuilder.DropColumn(
                name: "TaxRounding",
                schema: "accounting",
                table: "JournalLine");

            migrationBuilder.DropColumn(
                name: "TaxableAmount",
                schema: "accounting",
                table: "JournalLine");
        }
    }
}
