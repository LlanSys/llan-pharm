using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LP.Persistence.Features.ControlPlane.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class CashCatalogue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000040"),
                columns: new[] { "PermissionKeys", "Version" },
                values: new object[] { new[] { "accounting.view", "accounting.configure", "accounting.prepare_journals", "accounting.post_journals", "accounting.manage_periods", "accounting.prepare_payables", "accounting.post_payables", "accounting.prepare_cash", "accounting.post_cash" }, 3 });

            migrationBuilder.InsertData(
                table: "ModuleCatalogue",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DisplayOrder", "FeatureFlag", "Icon", "IsActive", "Key", "Kind", "ModuleKey", "ParentKey", "Path", "PermissionKeys", "Placement", "RoleNames", "RowVersion", "ShowInNavigation", "Title", "UpdatedAt", "UpdatedBy", "Version" },
                values: new object[,]
                {
                    { new Guid("0194f710-0000-7000-8000-000000000018"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "accounting.prepare_cash", 1, "accounting", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Import bank and M-Pesa statements, match them to the ledger, and prepare receipts, payments and transfers.", null, null, 1 },
                    { new Guid("0194f710-0000-7000-8000-000000000019"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "accounting.post_cash", 1, "accounting", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Post receipts, payments and transfers that another person prepared.", null, null, 1 },
                    { new Guid("0194f710-0000-7000-8000-000000000043"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "cash-clerk", 2, "accounting", null, "", new[] { "accounting.view", "accounting.prepare_cash" }, "Sidebar", new string[0], new byte[0], false, "Cash and bank clerk", null, null, 1 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000018"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000019"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000043"));

            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000040"),
                columns: new[] { "PermissionKeys", "Version" },
                values: new object[] { new[] { "accounting.view", "accounting.configure", "accounting.prepare_journals", "accounting.post_journals", "accounting.manage_periods", "accounting.prepare_payables", "accounting.post_payables" }, 2 });
        }
    }
}
