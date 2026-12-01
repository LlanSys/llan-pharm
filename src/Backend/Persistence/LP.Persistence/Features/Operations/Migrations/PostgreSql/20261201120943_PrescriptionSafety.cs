using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Operations.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class PrescriptionSafety : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PrescriptionSafetyRevision",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IntakeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    ProtectedPayload = table.Column<byte[]>(type: "bytea", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrescriptionSafetyRevision", x => x.Id);
                    table.CheckConstraint("CK_PrescriptionSafetyRevision_Positive", "\"Revision\" > 0");
                    table.ForeignKey(
                        name: "FK_PrescriptionSafetyRevision_PrescriptionIntake_TenantId_Inta~",
                        columns: x => new { x.TenantId, x.IntakeId },
                        principalSchema: "operations",
                        principalTable: "PrescriptionIntake",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionSafetyRevision_TenantId_IntakeId_Revision",
                schema: "operations",
                table: "PrescriptionSafetyRevision",
                columns: new[] { "TenantId", "IntakeId", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionSafetyRevision_TenantId_OperationId",
                schema: "operations",
                table: "PrescriptionSafetyRevision",
                columns: new[] { "TenantId", "OperationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PrescriptionSafetyRevision",
                schema: "operations");
        }
    }
}
