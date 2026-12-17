using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Accounting.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AccountingFixedAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AssetCategory",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    AssetAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    UsefulLifeMonths = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("PK_AssetCategory", x => x.Id);
                    table.UniqueConstraint("AK_AssetCategory_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_AssetCategory_Life", "\"UsefulLifeMonths\" BETWEEN 1 AND 600");
                    table.ForeignKey(
                        name: "FK_AssetCategory_Account_TenantId_AssetAccountId",
                        columns: x => new { x.TenantId, x.AssetAccountId },
                        principalSchema: "accounting",
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AssetCategory_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DepreciationRun",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    Month = table.Column<DateOnly>(type: "date", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    JournalId = table.Column<Guid>(type: "uuid", nullable: false),
                    Total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    AssetCount = table.Column<int>(type: "integer", nullable: false),
                    RunAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DepreciationRun", x => x.Id);
                    table.UniqueConstraint("AK_DepreciationRun_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_DepreciationRun_Month", "EXTRACT(DAY FROM \"Month\") = 1");
                    table.CheckConstraint("CK_DepreciationRun_Total", "\"Total\" > 0 AND \"AssetCount\" > 0 AND \"Number\" > 0");
                    table.ForeignKey(
                        name: "FK_DepreciationRun_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DepreciationRun_Journal_TenantId_JournalId",
                        columns: x => new { x.TenantId, x.JournalId },
                        principalSchema: "accounting",
                        principalTable: "Journal",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FixedAsset",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssetAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SerialNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AcquisitionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    InServiceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Cost = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ResidualValue = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    UsefulLifeMonths = table.Column<int>(type: "integer", nullable: false),
                    OpeningDepreciation = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    OpeningThrough = table.Column<DateOnly>(type: "date", nullable: true),
                    AccumulatedDepreciation = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    LastChargedMonth = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ApprovedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DiscardedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DiscardedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DisposalDate = table.Column<DateOnly>(type: "date", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FixedAsset", x => x.Id);
                    table.UniqueConstraint("AK_FixedAsset_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_FixedAsset_Amounts", "\"Cost\" > 0 AND \"ResidualValue\" >= 0 AND \"ResidualValue\" <= \"Cost\" AND \"UsefulLifeMonths\" BETWEEN 1 AND 600");
                    table.CheckConstraint("CK_FixedAsset_Approved", "(\"Status\" IN ('Active', 'Disposed', 'Removed')) = (\"ApprovedAt\" IS NOT NULL AND \"ApprovedBy\" IS NOT NULL)");
                    table.CheckConstraint("CK_FixedAsset_Dates", "\"InServiceDate\" >= \"AcquisitionDate\"");
                    table.CheckConstraint("CK_FixedAsset_Depreciation", "\"OpeningDepreciation\" >= 0 AND \"AccumulatedDepreciation\" >= \"OpeningDepreciation\" AND \"AccumulatedDepreciation\" <= \"Cost\" - \"ResidualValue\"");
                    table.CheckConstraint("CK_FixedAsset_Left", "(\"Status\" IN ('Disposed', 'Removed')) = (\"DisposalDate\" IS NOT NULL)");
                    table.CheckConstraint("CK_FixedAsset_MakerChecker", "\"ApprovedBy\" IS NULL OR \"ApprovedBy\" <> \"CreatedBy\"");
                    table.CheckConstraint("CK_FixedAsset_Opening", "\"OpeningThrough\" IS NOT NULL OR \"OpeningDepreciation\" = 0");
                    table.ForeignKey(
                        name: "FK_FixedAsset_Account_TenantId_AssetAccountId",
                        columns: x => new { x.TenantId, x.AssetAccountId },
                        principalSchema: "accounting",
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FixedAsset_AssetCategory_TenantId_CategoryId",
                        columns: x => new { x.TenantId, x.CategoryId },
                        principalSchema: "accounting",
                        principalTable: "AssetCategory",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FixedAsset_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AssetDisposal",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssetId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DisposalDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Proceeds = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxCodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    MoneyAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    MoneyBranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DepreciationAdjustment = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CarryingAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    GainOrLoss = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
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
                    table.PrimaryKey("PK_AssetDisposal", x => x.Id);
                    table.UniqueConstraint("AK_AssetDisposal_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_AssetDisposal_Journal", "(\"Status\" = 'Posted' OR \"JournalId\" IS NULL) AND (\"Status\" <> 'Posted' OR \"Kind\" = 'Correction' OR \"JournalId\" IS NOT NULL)");
                    table.CheckConstraint("CK_AssetDisposal_MakerChecker", "\"PostedBy\" IS NULL OR \"PostedBy\" <> \"CreatedBy\"");
                    table.CheckConstraint("CK_AssetDisposal_Posted", "(\"Status\" = 'Posted') = (\"PostedAt\" IS NOT NULL AND \"PostedBy\" IS NOT NULL)");
                    table.CheckConstraint("CK_AssetDisposal_Proceeds", "(\"Kind\" = 'Sale') = (\"Proceeds\" > 0 AND \"MoneyAccountId\" IS NOT NULL) AND \"Proceeds\" >= 0 AND \"TaxAmount\" >= 0");
                    table.ForeignKey(
                        name: "FK_AssetDisposal_Account_TenantId_MoneyAccountId",
                        columns: x => new { x.TenantId, x.MoneyAccountId },
                        principalSchema: "accounting",
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AssetDisposal_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AssetDisposal_FixedAsset_TenantId_AssetId",
                        columns: x => new { x.TenantId, x.AssetId },
                        principalSchema: "accounting",
                        principalTable: "FixedAsset",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AssetDisposal_Journal_TenantId_JournalId",
                        columns: x => new { x.TenantId, x.JournalId },
                        principalSchema: "accounting",
                        principalTable: "Journal",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AssetDisposal_TaxCode_TenantId_TaxCodeId",
                        columns: x => new { x.TenantId, x.TaxCodeId },
                        principalSchema: "accounting",
                        principalTable: "TaxCode",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DepreciationCharge",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    RunId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssetId = table.Column<Guid>(type: "uuid", nullable: false),
                    Month = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DepreciationCharge", x => x.Id);
                    table.UniqueConstraint("AK_DepreciationCharge_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_DepreciationCharge_Amount", "\"Amount\" > 0");
                    table.ForeignKey(
                        name: "FK_DepreciationCharge_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DepreciationCharge_DepreciationRun_TenantId_RunId",
                        columns: x => new { x.TenantId, x.RunId },
                        principalSchema: "accounting",
                        principalTable: "DepreciationRun",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DepreciationCharge_FixedAsset_TenantId_AssetId",
                        columns: x => new { x.TenantId, x.AssetId },
                        principalSchema: "accounting",
                        principalTable: "FixedAsset",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssetCategory_TenantId_AssetAccountId",
                schema: "accounting",
                table: "AssetCategory",
                columns: new[] { "TenantId", "AssetAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AssetCategory_TenantId_BookId_Name",
                schema: "accounting",
                table: "AssetCategory",
                columns: new[] { "TenantId", "BookId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AssetDisposal_TenantId_AssetId",
                schema: "accounting",
                table: "AssetDisposal",
                columns: new[] { "TenantId", "AssetId" },
                unique: true,
                filter: "\"Status\" <> 'Discarded'");

            migrationBuilder.CreateIndex(
                name: "IX_AssetDisposal_TenantId_BookId_Status",
                schema: "accounting",
                table: "AssetDisposal",
                columns: new[] { "TenantId", "BookId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_AssetDisposal_TenantId_JournalId",
                schema: "accounting",
                table: "AssetDisposal",
                columns: new[] { "TenantId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_AssetDisposal_TenantId_MoneyAccountId",
                schema: "accounting",
                table: "AssetDisposal",
                columns: new[] { "TenantId", "MoneyAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AssetDisposal_TenantId_TaxCodeId",
                schema: "accounting",
                table: "AssetDisposal",
                columns: new[] { "TenantId", "TaxCodeId" });

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationCharge_TenantId_AssetId_Month",
                schema: "accounting",
                table: "DepreciationCharge",
                columns: new[] { "TenantId", "AssetId", "Month" });

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationCharge_TenantId_BookId",
                schema: "accounting",
                table: "DepreciationCharge",
                columns: new[] { "TenantId", "BookId" });

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationCharge_TenantId_RunId_AssetId",
                schema: "accounting",
                table: "DepreciationCharge",
                columns: new[] { "TenantId", "RunId", "AssetId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationRun_TenantId_BookId_Month_Number",
                schema: "accounting",
                table: "DepreciationRun",
                columns: new[] { "TenantId", "BookId", "Month", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationRun_TenantId_JournalId",
                schema: "accounting",
                table: "DepreciationRun",
                columns: new[] { "TenantId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_FixedAsset_TenantId_AssetAccountId",
                schema: "accounting",
                table: "FixedAsset",
                columns: new[] { "TenantId", "AssetAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FixedAsset_TenantId_BookId_Code",
                schema: "accounting",
                table: "FixedAsset",
                columns: new[] { "TenantId", "BookId", "Code" },
                unique: true,
                filter: "\"Status\" NOT IN ('Discarded', 'Removed')");

            migrationBuilder.CreateIndex(
                name: "IX_FixedAsset_TenantId_BookId_Status",
                schema: "accounting",
                table: "FixedAsset",
                columns: new[] { "TenantId", "BookId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_FixedAsset_TenantId_CategoryId",
                schema: "accounting",
                table: "FixedAsset",
                columns: new[] { "TenantId", "CategoryId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssetDisposal",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "DepreciationCharge",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "DepreciationRun",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "FixedAsset",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "AssetCategory",
                schema: "accounting");
        }
    }
}
