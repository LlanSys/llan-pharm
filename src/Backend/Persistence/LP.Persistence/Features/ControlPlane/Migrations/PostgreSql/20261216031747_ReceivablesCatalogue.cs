using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LP.Persistence.Features.ControlPlane.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class ReceivablesCatalogue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000040"),
                columns: new[] { "PermissionKeys", "Version" },
                values: new object[] { new[] { "accounting.view", "accounting.configure", "accounting.prepare_journals", "accounting.post_journals", "accounting.manage_periods", "accounting.prepare_payables", "accounting.post_payables", "accounting.prepare_cash", "accounting.post_cash", "accounting.prepare_receivables", "accounting.post_receivables" }, 4 });

            migrationBuilder.InsertData(
                table: "ModuleCatalogue",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DisplayOrder", "FeatureFlag", "Icon", "IsActive", "Key", "Kind", "ModuleKey", "ParentKey", "Path", "PermissionKeys", "Placement", "RoleNames", "RowVersion", "ShowInNavigation", "Title", "UpdatedAt", "UpdatedBy", "Version" },
                values: new object[,]
                {
                    { new Guid("0194f710-0000-7000-8000-00000000001a"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "accounting.prepare_receivables", 1, "accounting", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Keep customer and scheme accounts, prepare customer receipts, deposits and refunds, and allocate them to invoices.", null, null, 1 },
                    { new Guid("0194f710-0000-7000-8000-00000000001b"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "accounting.post_receivables", 1, "accounting", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Post customer receipts, deposits and refunds that another person prepared.", null, null, 1 },
                    { new Guid("0194f710-0000-7000-8000-000000000044"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "receivables-clerk", 2, "accounting", null, "", new[] { "accounting.view", "accounting.prepare_receivables" }, "Sidebar", new string[0], new byte[0], false, "Receivables clerk", null, null, 1 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-00000000001a"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-00000000001b"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000044"));

            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f710-0000-7000-8000-000000000040"),
                columns: new[] { "PermissionKeys", "Version" },
                values: new object[] { new[] { "accounting.view", "accounting.configure", "accounting.prepare_journals", "accounting.post_journals", "accounting.manage_periods", "accounting.prepare_payables", "accounting.post_payables", "accounting.prepare_cash", "accounting.post_cash" }, 3 });
        }
    }
}
