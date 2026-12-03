using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Operations.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class PrescriptionRelease : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_PrescriptionRegimenRevision_TenantId_IntakeId_LineId_Id",
                schema: "operations",
                table: "PrescriptionRegimenRevision",
                columns: new[] { "TenantId", "IntakeId", "LineId", "Id" });

            migrationBuilder.CreateTable(
                name: "PrescriptionReleaseDecision",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IntakeId = table.Column<Guid>(type: "uuid", nullable: false),
                    LineId = table.Column<Guid>(type: "uuid", nullable: false),
                    RegimenRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    ProtectedDecision = table.Column<byte[]>(type: "bytea", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrescriptionReleaseDecision", x => x.Id);
                    table.CheckConstraint("CK_PrescriptionReleaseDecision_Quantity", "\"Sequence\" > 0 AND \"Quantity\" BETWEEN 0 AND 1000000");
                    table.ForeignKey(
                        name: "FK_PrescriptionReleaseDecision_PrescriptionRegimenRevision_Ten~",
                        columns: x => new { x.TenantId, x.IntakeId, x.LineId, x.RegimenRevisionId },
                        principalSchema: "operations",
                        principalTable: "PrescriptionRegimenRevision",
                        principalColumns: new[] { "TenantId", "IntakeId", "LineId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PrescriptionSupplyRule",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    PolicyId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    FormulationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceVersion = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Classification = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AllowPartial = table.Column<bool>(type: "boolean", nullable: false),
                    EvidenceReference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrescriptionSupplyRule", x => x.Id);
                    table.CheckConstraint("CK_PrescriptionSupplyRule_Scope", "\"Revision\" > 0 AND (\"Classification\" = 'Routine' OR (\"Classification\" IN ('Restricted', 'Excluded') AND NOT \"AllowPartial\"))");
                    table.ForeignKey(
                        name: "FK_PrescriptionSupplyRule_ProfessionalPolicy_TenantId_BranchId~",
                        columns: x => new { x.TenantId, x.BranchId, x.PolicyId },
                        principalSchema: "operations",
                        principalTable: "ProfessionalPolicy",
                        principalColumns: new[] { "TenantId", "BranchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionReleaseDecision_TenantId_IntakeId_LineId_Regime~",
                schema: "operations",
                table: "PrescriptionReleaseDecision",
                columns: new[] { "TenantId", "IntakeId", "LineId", "RegimenRevisionId" });

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionReleaseDecision_TenantId_IntakeId_LineId_Sequen~",
                schema: "operations",
                table: "PrescriptionReleaseDecision",
                columns: new[] { "TenantId", "IntakeId", "LineId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionReleaseDecision_TenantId_OperationId",
                schema: "operations",
                table: "PrescriptionReleaseDecision",
                columns: new[] { "TenantId", "OperationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionSupplyRule_TenantId_BranchId_PolicyId",
                schema: "operations",
                table: "PrescriptionSupplyRule",
                columns: new[] { "TenantId", "BranchId", "PolicyId" });

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionSupplyRule_TenantId_OperationId",
                schema: "operations",
                table: "PrescriptionSupplyRule",
                columns: new[] { "TenantId", "OperationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionSupplyRule_TenantId_PolicyId_ProductId_Revision",
                schema: "operations",
                table: "PrescriptionSupplyRule",
                columns: new[] { "TenantId", "PolicyId", "ProductId", "Revision" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PrescriptionReleaseDecision",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "PrescriptionSupplyRule",
                schema: "operations");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_PrescriptionRegimenRevision_TenantId_IntakeId_LineId_Id",
                schema: "operations",
                table: "PrescriptionRegimenRevision");
        }
    }
}
