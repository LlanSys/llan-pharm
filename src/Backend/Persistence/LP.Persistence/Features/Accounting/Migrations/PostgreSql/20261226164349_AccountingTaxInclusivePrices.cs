using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Accounting.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AccountingTaxInclusivePrices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "TaxInclusive",
                schema: "accounting",
                table: "JournalLine",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "CK_JournalLine_TaxInclusive",
                schema: "accounting",
                table: "JournalLine",
                sql: "NOT \"TaxInclusive\" OR \"TaxCodeId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Without the column these lines would be read, and checked on replay, by the wrong rule.
            migrationBuilder.Sql("""
                DO $tax_inclusive$
                BEGIN
                    IF EXISTS (SELECT 1 FROM accounting."JournalLine" WHERE "TaxInclusive") THEN
                        RAISE EXCEPTION 'Tax-inclusive journal lines require this schema.';
                    END IF;
                END
                $tax_inclusive$;
                """);

            migrationBuilder.DropCheckConstraint(
                name: "CK_JournalLine_TaxInclusive",
                schema: "accounting",
                table: "JournalLine");

            migrationBuilder.DropColumn(
                name: "TaxInclusive",
                schema: "accounting",
                table: "JournalLine");
        }
    }
}
