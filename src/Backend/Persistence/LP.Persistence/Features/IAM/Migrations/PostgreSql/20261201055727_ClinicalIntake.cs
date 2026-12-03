using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LP.Persistence.Features.IAM.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class ClinicalIntake : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "MenuItems",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DeletedAt", "DeletedBy", "Description", "DisplayOrder", "Icon", "IsActive", "IsDeleted", "Key", "ParentId", "Placement", "RequiredModule", "RequiredPermissionKey", "RequiredPermissionKeys", "RequiredRoleNames", "RowVersion", "TenantId", "Title", "UpdatedAt", "UpdatedBy", "Url" },
                values: new object[] { new Guid("0194f706-0000-7000-8000-000000000012"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "Patient lookup and prescription intake drafts.", 6, "Badge", true, false, "clinical-intake", null, "Sidebar", "core", "clinical.view", new string[0], new string[0], new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), "Clinical Intake", null, null, "/operations/clinical-intake" });

            migrationBuilder.InsertData(
                table: "MenuRoutes",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DeletedAt", "DeletedBy", "Description", "IsActive", "IsDeleted", "Key", "Label", "PlacementKey", "RowVersion", "TenantId", "UpdatedAt", "UpdatedBy", "Url" },
                values: new object[] { new Guid("0194f706-0000-7000-8000-000000000013"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "Approved application route.", true, false, "clinical-intake", "Clinical Intake", "Sidebar", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null, "/operations/clinical-intake" });

            migrationBuilder.InsertData(
                table: "Permissions",
                columns: new[] { "Id", "Action", "Context", "CreatedAt", "CreatedBy", "DeletedAt", "DeletedBy", "Description", "IsActive", "IsDeleted", "Key", "ModuleKey", "Resource", "RowVersion", "TenantId", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { new Guid("0194f706-0000-7000-8000-000000000001"), "view", "Operations", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "Search minimal patient identity records in this chain.", true, false, "clinical.view", "core", "clinical", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0194f706-0000-7000-8000-000000000002"), "register", "Operations", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "Register a patient identity.", true, false, "clinical.register", "core", "clinical", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0194f706-0000-7000-8000-000000000003"), "merge", "Operations", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "Confirm a duplicate patient merge with retained history.", true, false, "clinical.merge", "core", "clinical", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0194f706-0000-7000-8000-000000000004"), "intake", "Operations", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "Read and record prescription intake drafts within a current professional branch duty.", true, false, "clinical.intake", "core", "clinical", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: new Guid("0194f706-0000-7000-8000-000000000012"));

            migrationBuilder.DeleteData(
                table: "MenuRoutes",
                keyColumn: "Id",
                keyValue: new Guid("0194f706-0000-7000-8000-000000000013"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("0194f706-0000-7000-8000-000000000001"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("0194f706-0000-7000-8000-000000000002"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("0194f706-0000-7000-8000-000000000003"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("0194f706-0000-7000-8000-000000000004"));
        }
    }
}
