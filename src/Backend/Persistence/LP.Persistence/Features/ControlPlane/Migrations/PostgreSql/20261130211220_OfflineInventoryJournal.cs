using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LP.Persistence.Features.ControlPlane.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class OfflineInventoryJournal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f701-0000-7000-8000-000000000004"),
                column: "PermissionKeys",
                value: new[] { "branches.view", "branches.manage", "tills.manage", "catalog.view", "catalog.manage", "catalog.approve", "stock.view", "stock.manage", "stock.approve", "stock.transfer", "stock.allocate", "stock.consume" });

            migrationBuilder.InsertData(
                table: "ModuleCatalogue",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DisplayOrder", "FeatureFlag", "Icon", "IsActive", "Key", "Kind", "ModuleKey", "ParentKey", "Path", "PermissionKeys", "Placement", "RoleNames", "RowVersion", "ShowInNavigation", "Title", "UpdatedAt", "UpdatedBy", "Version" },
                values: new object[,]
                {
                    { new Guid("0194f704-0000-7000-8000-000000000001"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "stock.consume", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Record authorized inventory use within assigned branch stock rights.", null, null, 1 },
                    { new Guid("0194f704-0000-7000-8000-000000000011"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 4, null, "Key", true, "offline-staff-access", 0, "core", null, "/operations/offline-access", new[] { "stock.consume" }, "Sidebar", new string[0], new byte[0], true, "Offline Staff Access", null, null, 1 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f704-0000-7000-8000-000000000001"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f704-0000-7000-8000-000000000011"));

            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f701-0000-7000-8000-000000000004"),
                column: "PermissionKeys",
                value: new[] { "branches.view", "branches.manage", "tills.manage", "catalog.view", "catalog.manage", "catalog.approve", "stock.view", "stock.manage", "stock.approve", "stock.transfer", "stock.allocate" });
        }
    }
}
