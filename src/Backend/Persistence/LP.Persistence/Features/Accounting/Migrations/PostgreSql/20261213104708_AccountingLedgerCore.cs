using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Accounting.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AccountingLedgerCore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "accounting");

            migrationBuilder.CreateTable(
                name: "Book",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LegalOwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    LastJournalNumber = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Book", x => x.Id);
                    table.UniqueConstraint("AK_Book_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_Book_JournalNumber", "\"LastJournalNumber\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "Account",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ParentId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsHeader = table.Column<bool>(type: "boolean", nullable: false),
                    IsControl = table.Column<bool>(type: "boolean", nullable: false),
                    RequiresBranch = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    SystemKey = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Account", x => x.Id);
                    table.UniqueConstraint("AK_Account_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_Account_Header", "NOT \"IsHeader\" OR (NOT \"IsControl\" AND NOT \"RequiresBranch\")");
                    table.ForeignKey(
                        name: "FK_Account_Account_TenantId_ParentId",
                        columns: x => new { x.TenantId, x.ParentId },
                        principalSchema: "accounting",
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Account_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FiscalYear",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FiscalYear", x => x.Id);
                    table.UniqueConstraint("AK_FiscalYear_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_FiscalYear_Range", "\"StartDate\" <= \"EndDate\"");
                    table.ForeignKey(
                        name: "FK_FiscalYear_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PostingRole",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PostingRole", x => x.Id);
                    table.UniqueConstraint("AK_PostingRole_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_PostingRole_Account_TenantId_AccountId",
                        columns: x => new { x.TenantId, x.AccountId },
                        principalSchema: "accounting",
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PostingRole_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FiscalPeriod",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    FiscalYearId = table.Column<Guid>(type: "uuid", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ClosedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ReopenedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReopenedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ReopenReason = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FiscalPeriod", x => x.Id);
                    table.UniqueConstraint("AK_FiscalPeriod_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_FiscalPeriod_Range", "\"Number\" BETWEEN 1 AND 13 AND \"StartDate\" <= \"EndDate\"");
                    table.ForeignKey(
                        name: "FK_FiscalPeriod_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FiscalPeriod_FiscalYear_TenantId_FiscalYearId",
                        columns: x => new { x.TenantId, x.FiscalYearId },
                        principalSchema: "accounting",
                        principalTable: "FiscalYear",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Journal",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<long>(type: "bigint", nullable: true),
                    SourceKind = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    TransactionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PostingDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PeriodId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsAdjustment = table.Column<bool>(type: "boolean", nullable: false),
                    IsLate = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Narration = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    PostedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PostedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DiscardedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DiscardedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ReversalOfId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReversedById = table.Column<Guid>(type: "uuid", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Journal", x => x.Id);
                    table.UniqueConstraint("AK_Journal_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_Journal_MakerChecker", "\"SourceKind\" NOT IN ('Manual', 'Opening') OR \"PostedBy\" IS NULL OR \"PostedBy\" <> \"CreatedBy\"");
                    table.CheckConstraint("CK_Journal_Posted", "(\"Status\" = 'Posted') = (\"Number\" IS NOT NULL AND \"PeriodId\" IS NOT NULL AND \"PostingDate\" IS NOT NULL AND \"PostedAt\" IS NOT NULL AND \"PostedBy\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_Journal_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Journal_FiscalPeriod_TenantId_PeriodId",
                        columns: x => new { x.TenantId, x.PeriodId },
                        principalSchema: "accounting",
                        principalTable: "FiscalPeriod",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "JournalLine",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JournalId = table.Column<Guid>(type: "uuid", nullable: false),
                    LineNumber = table.Column<int>(type: "integer", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    Debit = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Credit = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Narration = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JournalLine", x => x.Id);
                    table.UniqueConstraint("AK_JournalLine_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_JournalLine_OneSided", "(\"Debit\" > 0 AND \"Credit\" = 0) OR (\"Credit\" > 0 AND \"Debit\" = 0)");
                    table.ForeignKey(
                        name: "FK_JournalLine_Account_TenantId_AccountId",
                        columns: x => new { x.TenantId, x.AccountId },
                        principalSchema: "accounting",
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JournalLine_Journal_TenantId_JournalId",
                        columns: x => new { x.TenantId, x.JournalId },
                        principalSchema: "accounting",
                        principalTable: "Journal",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Account_TenantId_BookId_Code",
                schema: "accounting",
                table: "Account",
                columns: new[] { "TenantId", "BookId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Account_TenantId_BookId_SystemKey",
                schema: "accounting",
                table: "Account",
                columns: new[] { "TenantId", "BookId", "SystemKey" },
                unique: true,
                filter: "\"SystemKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Account_TenantId_ParentId",
                schema: "accounting",
                table: "Account",
                columns: new[] { "TenantId", "ParentId" });

            migrationBuilder.CreateIndex(
                name: "IX_Book_TenantId_Code",
                schema: "accounting",
                table: "Book",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Book_TenantId_LegalOwnerId",
                schema: "accounting",
                table: "Book",
                columns: new[] { "TenantId", "LegalOwnerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FiscalPeriod_TenantId_BookId_StartDate",
                schema: "accounting",
                table: "FiscalPeriod",
                columns: new[] { "TenantId", "BookId", "StartDate" });

            migrationBuilder.CreateIndex(
                name: "IX_FiscalPeriod_TenantId_FiscalYearId_Number",
                schema: "accounting",
                table: "FiscalPeriod",
                columns: new[] { "TenantId", "FiscalYearId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FiscalYear_TenantId_BookId_Year",
                schema: "accounting",
                table: "FiscalYear",
                columns: new[] { "TenantId", "BookId", "Year" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Journal_TenantId_BookId_Number",
                schema: "accounting",
                table: "Journal",
                columns: new[] { "TenantId", "BookId", "Number" },
                unique: true,
                filter: "\"Number\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Journal_TenantId_BookId_SourceKind_SourceKey",
                schema: "accounting",
                table: "Journal",
                columns: new[] { "TenantId", "BookId", "SourceKind", "SourceKey" },
                unique: true,
                filter: "\"SourceKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Journal_TenantId_BookId_Status_PostingDate",
                schema: "accounting",
                table: "Journal",
                columns: new[] { "TenantId", "BookId", "Status", "PostingDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Journal_TenantId_PeriodId",
                schema: "accounting",
                table: "Journal",
                columns: new[] { "TenantId", "PeriodId" });

            migrationBuilder.CreateIndex(
                name: "IX_JournalLine_TenantId_AccountId",
                schema: "accounting",
                table: "JournalLine",
                columns: new[] { "TenantId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_JournalLine_TenantId_JournalId_LineNumber",
                schema: "accounting",
                table: "JournalLine",
                columns: new[] { "TenantId", "JournalId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PostingRole_TenantId_AccountId",
                schema: "accounting",
                table: "PostingRole",
                columns: new[] { "TenantId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PostingRole_TenantId_BookId_Role",
                schema: "accounting",
                table: "PostingRole",
                columns: new[] { "TenantId", "BookId", "Role" },
                unique: true);

            // Database guard for the ledger invariants the domain also enforces: a posted journal balances, has at least
            // two lines, and its financial content never changes. Deferred so a journal and its lines commit together.
            migrationBuilder.Sql(@"
CREATE OR REPLACE FUNCTION accounting.check_posted_journal_balance() RETURNS trigger LANGUAGE plpgsql AS $$
DECLARE
    target uuid;
    owner uuid;
    line_count integer;
    difference numeric;
BEGIN
    IF TG_TABLE_NAME = 'Journal' THEN
        target := NEW.""Id"";
        owner := NEW.""TenantId"";
    ELSIF TG_OP = 'DELETE' THEN
        target := OLD.""JournalId"";
        owner := OLD.""TenantId"";
    ELSE
        target := NEW.""JournalId"";
        owner := NEW.""TenantId"";
    END IF;

    IF EXISTS (SELECT 1 FROM accounting.""Journal"" j WHERE j.""TenantId"" = owner AND j.""Id"" = target AND j.""Status"" = 'Posted') THEN
        SELECT COUNT(*), COALESCE(SUM(l.""Debit""), 0) - COALESCE(SUM(l.""Credit""), 0)
        INTO line_count, difference
        FROM accounting.""JournalLine"" l
        WHERE l.""TenantId"" = owner AND l.""JournalId"" = target;

        IF line_count < 2 OR difference <> 0 THEN
            RAISE EXCEPTION 'Posted journal % must balance and have at least two lines.', target USING ERRCODE = '23514';
        END IF;
    END IF;

    RETURN NULL;
END;
$$;

CREATE OR REPLACE FUNCTION accounting.protect_posted_journal() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF TG_TABLE_NAME = 'Journal' THEN
        IF OLD.""Status"" = 'Posted' AND (NEW.""Status"" <> 'Posted'
            OR NEW.""Number"" IS DISTINCT FROM OLD.""Number""
            OR NEW.""BookId"" IS DISTINCT FROM OLD.""BookId""
            OR NEW.""PeriodId"" IS DISTINCT FROM OLD.""PeriodId""
            OR NEW.""PostingDate"" IS DISTINCT FROM OLD.""PostingDate""
            OR NEW.""TransactionDate"" IS DISTINCT FROM OLD.""TransactionDate""
            OR NEW.""SourceKind"" IS DISTINCT FROM OLD.""SourceKind""
            OR NEW.""SourceKey"" IS DISTINCT FROM OLD.""SourceKey""
            OR NEW.""Narration"" IS DISTINCT FROM OLD.""Narration""
            OR NEW.""PostedBy"" IS DISTINCT FROM OLD.""PostedBy""
            OR NEW.""PostedAt"" IS DISTINCT FROM OLD.""PostedAt""
            OR (OLD.""ReversedById"" IS NOT NULL AND NEW.""ReversedById"" IS DISTINCT FROM OLD.""ReversedById"")) THEN
            RAISE EXCEPTION 'Posted journal % cannot change; reverse it instead.', OLD.""Id"" USING ERRCODE = '23514';
        END IF;
    ELSIF EXISTS (SELECT 1 FROM accounting.""Journal"" j WHERE j.""TenantId"" = OLD.""TenantId"" AND j.""Id"" = OLD.""JournalId"" AND j.""Status"" = 'Posted') THEN
        RAISE EXCEPTION 'Lines of posted journal % cannot change; reverse it instead.', OLD.""JournalId"" USING ERRCODE = '23514';
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS ""TR_Journal_Balanced"" ON accounting.""Journal"";
CREATE CONSTRAINT TRIGGER ""TR_Journal_Balanced"" AFTER INSERT OR UPDATE ON accounting.""Journal""
    DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION accounting.check_posted_journal_balance();
DROP TRIGGER IF EXISTS ""TR_JournalLine_Balanced"" ON accounting.""JournalLine"";
CREATE CONSTRAINT TRIGGER ""TR_JournalLine_Balanced"" AFTER INSERT OR UPDATE OR DELETE ON accounting.""JournalLine""
    DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION accounting.check_posted_journal_balance();
DROP TRIGGER IF EXISTS ""TR_Journal_Immutable"" ON accounting.""Journal"";
CREATE TRIGGER ""TR_Journal_Immutable"" BEFORE UPDATE ON accounting.""Journal""
    FOR EACH ROW EXECUTE FUNCTION accounting.protect_posted_journal();
DROP TRIGGER IF EXISTS ""TR_JournalLine_Immutable"" ON accounting.""JournalLine"";
CREATE TRIGGER ""TR_JournalLine_Immutable"" BEFORE UPDATE ON accounting.""JournalLine""
    FOR EACH ROW EXECUTE FUNCTION accounting.protect_posted_journal();
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TRIGGER IF EXISTS ""TR_JournalLine_Immutable"" ON accounting.""JournalLine"";
DROP TRIGGER IF EXISTS ""TR_Journal_Immutable"" ON accounting.""Journal"";
DROP TRIGGER IF EXISTS ""TR_JournalLine_Balanced"" ON accounting.""JournalLine"";
DROP TRIGGER IF EXISTS ""TR_Journal_Balanced"" ON accounting.""Journal"";
DROP FUNCTION IF EXISTS accounting.protect_posted_journal();
DROP FUNCTION IF EXISTS accounting.check_posted_journal_balance();
");
            migrationBuilder.DropTable(
                name: "JournalLine",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "PostingRole",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "Journal",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "Account",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "FiscalPeriod",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "FiscalYear",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "Book",
                schema: "accounting");
        }
    }
}
