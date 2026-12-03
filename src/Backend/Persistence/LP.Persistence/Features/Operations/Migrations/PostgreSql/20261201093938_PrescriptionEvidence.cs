using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Operations.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class PrescriptionEvidence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_PrescriptionIntake_TenantId_Id",
                schema: "operations",
                table: "PrescriptionIntake",
                columns: new[] { "TenantId", "Id" });

            migrationBuilder.CreateTable(
                name: "PrescriptionEvidence",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IntakeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContentType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Length = table.Column<int>(type: "integer", nullable: false),
                    Checksum = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ProtectedContent = table.Column<byte[]>(type: "bytea", nullable: false),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    LeaseId = table.Column<Guid>(type: "uuid", nullable: true),
                    LeaseUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CheckedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ScanEngine = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ScanDefinitions = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    RetryAfter = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrescriptionEvidence", x => x.Id);
                    table.CheckConstraint("CK_PrescriptionEvidence_Length", "\"Length\" > 0 AND \"Length\" <= 2097152");
                    table.ForeignKey(
                        name: "FK_PrescriptionEvidence_PrescriptionIntake_TenantId_IntakeId",
                        columns: x => new { x.TenantId, x.IntakeId },
                        principalSchema: "operations",
                        principalTable: "PrescriptionIntake",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionEvidence_TenantId_IntakeId_CreatedAt_Id",
                schema: "operations",
                table: "PrescriptionEvidence",
                columns: new[] { "TenantId", "IntakeId", "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionEvidence_TenantId_OperationId",
                schema: "operations",
                table: "PrescriptionEvidence",
                columns: new[] { "TenantId", "OperationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PrescriptionEvidence",
                schema: "operations");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_PrescriptionIntake_TenantId_Id",
                schema: "operations",
                table: "PrescriptionIntake");
        }
    }
}
