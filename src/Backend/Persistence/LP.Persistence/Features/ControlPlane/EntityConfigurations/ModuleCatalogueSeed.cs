using LP.Domain.Features.ControlPlane.Modules.Entities;
using LP.Persistence.Features.IAM.Menus.Seeds;
using LP.Persistence.Features.IAM.Permissions.Seeds;
namespace LP.Persistence.Features.ControlPlane.EntityConfigurations;

internal static class ModuleCatalogueSeed
{
    public static IReadOnlyList<ModuleCatalogueEntry> Entries
    {
        get
        {
            var menus = MenuItemSeed.Items.Where(x => !x.Url.StartsWith("/control-panel", StringComparison.OrdinalIgnoreCase) && x.Placement != "ControlPanel").ToArray();
            var entries = menus.Select(x => new ModuleCatalogueEntry
            {
                Id = x.Id,
                Key = x.Key,
                ModuleKey = x.Url is "/admin/menus" or "/admin/access-catalog" or "/admin/iam" ? "iam" : x.RequiredModule ?? "core",
                Title = x.Key == "admin-menus" ? "Navigation" : x.Title,
                Kind = ModuleCatalogueKind.Page,
                Path = x.Url,
                Icon = x.Icon,
                Placement = x.Placement,
                ParentKey = x.ParentId is { } parent ? menus.FirstOrDefault(y => y.Id == parent)?.Key : null,
                DisplayOrder = x.DisplayOrder,
                ShowInNavigation = true,
                PermissionKeys = x.RequiredPermissionKey is { } permission ? [permission] : [],
                CreatedBy = "System",
                CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
            }).ToList();

            entries.AddRange(PermissionSeed.Items.Where(x => !x.Key.StartsWith("control_plane.", StringComparison.OrdinalIgnoreCase)).Select(x => new ModuleCatalogueEntry
            {
                Id = x.Id,
                Key = x.Key,
                Title = x.Description,
                Kind = ModuleCatalogueKind.Permission,
                ModuleKey = x.Context switch { "Operations" => "core", "Accounting" => "accounting", _ => x.Resource == "payments" ? "payments" : "iam" },
                ShowInNavigation = false,
                CreatedBy = "System",
                CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
            }));

            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-000000000024"), ModuleKey = "iam", Key = "support-access", Title = "Support access", Kind = ModuleCatalogueKind.Page, Path = "/admin/support", Placement = "AdminCenter", ParentKey = "admin-center", DisplayOrder = 90, Icon = "SupportAgent", PermissionKeys = ["support.approve"], CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-000000000023"), ModuleKey = "iam", Key = "support.approve", Title = "Approve and revoke customer support", Kind = ModuleCatalogueKind.Permission, ShowInNavigation = false, CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-000000000091"), ModuleKey = "core", Key = "work-tasks", Title = "Tasks", Kind = ModuleCatalogueKind.Page, Path = "/tasks", ShowInNavigation = false, CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-000000000021"), ModuleKey = "iam", Key = "iam-administrator", Title = "Tenant Administrator", Kind = ModuleCatalogueKind.RoleTemplate, ShowInNavigation = false, PermissionKeys = entries.Where(x => x.Kind == ModuleCatalogueKind.Permission && x.ModuleKey == "iam").Select(x => x.Key).ToArray(), CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-000000000022"), ModuleKey = "payments", Key = "payments-viewer", Title = "Payments Viewer", Kind = ModuleCatalogueKind.RoleTemplate, ShowInNavigation = false, PermissionKeys = ["payments.view"], CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry
            {
                Id = Guid.Parse("0194f701-0000-7000-8000-000000000004"),
                ModuleKey = "core",
                Key = "chain-administrator",
                Title = "Chain Administrator",
                Kind = ModuleCatalogueKind.RoleTemplate,
                ShowInNavigation = false,
                Version = 3,
                PermissionKeys = ["branches.view", "branches.manage", "tills.manage", "catalog.view", "catalog.manage", "catalog.approve", "stock.view", "stock.manage", "stock.approve", "stock.transfer", "stock.allocate", "stock.consume", "professional.access", "professional.view", "professional.manage", "professional.verify"],
                CreatedBy = "System",
                CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
            });

            entries.Add(new ModuleCatalogueEntry
            {
                Id = Guid.Parse("0194f705-0000-7000-8000-000000000030"),
                ModuleKey = "core",
                Key = "pharmacy-professional",
                Title = "Pharmacy Professional",
                Kind = ModuleCatalogueKind.RoleTemplate,
                ShowInNavigation = false,
                PermissionKeys = ["professional.access", "professional.approve", "professional.review", "professional.substitute", "professional.release", "professional.restricted"],
                CreatedBy = "System",
                CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
            });

            entries.Add(new ModuleCatalogueEntry
            {
                Id = Guid.Parse("0194f710-0000-7000-8000-000000000040"),
                ModuleKey = "accounting",
                Key = "accountant",
                Title = "Accountant",
                Kind = ModuleCatalogueKind.RoleTemplate,
                ShowInNavigation = false,
                // Version 2 adds payables (M13.4), version 3 cash and bank (M13.5), version 4 receivables (M13.6) and version 5
                // fixed assets (M13.8); applying the template again gives existing Accountant roles the new keys.
                Version = 5,
                PermissionKeys = ["accounting.view", "accounting.configure", "accounting.prepare_journals", "accounting.post_journals", "accounting.manage_periods",
                    "accounting.prepare_payables", "accounting.post_payables", "accounting.prepare_cash", "accounting.post_cash",
                    "accounting.prepare_receivables", "accounting.post_receivables", "accounting.prepare_assets", "accounting.post_assets"],
                CreatedBy = "System",
                CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
            });

            entries.Add(new ModuleCatalogueEntry
            {
                Id = Guid.Parse("0194f710-0000-7000-8000-000000000042"),
                ModuleKey = "accounting",
                Key = "payables-clerk",
                Title = "Payables clerk",
                Kind = ModuleCatalogueKind.RoleTemplate,
                ShowInNavigation = false,
                PermissionKeys = ["accounting.view", "accounting.prepare_payables"],
                CreatedBy = "System",
                CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
            });

            entries.Add(new ModuleCatalogueEntry
            {
                Id = Guid.Parse("0194f710-0000-7000-8000-000000000043"),
                ModuleKey = "accounting",
                Key = "cash-clerk",
                Title = "Cash and bank clerk",
                Kind = ModuleCatalogueKind.RoleTemplate,
                ShowInNavigation = false,
                PermissionKeys = ["accounting.view", "accounting.prepare_cash"],
                CreatedBy = "System",
                CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
            });

            entries.Add(new ModuleCatalogueEntry
            {
                Id = Guid.Parse("0194f710-0000-7000-8000-000000000044"),
                ModuleKey = "accounting",
                Key = "receivables-clerk",
                Title = "Receivables clerk",
                Kind = ModuleCatalogueKind.RoleTemplate,
                ShowInNavigation = false,
                PermissionKeys = ["accounting.view", "accounting.prepare_receivables"],
                CreatedBy = "System",
                CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
            });

            return entries;
        }
    }
}
