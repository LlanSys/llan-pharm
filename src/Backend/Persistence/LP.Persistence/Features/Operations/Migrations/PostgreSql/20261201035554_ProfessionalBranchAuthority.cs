using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.Operations.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class ProfessionalBranchAuthority : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BranchDutyAssignment",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Duty = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ValidUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    GrantedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    GrantedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RevokedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RevocationReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BranchDutyAssignment", x => x.Id);
                    table.UniqueConstraint("AK_BranchDutyAssignment_TenantId_BranchId_Id", x => new { x.TenantId, x.BranchId, x.Id });
                    table.UniqueConstraint("AK_BranchDutyAssignment_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_BranchDutyAssignment_0", "\"GrantedAt\" < \"ValidUntil\"");
                    table.ForeignKey(
                        name: "FK_BranchDutyAssignment_Branches_TenantId_BranchId",
                        columns: x => new { x.TenantId, x.BranchId },
                        principalSchema: "operations",
                        principalTable: "Branches",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BranchPracticePermit",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Premises = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Licence = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Category = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ValidFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ValidUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Evidence = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    VerifiedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    VerifiedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RevokedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RevocationReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BranchPracticePermit", x => x.Id);
                    table.UniqueConstraint("AK_BranchPracticePermit_TenantId_BranchId_Id", x => new { x.TenantId, x.BranchId, x.Id });
                    table.UniqueConstraint("AK_BranchPracticePermit_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_BranchPracticePermit_0", "\"ValidFrom\" < \"ValidUntil\" AND \"Revision\" > 0");
                    table.ForeignKey(
                        name: "FK_BranchPracticePermit_Branches_TenantId_BranchId",
                        columns: x => new { x.TenantId, x.BranchId },
                        principalSchema: "operations",
                        principalTable: "Branches",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProfessionalAccessAudit",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    Kind = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ActorId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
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
                    table.PrimaryKey("PK_ProfessionalAccessAudit", x => x.Id);
                    table.UniqueConstraint("AK_ProfessionalAccessAudit_TenantId_Id", x => new { x.TenantId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "ProfessionalIdentity",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Kind = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Registration = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RetiredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RetiredBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RetirementReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProfessionalIdentity", x => x.Id);
                    table.UniqueConstraint("AK_ProfessionalIdentity_TenantId_Id", x => new { x.TenantId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "ProfessionalCredential",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IdentityId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Licence = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ValidFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ValidUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Evidence = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    VerifiedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    VerifiedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RevokedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RevocationReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProfessionalCredential", x => x.Id);
                    table.UniqueConstraint("AK_ProfessionalCredential_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_ProfessionalCredential_0", "\"ValidFrom\" < \"ValidUntil\" AND \"Revision\" > 0");
                    table.ForeignKey(
                        name: "FK_ProfessionalCredential_ProfessionalIdentity_TenantId_Identi~",
                        columns: x => new { x.TenantId, x.IdentityId },
                        principalSchema: "operations",
                        principalTable: "ProfessionalIdentity",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProfessionalPolicy",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    Jurisdiction = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    ResponsibleActorId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PharmacistActions = table.Column<int>(type: "integer", nullable: false),
                    TechnologistActions = table.Column<int>(type: "integer", nullable: false),
                    ValidFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ValidUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Rules = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    Source = table.Column<string>(type: "character varying(3000)", maxLength: 3000, nullable: false),
                    PreparedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PreparedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ApprovedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ApprovalCredentialId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovalDutyId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovalPermitId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewEvidence = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RevokedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RevocationReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProfessionalPolicy", x => x.Id);
                    table.UniqueConstraint("AK_ProfessionalPolicy_TenantId_BranchId_Id", x => new { x.TenantId, x.BranchId, x.Id });
                    table.UniqueConstraint("AK_ProfessionalPolicy_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_ProfessionalPolicy_0", "\"ValidFrom\" < \"ValidUntil\" AND \"Version\" > 0 AND \"Jurisdiction\" = 'KE' AND \"PharmacistActions\" BETWEEN 0 AND 15 AND \"TechnologistActions\" BETWEEN 0 AND 15");
                    table.CheckConstraint("CK_ProfessionalPolicy_1", "(\"ApprovedAt\" IS NULL AND \"ApprovedBy\" IS NULL AND \"ApprovalCredentialId\" IS NULL AND \"ApprovalDutyId\" IS NULL AND \"ApprovalPermitId\" IS NULL AND \"ReviewEvidence\" IS NULL) OR (\"ApprovedAt\" IS NOT NULL AND \"ApprovedBy\" IS NOT NULL AND \"ApprovalCredentialId\" IS NOT NULL AND \"ApprovalDutyId\" IS NOT NULL AND \"ApprovalPermitId\" IS NOT NULL AND \"ReviewEvidence\" IS NOT NULL AND \"ApprovedBy\" <> \"PreparedBy\" AND \"ApprovedBy\" = \"ResponsibleActorId\")");
                    table.ForeignKey(
                        name: "FK_ProfessionalPolicy_BranchDutyAssignment_TenantId_BranchId_A~",
                        columns: x => new { x.TenantId, x.BranchId, x.ApprovalDutyId },
                        principalSchema: "operations",
                        principalTable: "BranchDutyAssignment",
                        principalColumns: new[] { "TenantId", "BranchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProfessionalPolicy_BranchPracticePermit_TenantId_BranchId_A~",
                        columns: x => new { x.TenantId, x.BranchId, x.ApprovalPermitId },
                        principalSchema: "operations",
                        principalTable: "BranchPracticePermit",
                        principalColumns: new[] { "TenantId", "BranchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProfessionalPolicy_Branches_TenantId_BranchId",
                        columns: x => new { x.TenantId, x.BranchId },
                        principalSchema: "operations",
                        principalTable: "Branches",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProfessionalPolicy_ProfessionalCredential_TenantId_Approval~",
                        columns: x => new { x.TenantId, x.ApprovalCredentialId },
                        principalSchema: "operations",
                        principalTable: "ProfessionalCredential",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BranchDutyAssignment_TenantId_BranchId_ActorId_Duty",
                schema: "operations",
                table: "BranchDutyAssignment",
                columns: new[] { "TenantId", "BranchId", "ActorId", "Duty" },
                unique: true,
                filter: "\"RevokedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BranchPracticePermit_TenantId_BranchId_Revision",
                schema: "operations",
                table: "BranchPracticePermit",
                columns: new[] { "TenantId", "BranchId", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BranchPracticePermit_TenantId_Premises",
                schema: "operations",
                table: "BranchPracticePermit",
                columns: new[] { "TenantId", "Premises" });

            migrationBuilder.CreateIndex(
                name: "IX_ProfessionalAccessAudit_TenantId_BranchId_OccurredAt_Id",
                schema: "operations",
                table: "ProfessionalAccessAudit",
                columns: new[] { "TenantId", "BranchId", "OccurredAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ProfessionalCredential_TenantId_IdentityId_Revision",
                schema: "operations",
                table: "ProfessionalCredential",
                columns: new[] { "TenantId", "IdentityId", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProfessionalIdentity_TenantId_ActorId_Kind",
                schema: "operations",
                table: "ProfessionalIdentity",
                columns: new[] { "TenantId", "ActorId", "Kind" },
                unique: true,
                filter: "\"RetiredAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProfessionalIdentity_TenantId_Kind_Registration",
                schema: "operations",
                table: "ProfessionalIdentity",
                columns: new[] { "TenantId", "Kind", "Registration" },
                unique: true,
                filter: "\"RetiredAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProfessionalPolicy_TenantId_ApprovalCredentialId",
                schema: "operations",
                table: "ProfessionalPolicy",
                columns: new[] { "TenantId", "ApprovalCredentialId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProfessionalPolicy_TenantId_BranchId_ApprovalDutyId",
                schema: "operations",
                table: "ProfessionalPolicy",
                columns: new[] { "TenantId", "BranchId", "ApprovalDutyId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProfessionalPolicy_TenantId_BranchId_ApprovalPermitId",
                schema: "operations",
                table: "ProfessionalPolicy",
                columns: new[] { "TenantId", "BranchId", "ApprovalPermitId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProfessionalPolicy_TenantId_BranchId_Version",
                schema: "operations",
                table: "ProfessionalPolicy",
                columns: new[] { "TenantId", "BranchId", "Version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProfessionalAccessAudit",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "ProfessionalPolicy",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "BranchDutyAssignment",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "BranchPracticePermit",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "ProfessionalCredential",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "ProfessionalIdentity",
                schema: "operations");
        }
    }
}
