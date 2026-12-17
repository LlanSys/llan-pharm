using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LP.Persistence.Features.ControlPlane.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class FixedAssetCatalogue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000040"),
                columns: new[] { "PermissionKeys", "Version" },
                values: new object[] { new[] { "accounting.view", "accounting.configure", "accounting.prepare_journals", "accounting.post_journals", "accounting.manage_periods", "accounting.prepare_payables", "accounting.post_payables", "accounting.prepare_cash", "accounting.post_cash", "accounting.prepare_receivables", "accounting.post_receivables", "accounting.prepare_assets", "accounting.post_assets" }, 5 });

            migrationBuilder.InsertData(
                table: "ModuleCatalogue",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DisplayOrder", "FeatureFlag", "Icon", "IsActive", "Key", "Kind", "ModuleKey", "ParentKey", "Path", "PermissionKeys", "Placement", "RoleNames", "RowVersion", "ShowInNavigation", "Title", "UpdatedAt", "UpdatedBy", "Version" },
                values: new object[,]
                {
                    { new Guid("0194f710-0000-7000-8000-00000000001e"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "accounting.prepare_assets", 1, "accounting", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Keep asset categories, and prepare fixed assets and their disposals.", null, null, 1 },
                    { new Guid("0194f710-0000-7000-8000-00000000001f"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "accounting.post_assets", 1, "accounting", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Approve fixed assets and post disposals that another person prepared, and run depreciation.", null, null, 1 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-00000000001e"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-00000000001f"));

            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000040"),
                columns: new[] { "PermissionKeys", "Version" },
                values: new object[] { new[] { "accounting.view", "accounting.configure", "accounting.prepare_journals", "accounting.post_journals", "accounting.manage_periods", "accounting.prepare_payables", "accounting.post_payables", "accounting.prepare_cash", "accounting.post_cash", "accounting.prepare_receivables", "accounting.post_receivables" }, 4 });
        }
    }
}
