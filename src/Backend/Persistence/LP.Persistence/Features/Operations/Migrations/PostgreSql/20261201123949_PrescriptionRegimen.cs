using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Operations.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class PrescriptionRegimen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PrescriptionRegimenRevision",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IntakeId = table.Column<Guid>(type: "uuid", nullable: false),
                    LineId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    ProtectedDocument = table.Column<byte[]>(type: "bytea", nullable: false),
                    ReviewOperationId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProtectedReview = table.Column<byte[]>(type: "bytea", nullable: true),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrescriptionRegimenRevision", x => x.Id);
                    table.CheckConstraint("CK_PrescriptionRegimenRevision_Positive", "\"Revision\" > 0");
                    table.ForeignKey(
                        name: "FK_PrescriptionRegimenRevision_PrescriptionIntake_TenantId_Int~",
                        columns: x => new { x.TenantId, x.IntakeId },
                        principalSchema: "operations",
                        principalTable: "PrescriptionIntake",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionRegimenRevision_TenantId_IntakeId_LineId_Revisi~",
                schema: "operations",
                table: "PrescriptionRegimenRevision",
                columns: new[] { "TenantId", "IntakeId", "LineId", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionRegimenRevision_TenantId_OperationId",
                schema: "operations",
                table: "PrescriptionRegimenRevision",
                columns: new[] { "TenantId", "OperationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionRegimenRevision_TenantId_ReviewOperationId",
                schema: "operations",
                table: "PrescriptionRegimenRevision",
                columns: new[] { "TenantId", "ReviewOperationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PrescriptionRegimenRevision",
                schema: "operations");
        }
    }
}
