using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Operations.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class BatchRecall : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RecallReference",
                schema: "operations",
                table: "StockBatch",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RecalledAt",
                schema: "operations",
                table: "StockBatch",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockBatch_Recall",
                schema: "operations",
                table: "StockBatch",
                sql: "(\"RecalledAt\" IS NULL AND \"RecallReference\" IS NULL)\r\nOR (\"RecalledAt\" IS NOT NULL AND \"RecallReference\" IS NOT NULL AND \"IsBlocked\")");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StockBatch_Recall",
                schema: "operations",
                table: "StockBatch");

            migrationBuilder.DropColumn(
                name: "RecallReference",
                schema: "operations",
                table: "StockBatch");

            migrationBuilder.DropColumn(
                name: "RecalledAt",
                schema: "operations",
                table: "StockBatch");
        }
    }
}
