using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LP.Persistence.Features.ControlPlane.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class SignedStockAllocations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f701-0000-7000-8000-000000000004"),
                columns: new[] { "PermissionKeys", "Version" },
                values: new object[] { new[] { "branches.view", "branches.manage", "tills.manage", "catalog.view", "catalog.manage", "catalog.approve", "stock.view", "stock.manage", "stock.approve", "stock.transfer", "stock.allocate" }, 3 });

            migrationBuilder.InsertData(
                table: "ModuleCatalogue",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DisplayOrder", "FeatureFlag", "Icon", "IsActive", "Key", "Kind", "ModuleKey", "ParentKey", "Path", "PermissionKeys", "Placement", "RoleNames", "RowVersion", "ShowInNavigation", "Title", "UpdatedAt", "UpdatedBy", "Version" },
                values: new object[] { new Guid("0194f703-0000-7000-8000-000000000001"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "stock.allocate", 1, "core", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Issue and revoke bounded till stock allocations.", null, null, 1 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f703-0000-7000-8000-000000000001"));

            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f701-0000-7000-8000-000000000004"),
                columns: new[] { "PermissionKeys", "Version" },
                values: new object[] { new[] { "branches.view", "branches.manage", "tills.manage", "catalog.view", "catalog.manage", "catalog.approve", "stock.view", "stock.manage", "stock.approve", "stock.transfer" }, 2 });
        }
    }
}
