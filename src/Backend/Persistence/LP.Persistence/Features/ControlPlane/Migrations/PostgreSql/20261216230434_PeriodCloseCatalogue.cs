using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LP.Persistence.Features.ControlPlane.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class PeriodCloseCatalogue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "ModuleCatalogue",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DisplayOrder", "FeatureFlag", "Icon", "IsActive", "Key", "Kind", "ModuleKey", "ParentKey", "Path", "PermissionKeys", "Placement", "RoleNames", "RowVersion", "ShowInNavigation", "Title", "UpdatedAt", "UpdatedBy", "Version" },
                values: new object[,]
                {
                    { new Guid("0194f710-0000-7000-8000-00000000001c"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "accounting.override_close", 1, "accounting", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Close a period or year despite failed checks, with a recorded reason.", null, null, 1 },
                    { new Guid("0194f710-0000-7000-8000-00000000001d"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "accounting.close_year", 1, "accounting", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Close a fiscal year: move its profit to retained earnings and lock its periods for good.", null, null, 1 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-00000000001c"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-00000000001d"));
        }
    }
}
