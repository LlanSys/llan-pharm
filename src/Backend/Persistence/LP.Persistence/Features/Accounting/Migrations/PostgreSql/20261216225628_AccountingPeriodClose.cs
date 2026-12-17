using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Accounting.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AccountingPeriodClose : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ClosedAt",
                schema: "accounting",
                table: "FiscalYear",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClosedBy",
                schema: "accounting",
                table: "FiscalYear",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ClosingJournalId",
                schema: "accounting",
                table: "FiscalYear",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PeriodEvent",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    PeriodId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    Exceptions = table.Column<string>(type: "text", nullable: true),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeriodEvent", x => x.Id);
                    table.UniqueConstraint("AK_PeriodEvent_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_PeriodEvent_Reason", "\"Reason\" IS NOT NULL OR (\"Exceptions\" IS NULL AND \"Kind\" <> 'Reopened')");
                    table.ForeignKey(
                        name: "FK_PeriodEvent_Book_TenantId_BookId",
                        columns: x => new { x.TenantId, x.BookId },
                        principalSchema: "accounting",
                        principalTable: "Book",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PeriodEvent_FiscalPeriod_TenantId_PeriodId",
                        columns: x => new { x.TenantId, x.PeriodId },
                        principalSchema: "accounting",
                        principalTable: "FiscalPeriod",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FiscalYear_TenantId_ClosingJournalId",
                schema: "accounting",
                table: "FiscalYear",
                columns: new[] { "TenantId", "ClosingJournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_PeriodEvent_TenantId_BookId",
                schema: "accounting",
                table: "PeriodEvent",
                columns: new[] { "TenantId", "BookId" });

            migrationBuilder.CreateIndex(
                name: "IX_PeriodEvent_TenantId_PeriodId_OccurredAt",
                schema: "accounting",
                table: "PeriodEvent",
                columns: new[] { "TenantId", "PeriodId", "OccurredAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_FiscalYear_Journal_TenantId_ClosingJournalId",
                schema: "accounting",
                table: "FiscalYear",
                columns: new[] { "TenantId", "ClosingJournalId" },
                principalSchema: "accounting",
                principalTable: "Journal",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            // Database guards for rules the domain also enforces: a journal posts only into an open period, a locked period never
            // changes again, and the record of closes and reopens is only ever added to.
            migrationBuilder.Sql(@"
CREATE OR REPLACE FUNCTION accounting.check_journal_period_open() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW.""Status"" = 'Posted' AND (TG_OP = 'INSERT' OR OLD.""Status"" <> 'Posted')
        AND EXISTS (SELECT 1 FROM accounting.""FiscalPeriod"" p WHERE p.""TenantId"" = NEW.""TenantId"" AND p.""Id"" = NEW.""PeriodId"" AND p.""Status"" <> 'Open') THEN
        RAISE EXCEPTION 'Journal % cannot post into a period that is not open.', NEW.""Id"" USING ERRCODE = '23514';
    END IF;

    RETURN NEW;
END;
$$;

CREATE OR REPLACE FUNCTION accounting.protect_locked_period() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF OLD.""Status"" = 'Locked' THEN
        RAISE EXCEPTION 'Period % is locked with its fiscal year.', OLD.""Id"" USING ERRCODE = '23514';
    END IF;

    RETURN NEW;
END;
$$;

CREATE OR REPLACE FUNCTION accounting.protect_period_event() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    RAISE EXCEPTION 'The record of period closes cannot change.' USING ERRCODE = '23514';
END;
$$;

CREATE TRIGGER ""TR_Journal_PeriodOpen"" BEFORE INSERT OR UPDATE ON accounting.""Journal""
    FOR EACH ROW EXECUTE FUNCTION accounting.check_journal_period_open();
CREATE TRIGGER ""TR_FiscalPeriod_Locked"" BEFORE UPDATE ON accounting.""FiscalPeriod""
    FOR EACH ROW EXECUTE FUNCTION accounting.protect_locked_period();
CREATE TRIGGER ""TR_PeriodEvent_Immutable"" BEFORE UPDATE ON accounting.""PeriodEvent""
    FOR EACH ROW EXECUTE FUNCTION accounting.protect_period_event();
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TRIGGER IF EXISTS ""TR_PeriodEvent_Immutable"" ON accounting.""PeriodEvent"";
DROP TRIGGER IF EXISTS ""TR_FiscalPeriod_Locked"" ON accounting.""FiscalPeriod"";
DROP TRIGGER IF EXISTS ""TR_Journal_PeriodOpen"" ON accounting.""Journal"";
DROP FUNCTION IF EXISTS accounting.protect_period_event();
DROP FUNCTION IF EXISTS accounting.protect_locked_period();
DROP FUNCTION IF EXISTS accounting.check_journal_period_open();
");

            migrationBuilder.DropForeignKey(
                name: "FK_FiscalYear_Journal_TenantId_ClosingJournalId",
                schema: "accounting",
                table: "FiscalYear");

            migrationBuilder.DropTable(
                name: "PeriodEvent",
                schema: "accounting");

            migrationBuilder.DropIndex(
                name: "IX_FiscalYear_TenantId_ClosingJournalId",
                schema: "accounting",
                table: "FiscalYear");

            migrationBuilder.DropColumn(
                name: "ClosedAt",
                schema: "accounting",
                table: "FiscalYear");

            migrationBuilder.DropColumn(
                name: "ClosedBy",
                schema: "accounting",
                table: "FiscalYear");

            migrationBuilder.DropColumn(
                name: "ClosingJournalId",
                schema: "accounting",
                table: "FiscalYear");
        }
    }
}
