using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LP.Persistence.Features.ControlPlane.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AccountingModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "ModuleCatalogue",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DisplayOrder", "FeatureFlag", "Icon", "IsActive", "Key", "Kind", "ModuleKey", "ParentKey", "Path", "PermissionKeys", "Placement", "RoleNames", "RowVersion", "ShowInNavigation", "Title", "UpdatedAt", "UpdatedBy", "Version" },
                values: new object[,]
                {
                    { new Guid("0194f710-0000-7000-8000-000000000011"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "accounting.view", 1, "accounting", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "View books, journals, periods and ledger reports.", null, null, 1 },
                    { new Guid("0194f710-0000-7000-8000-000000000012"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "accounting.configure", 1, "accounting", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Set up books, the chart of accounts and posting roles.", null, null, 1 },
                    { new Guid("0194f710-0000-7000-8000-000000000013"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "accounting.prepare_journals", 1, "accounting", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Prepare and discard draft manual and opening journals.", null, null, 1 },
                    { new Guid("0194f710-0000-7000-8000-000000000014"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "accounting.post_journals", 1, "accounting", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Post and reverse journals that another person prepared.", null, null, 1 },
                    { new Guid("0194f710-0000-7000-8000-000000000015"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "accounting.manage_periods", 1, "accounting", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Open fiscal years and close or reopen periods.", null, null, 1 },
                    { new Guid("0194f710-0000-7000-8000-000000000030"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 7, null, "AccountBalance", true, "accounting", 0, "accounting", null, "/accounting", new[] { "accounting.view" }, "Sidebar", new string[0], new byte[0], true, "Accounting", null, null, 1 },
                    { new Guid("0194f710-0000-7000-8000-000000000040"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "accountant", 2, "accounting", null, "", new[] { "accounting.view", "accounting.configure", "accounting.prepare_journals", "accounting.post_journals", "accounting.manage_periods" }, "Sidebar", new string[0], new byte[0], false, "Accountant", null, null, 1 }
                });

            migrationBuilder.InsertData(
                table: "ModuleDefinitions",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DependencyKeys", "Description", "IsActive", "IsRetired", "Key", "Name", "RowVersion", "UpdatedAt", "UpdatedBy" },
                values: new object[] { new Guid("0194f710-0000-7000-8000-000000000041"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", new[] { "core" }, "Books, general ledger, fiscal periods and ledger reports.", true, false, "Accounting", "Accounting", new byte[0], null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000011"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000012"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000013"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000014"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000015"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000030"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000040"));

            migrationBuilder.DeleteData(
                table: "ModuleDefinitions",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000041"));
        }
    }
}
