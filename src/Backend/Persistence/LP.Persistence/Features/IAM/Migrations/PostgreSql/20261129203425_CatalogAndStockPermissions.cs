using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LP.Persistence.Features.IAM.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class CatalogAndStockPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "MenuItems",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DeletedAt", "DeletedBy", "Description", "DisplayOrder", "Icon", "IsActive", "IsDeleted", "Key", "ParentId", "Placement", "RequiredModule", "RequiredPermissionKey", "RequiredPermissionKeys", "RequiredRoleNames", "RowVersion", "TenantId", "Title", "UpdatedAt", "UpdatedBy", "Url" },
                values: new object[] { new Guid("0194f702-0000-7000-8000-000000000011"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "Legal ownership, catalog and stock custody.", 3, "Inventory2", true, false, "catalog-stock", null, "Sidebar", "core", "stock.view", new string[0], new string[0], new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), "Catalog & Stock", null, null, "/operations/stock" });

            migrationBuilder.InsertData(
                table: "MenuRoutes",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DeletedAt", "DeletedBy", "Description", "IsActive", "IsDeleted", "Key", "Label", "PlacementKey", "RowVersion", "TenantId", "UpdatedAt", "UpdatedBy", "Url" },
                values: new object[] { new Guid("0194f702-0000-7000-8000-000000000010"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "Approved application route.", true, false, "catalog-stock", "Catalog & Stock", "Sidebar", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null, "/operations/stock" });

            migrationBuilder.InsertData(
                table: "PermissionResources",
                columns: new[] { "Id", "ContextKey", "CreatedAt", "CreatedBy", "DeletedAt", "DeletedBy", "Description", "IsActive", "IsDeleted", "Key", "Label", "RowVersion", "TenantId", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { new Guid("0194f702-0000-7000-8000-000000000008"), "Operations", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "Chain catalog stewardship.", true, false, "catalog", "Catalog", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0194f702-0000-7000-8000-000000000009"), "Operations", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "Owned stock and custody.", true, false, "stock", "Stock", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null }
                });

            migrationBuilder.InsertData(
                table: "Permissions",
                columns: new[] { "Id", "Action", "Context", "CreatedAt", "CreatedBy", "DeletedAt", "DeletedBy", "Description", "IsActive", "IsDeleted", "Key", "ModuleKey", "Resource", "RowVersion", "TenantId", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { new Guid("0194f702-0000-7000-8000-000000000001"), "view", "Operations", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "View the chain catalog.", true, false, "catalog.view", "core", "catalog", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0194f702-0000-7000-8000-000000000002"), "manage", "Operations", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "Draft local ingredients, formulations and products.", true, false, "catalog.manage", "core", "catalog", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0194f702-0000-7000-8000-000000000003"), "approve", "Operations", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "Review source evidence and approve catalog and pack definitions.", true, false, "catalog.approve", "core", "catalog", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0194f702-0000-7000-8000-000000000004"), "view", "Operations", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "View stock, custody and reconciliation across the chain.", true, false, "stock.view", "core", "stock", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0194f702-0000-7000-8000-000000000005"), "manage", "Operations", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "Prepare owned stock locations, batches and reviewed stock documents.", true, false, "stock.manage", "core", "stock", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0194f702-0000-7000-8000-000000000006"), "approve", "Operations", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "Approve stock postings, transfers and batch restrictions across the chain.", true, false, "stock.approve", "core", "stock", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0194f702-0000-7000-8000-000000000007"), "transfer", "Operations", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "Request, issue and receive transfers within one legal owner.", true, false, "stock.transfer", "core", "stock", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000011"));

            migrationBuilder.DeleteData(
                table: "MenuRoutes",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000010"));

            migrationBuilder.DeleteData(
                table: "PermissionResources",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000008"));

            migrationBuilder.DeleteData(
                table: "PermissionResources",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000009"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000001"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000002"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000003"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000004"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000005"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000006"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("0194f702-0000-7000-8000-000000000007"));
        }
    }
}
