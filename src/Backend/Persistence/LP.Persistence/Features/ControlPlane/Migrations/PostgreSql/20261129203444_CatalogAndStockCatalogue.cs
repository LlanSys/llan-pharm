using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LP.Persistence.Features.ControlPlane.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class CatalogAndStockCatalogue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f701-0000-7000-8000-000000000004"),
                columns: new[] { "PermissionKeys", "Version" },
                values: new object[] { new[] { "branches.view", "branches.manage", "tills.manage", "catalog.view", "catalog.manage", "catalog.approve", "stock.view", "stock.manage", "stock.approve", "stock.transfer" }, 2 });

            migrationBuilder.InsertData(
                table: "ModuleCatalogue",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DisplayOrder", "FeatureFlag", "Icon", "IsActive", "Key", "Kind", "ModuleKey", "ParentKey", "Path", "PermissionKeys", "Placement", "RoleNames", "RowVersion", "ShowInNavigation", "Title", "UpdatedAt", "UpdatedBy", "Version" },
                values: new object[,]
                {
                    { new Guid("0194f702-0000-7000-8000-000000000001"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "catalog.view", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "View the chain catalog.", null, null, 1 },
                    { new Guid("0194f702-0000-7000-8000-000000000002"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "catalog.manage", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Draft local ingredients, formulations and products.", null, null, 1 },
                    { new Guid("0194f702-0000-7000-8000-000000000003"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "catalog.approve", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Review source evidence and approve catalog and pack definitions.", null, null, 1 },
                    { new Guid("0194f702-0000-7000-8000-000000000004"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "stock.view", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "View stock, custody and reconciliation across the chain.", null, null, 1 },
                    { new Guid("0194f702-0000-7000-8000-000000000005"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "stock.manage", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Prepare owned stock locations, batches and reviewed stock documents.", null, null, 1 },
                    { new Guid("0194f702-0000-7000-8000-000000000006"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "stock.approve", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Approve stock postings, transfers and batch restrictions across the chain.", null, null, 1 },
                    { new Guid("0194f702-0000-7000-8000-000000000007"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "stock.transfer", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Request, issue and receive transfers within one legal owner.", null, null, 1 },
                    { new Guid("0194f702-0000-7000-8000-000000000011"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 3, null, "Inventory2", true, "catalog-stock", 0, "core", null, "/operations/stock", new[] { "stock.view" }, "Sidebar", new string[0], new byte[0], true, "Catalog & Stock", null, null, 1 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000001"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000002"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000003"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000004"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000005"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000006"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000007"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000011"));

            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f701-0000-7000-8000-000000000004"),
                columns: new[] { "PermissionKeys", "Version" },
                values: new object[] { new[] { "branches.view", "branches.manage", "tills.manage" }, 1 });
        }
    }
}
