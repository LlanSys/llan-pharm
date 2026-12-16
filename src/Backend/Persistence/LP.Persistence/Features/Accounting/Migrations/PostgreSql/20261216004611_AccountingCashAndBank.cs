using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Accounting.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AccountingCashAndBank : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CashAccount",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    AccountNumber = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Layout = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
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
                    table.PrimaryKey("PK_CashAccount", x => x.Id);
                    table.UniqueConstraint("AK_CashAccount_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_CashAccount_Layout", "\"Kind\" <> 'Cash' OR \"Layout\" IS NULL");
                    table.ForeignKey(
                        name: "FK_CashAccount_Account_TenantId_AccountId",
                        columns: x => new { x.TenantId, x.AccountId },
                        principalSchema: "accounting",
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashAccount_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BankMatch",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    UndoneAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UndoneBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankMatch", x => x.Id);
                    table.UniqueConstraint("AK_BankMatch_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_BankMatch_CashAccount_TenantId_CashAccountId",
                        columns: x => new { x.TenantId, x.CashAccountId },
                        principalSchema: "accounting",
                        principalTable: "CashAccount",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BankStatement",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ToDate = table.Column<DateOnly>(type: "date", nullable: false),
                    OpeningBalance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ClosingBalance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DuplicateCount = table.Column<int>(type: "integer", nullable: false),
                    SkippedCount = table.Column<int>(type: "integer", nullable: false),
                    IsVoided = table.Column<bool>(type: "boolean", nullable: false),
                    VoidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    VoidedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankStatement", x => x.Id);
                    table.UniqueConstraint("AK_BankStatement_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_BankStatement_Dates", "\"ToDate\" >= \"FromDate\"");
                    table.CheckConstraint("CK_BankStatement_Voided", "\"IsVoided\" = (\"VoidedAt\" IS NOT NULL AND \"VoidedBy\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_BankStatement_CashAccount_TenantId_CashAccountId",
                        columns: x => new { x.TenantId, x.CashAccountId },
                        principalSchema: "accounting",
                        principalTable: "CashAccount",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BankStatementLine",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    StatementId = table.Column<Guid>(type: "uuid", nullable: false),
                    LineNumber = table.Column<int>(type: "integer", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Fingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    IsBroughtForward = table.Column<bool>(type: "boolean", nullable: false),
                    IsVoided = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankStatementLine", x => x.Id);
                    table.UniqueConstraint("AK_BankStatementLine_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_BankStatementLine_Amount", "\"Amount\" <> 0");
                    table.ForeignKey(
                        name: "FK_BankStatementLine_BankStatement_TenantId_StatementId",
                        columns: x => new { x.TenantId, x.StatementId },
                        principalSchema: "accounting",
                        principalTable: "BankStatement",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankStatementLine_CashAccount_TenantId_CashAccountId",
                        columns: x => new { x.TenantId, x.CashAccountId },
                        principalSchema: "accounting",
                        principalTable: "CashAccount",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BankMatchItem",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    StatementLineId = table.Column<Guid>(type: "uuid", nullable: true),
                    JournalLineId = table.Column<Guid>(type: "uuid", nullable: true),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    IsReleased = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankMatchItem", x => x.Id);
                    table.UniqueConstraint("AK_BankMatchItem_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_BankMatchItem_Side", "(\"StatementLineId\" IS NULL) <> (\"JournalLineId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_BankMatchItem_BankMatch_TenantId_MatchId",
                        columns: x => new { x.TenantId, x.MatchId },
                        principalSchema: "accounting",
                        principalTable: "BankMatch",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankMatchItem_BankStatementLine_TenantId_StatementLineId",
                        columns: x => new { x.TenantId, x.StatementLineId },
                        principalSchema: "accounting",
                        principalTable: "BankStatementLine",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankMatchItem_JournalLine_TenantId_JournalLineId",
                        columns: x => new { x.TenantId, x.JournalLineId },
                        principalSchema: "accounting",
                        principalTable: "JournalLine",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CashTransaction",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CashAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ToCashAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    CounterAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    CounterBranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    TransactionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reference = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Narration = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    StatementLineId = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_CashTransaction", x => x.Id);
                    table.UniqueConstraint("AK_CashTransaction_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_CashTransaction_Amount", "\"Amount\" > 0");
                    table.CheckConstraint("CK_CashTransaction_MakerChecker", "\"PostedBy\" IS NULL OR \"PostedBy\" <> \"CreatedBy\"");
                    table.CheckConstraint("CK_CashTransaction_Posted", "(\"Status\" = 'Posted') = (\"JournalId\" IS NOT NULL AND \"PostedAt\" IS NOT NULL AND \"PostedBy\" IS NOT NULL)");
                    table.CheckConstraint("CK_CashTransaction_Sides", "(\"Kind\" = 'Transfer') = (\"ToCashAccountId\" IS NOT NULL) AND (\"Kind\" = 'Transfer') = (\"CounterAccountId\" IS NULL) AND (\"ToCashAccountId\" IS NULL OR \"ToCashAccountId\" <> \"CashAccountId\")");
                    table.ForeignKey(
                        name: "FK_CashTransaction_Account_TenantId_CounterAccountId",
                        columns: x => new { x.TenantId, x.CounterAccountId },
                        principalSchema: "accounting",
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashTransaction_BankStatementLine_TenantId_StatementLineId",
                        columns: x => new { x.TenantId, x.StatementLineId },
                        principalSchema: "accounting",
                        principalTable: "BankStatementLine",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashTransaction_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashTransaction_CashAccount_TenantId_CashAccountId",
                        columns: x => new { x.TenantId, x.CashAccountId },
                        principalSchema: "accounting",
                        principalTable: "CashAccount",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashTransaction_CashAccount_TenantId_ToCashAccountId",
                        columns: x => new { x.TenantId, x.ToCashAccountId },
                        principalSchema: "accounting",
                        principalTable: "CashAccount",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashTransaction_Journal_TenantId_JournalId",
                        columns: x => new { x.TenantId, x.JournalId },
                        principalSchema: "accounting",
                        principalTable: "Journal",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BankMatch_TenantId_CashAccountId_CreatedAt",
                schema: "accounting",
                table: "BankMatch",
                columns: new[] { "TenantId", "CashAccountId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_BankMatchItem_TenantId_JournalLineId",
                schema: "accounting",
                table: "BankMatchItem",
                columns: new[] { "TenantId", "JournalLineId" },
                unique: true,
                filter: "NOT \"IsReleased\" AND \"JournalLineId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BankMatchItem_TenantId_MatchId",
                schema: "accounting",
                table: "BankMatchItem",
                columns: new[] { "TenantId", "MatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_BankMatchItem_TenantId_StatementLineId",
                schema: "accounting",
                table: "BankMatchItem",
                columns: new[] { "TenantId", "StatementLineId" },
                unique: true,
                filter: "NOT \"IsReleased\" AND \"StatementLineId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BankStatement_TenantId_CashAccountId_ToDate",
                schema: "accounting",
                table: "BankStatement",
                columns: new[] { "TenantId", "CashAccountId", "ToDate" });

            migrationBuilder.CreateIndex(
                name: "IX_BankStatementLine_TenantId_CashAccountId_Date",
                schema: "accounting",
                table: "BankStatementLine",
                columns: new[] { "TenantId", "CashAccountId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_BankStatementLine_TenantId_CashAccountId_Fingerprint",
                schema: "accounting",
                table: "BankStatementLine",
                columns: new[] { "TenantId", "CashAccountId", "Fingerprint" },
                unique: true,
                filter: "NOT \"IsVoided\"");

            migrationBuilder.CreateIndex(
                name: "IX_BankStatementLine_TenantId_StatementId_LineNumber",
                schema: "accounting",
                table: "BankStatementLine",
                columns: new[] { "TenantId", "StatementId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashAccount_TenantId_AccountId_BranchId",
                schema: "accounting",
                table: "CashAccount",
                columns: new[] { "TenantId", "AccountId", "BranchId" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_CashAccount_TenantId_BookId",
                schema: "accounting",
                table: "CashAccount",
                columns: new[] { "TenantId", "BookId" });

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_TenantId_BookId_TransactionDate",
                schema: "accounting",
                table: "CashTransaction",
                columns: new[] { "TenantId", "BookId", "TransactionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_TenantId_CashAccountId",
                schema: "accounting",
                table: "CashTransaction",
                columns: new[] { "TenantId", "CashAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_TenantId_CounterAccountId",
                schema: "accounting",
                table: "CashTransaction",
                columns: new[] { "TenantId", "CounterAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_TenantId_JournalId",
                schema: "accounting",
                table: "CashTransaction",
                columns: new[] { "TenantId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_TenantId_StatementLineId",
                schema: "accounting",
                table: "CashTransaction",
                columns: new[] { "TenantId", "StatementLineId" },
                unique: true,
                filter: "\"StatementLineId\" IS NOT NULL AND \"Status\" <> 'Discarded'");

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_TenantId_ToCashAccountId",
                schema: "accounting",
                table: "CashTransaction",
                columns: new[] { "TenantId", "ToCashAccountId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BankMatchItem",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "CashTransaction",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "BankMatch",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "BankStatementLine",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "BankStatement",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "CashAccount",
                schema: "accounting");
        }
    }
}
