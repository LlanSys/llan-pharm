using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LP.Persistence.Features.ControlPlane.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class ProfessionalBranchAuthority : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f701-0000-7000-8000-000000000004"),
                column: "PermissionKeys",
                value: new[] { "branches.view", "branches.manage", "tills.manage", "catalog.view", "catalog.manage", "catalog.approve", "stock.view", "stock.manage", "stock.approve", "stock.transfer", "stock.allocate", "stock.consume", "professional.access", "professional.view", "professional.manage", "professional.verify" });

            migrationBuilder.InsertData(
                table: "ModuleCatalogue",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DisplayOrder", "FeatureFlag", "Icon", "IsActive", "Key", "Kind", "ModuleKey", "ParentKey", "Path", "PermissionKeys", "Placement", "RoleNames", "RowVersion", "ShowInNavigation", "Title", "UpdatedAt", "UpdatedBy", "Version" },
                values: new object[,]
                {
                    { new Guid("0194f705-0000-7000-8000-000000000001"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "professional.access", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Read your own professional evidence and branch duties.", null, null, 1 },
                    { new Guid("0194f705-0000-7000-8000-000000000002"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "professional.view", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "View retained professional, premises, policy and audit records across this chain.", null, null, 1 },
                    { new Guid("0194f705-0000-7000-8000-000000000003"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "professional.manage", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Assign branch duties and prepare or revoke professional policy versions.", null, null, 1 },
                    { new Guid("0194f705-0000-7000-8000-000000000004"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "professional.verify", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Independently record and revoke reviewed personal and premises licence evidence.", null, null, 1 },
                    { new Guid("0194f705-0000-7000-8000-000000000005"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "professional.approve", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Approve your designated branch policy using your own current professional evidence.", null, null, 1 },
                    { new Guid("0194f705-0000-7000-8000-000000000006"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "professional.review", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Check current professional eligibility for prescription review.", null, null, 1 },
                    { new Guid("0194f705-0000-7000-8000-000000000007"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "professional.substitute", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Check current professional eligibility for substitution authorization.", null, null, 1 },
                    { new Guid("0194f705-0000-7000-8000-000000000008"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "professional.release", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Check current professional eligibility for supply release.", null, null, 1 },
                    { new Guid("0194f705-0000-7000-8000-000000000009"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "professional.restricted", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Check current professional eligibility for restricted supply.", null, null, 1 },
                    { new Guid("0194f705-0000-7000-8000-000000000012"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 5, null, "Badge", true, "professional-access", 0, "core", null, "/operations/professional-access", new[] { "professional.access" }, "Sidebar", new string[0], new byte[0], true, "Professional Access", null, null, 1 },
                    { new Guid("0194f705-0000-7000-8000-000000000030"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "pharmacy-professional", 2, "core", null, "", new[] { "professional.access", "professional.approve", "professional.review", "professional.substitute", "professional.release", "professional.restricted" }, "Sidebar", new string[0], new byte[0], false, "Pharmacy Professional", null, null, 1 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f705-0000-7000-8000-000000000001"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f705-0000-7000-8000-000000000002"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f705-0000-7000-8000-000000000003"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f705-0000-7000-8000-000000000004"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f705-0000-7000-8000-000000000005"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f705-0000-7000-8000-000000000006"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f705-0000-7000-8000-000000000007"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f705-0000-7000-8000-000000000008"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f705-0000-7000-8000-000000000009"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f705-0000-7000-8000-000000000012"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f705-0000-7000-8000-000000000030"));

            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f701-0000-7000-8000-000000000004"),
                column: "PermissionKeys",
                value: new[] { "branches.view", "branches.manage", "tills.manage", "catalog.view", "catalog.manage", "catalog.approve", "stock.view", "stock.manage", "stock.approve", "stock.transfer", "stock.allocate", "stock.consume" });
        }
    }
}
