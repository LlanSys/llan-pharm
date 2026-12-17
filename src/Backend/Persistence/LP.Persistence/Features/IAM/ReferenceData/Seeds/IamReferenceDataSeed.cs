using LP.Domain.Features.IAM.ReferenceData.Entities;

namespace LP.Persistence.Features.IAM.ReferenceData.Seeds;

internal static class IamReferenceDataSeed
{
    private static readonly DateTimeOffset SeedCreatedAt = new(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    private static readonly Guid SeedTenantId = new("0194f700-0000-7000-8000-000000000001");

    internal static IReadOnlyList<PermissionContext> PermissionContexts =>
    [
        CreateContext("0194f701-0000-7000-8000-000000000005", "Operations", "Pharmacy Operations", "Branches and till enrollment."),
        CreateContext("0194f710-0000-7000-8000-000000000001", "Accounting", "Accounting", "Books, general ledger, fiscal periods and ledger reports."),


        CreateContext("018fd81d-2c94-7ad0-a4a3-f1edb9d10103", "IAM", "Identity and Access", "Users, roles, permissions, sessions, and devices."),
        CreateContext("018fd81d-2c94-7ad0-a4a3-f1edb9d10104", "Platform", "Platform", "Cross-cutting platform configuration and navigation."),
        CreateContext("018fd81d-2c94-7ad0-a4a3-f1edb9d10106", "ControlPlane", "Control Plane", "Tenant approval and deployment administration."),
        CreateContext("018fd81d-2c94-7ad0-a4a3-f1edb9d10105", "Shared", "Shared", "Cross-cutting platform services and reusable capability showcases.")
    ];

    internal static IReadOnlyList<PermissionResource> PermissionResources =>
    [
        CreateResource("0194f710-0000-7000-8000-000000000002", "accounting", "Accounting", "Accounting", "Books, chart of accounts, journals and periods."),
        CreateResource("0194f706-0000-7000-8000-000000000011", "clinical", "Clinical Intake", "Operations", "Patient identity and branch prescription intake."),
        CreateResource("0194f705-0000-7000-8000-000000000011", "professional", "Professional Access", "Operations", "Professional eligibility and reviewed branch policy."),
        CreateResource("0194f702-0000-7000-8000-000000000008", "catalog", "Catalog", "Operations", "Chain catalog stewardship."),
        CreateResource("0194f702-0000-7000-8000-000000000009", "stock", "Stock", "Operations", "Owned stock and custody."),
        CreateResource("0194f701-0000-7000-8000-000000000006", "branches", "Branches", "Operations", "Chain branch structure."),
        CreateResource("0194f701-0000-7000-8000-000000000007", "tills", "Tills", "Operations", "Branch till enrollment."),



        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10204", "menus", "Menus", "Platform", "Navigation registry and menu visibility."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10205", "permissions", "Permissions", "IAM", "Permission catalog and assignment surface."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10206", "roles", "Roles", "IAM", "Role catalog and permission bundles."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10207", "users", "Users", "IAM", "Application user accounts."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10209", "control_plane", "Control Plane", "ControlPlane", "Tenant and stamp administration."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10208", "payments", "Payments", "Shared", "Payment checkout, status, and provider administration." )
    ];

    internal static IReadOnlyList<PermissionAction> PermissionActions =>
    [
        CreateAction("0194f710-0000-7000-8000-000000000020", "configure", "Configure", "Set up books, accounts and posting roles."),
        CreateAction("0194f710-0000-7000-8000-000000000021", "prepare_journals", "Prepare journals", "Prepare draft journals for another person to post."),
        CreateAction("0194f710-0000-7000-8000-000000000022", "post_journals", "Post journals", "Post or reverse journals prepared by another person."),
        CreateAction("0194f710-0000-7000-8000-000000000023", "manage_periods", "Manage periods", "Open fiscal years and close or reopen periods."),
        CreateAction("0194f710-0000-7000-8000-000000000024", "prepare_payables", "Prepare payables", "Keep supplier accounts and prepare supplier documents for another person to post."),
        CreateAction("0194f710-0000-7000-8000-000000000025", "post_payables", "Post payables", "Post supplier invoices, credit notes and payments prepared by another person."),
        CreateAction("0194f710-0000-7000-8000-000000000026", "prepare_cash", "Prepare cash", "Import and match statements, and prepare cash transactions for another person to post."),
        CreateAction("0194f710-0000-7000-8000-000000000027", "post_cash", "Post cash", "Post receipts, payments and transfers prepared by another person."),
        CreateAction("0194f710-0000-7000-8000-000000000028", "prepare_receivables", "Prepare receivables", "Keep customer accounts and prepare customer receipts for another person to post."),
        CreateAction("0194f710-0000-7000-8000-000000000029", "post_receivables", "Post receivables", "Post customer receipts, deposits and refunds prepared by another person."),
        CreateAction("0194f710-0000-7000-8000-00000000002a", "override_close", "Override close", "Close an accounting period despite failed checks, with a reason."),
        CreateAction("0194f710-0000-7000-8000-00000000002b", "close_year", "Close year", "Close a fiscal year and lock its periods for good."),
        CreateAction("0194f710-0000-7000-8000-00000000002c", "prepare_assets", "Prepare assets", "Prepare fixed assets and disposals for another person to approve."),
        CreateAction("0194f710-0000-7000-8000-00000000002d", "post_assets", "Post assets", "Approve fixed assets, post disposals prepared by another person, and run depreciation."),
        CreateAction("0194f709-0000-7000-8000-000000000020", "regimen", "Regimen", "Record and view scoped prescription regimens."),
        CreateAction("0194f708-0000-7000-8000-000000000020", "safety", "Safety", "Record and view prescription safety information."),
        CreateAction("0194f707-0000-7000-8000-000000000020", "evidence", "Evidence", "Access protected prescription attachments within a current branch duty."),
        CreateAction("0194f706-0000-7000-8000-000000000020", "register", "Register", "Register a patient identity."),
        CreateAction("0194f706-0000-7000-8000-000000000021", "merge", "Merge", "Link confirmed duplicate patient identities."),
        CreateAction("0194f706-0000-7000-8000-000000000022", "intake", "Intake", "Record branch prescription intake drafts."),
        CreateAction("0194f705-0000-7000-8000-000000000020", "access", "Access", "Professional access operation."),
        CreateAction("0194f705-0000-7000-8000-000000000021", "verify", "Verify", "Professional access operation."),
        CreateAction("0194f705-0000-7000-8000-000000000022", "approve", "Approve", "Professional access operation."),
        CreateAction("0194f705-0000-7000-8000-000000000023", "review", "Review", "Professional access operation."),
        CreateAction("0194f705-0000-7000-8000-000000000024", "substitute", "Substitute", "Professional access operation."),
        CreateAction("0194f705-0000-7000-8000-000000000025", "release", "Release", "Professional access operation."),
        CreateAction("0194f705-0000-7000-8000-000000000026", "restricted", "Restricted", "Professional access operation."),

        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10301", "view", "View", "Read and list records."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10302", "create", "Create", "Create new records."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10303", "edit", "Edit", "Update existing records."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10304", "delete", "Delete", "Soft-delete or remove records."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10305", "deactivate", "Deactivate", "Disable active records or accounts."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10306", "manage_permissions", "Manage permissions", "Assign or revoke permissions."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10307", "manage_roles", "Manage roles", "Assign or revoke roles."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10309", "manage", "Manage", "Manage a platform capability."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10308", "admin", "Administer", "Perform restricted provider administration actions.")
    ];

    internal static IReadOnlyList<MenuPlacement> MenuPlacements =>
    [
        CreatePlacement("018fd81d-2c94-7ad0-a4a3-f1edb9d10401", "Sidebar", "Sidebar", "Main application navigation."),
        CreatePlacement("018fd81d-2c94-7ad0-a4a3-f1edb9d10402", "AdminCenter", "Admin Center", "Administration landing tiles."),
        CreatePlacement("018fd81d-2c94-7ad0-a4a3-f1edb9d10403", "ControlPanel", "Control Panel", "Platform control plane tiles.")
    ];

    internal static IReadOnlyList<MenuIcon> MenuIcons =>
    [
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10501", "AccountTree", "Account tree"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10502", "AdminPanelSettings", "Admin panel"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10503", "AutoStories", "Story/book"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10504", "Badge", "Badge"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10505", "Business", "Business"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10506", "Dashboard", "Dashboard"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10507", "Devices", "Devices"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10508", "Group", "Group"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10509", "LockPerson", "Security lock"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10510", "Menu", "Generic menu"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10511", "MenuOpen", "Menu"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10512", "Settings", "Settings"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10513", "CreditCard", "Credit card"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10514", "Dns", "DNS/platform")
    ];

    internal static IReadOnlyList<MenuRoute> MenuRoutes =>
    [
        CreateRoute("0194f710-0000-7000-8000-000000000031", "accounting", "Accounting", "/accounting", "Sidebar"),
        CreateRoute("0194f706-0000-7000-8000-000000000013", "clinical-intake", "Clinical Intake", "/operations/clinical-intake", "Sidebar"),
        CreateRoute("0194f705-0000-7000-8000-000000000013", "professional-access", "Professional Access", "/operations/professional-access", "Sidebar"),
        CreateRoute("0194f704-0000-7000-8000-000000000010", "offline-staff-access", "Offline Staff Access", "/operations/offline-access", "Sidebar"),
        CreateRoute("0194f702-0000-7000-8000-000000000010", "catalog-stock", "Catalog & Stock", "/operations/stock", "Sidebar"),
        CreateRoute("0194f701-0000-7000-8000-000000000009", "branch-tills", "Branches & Tills", "/admin/branches", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10601", "dashboard", "Dashboard", "/dashboard", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10602", "admin-center", "Admin Center", "/admin", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10603", "solution-overview", "Solution Overview", "/overview", "Sidebar"),



        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10607", "admin-menus", "Menus", "/admin/menus", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10608", "admin-permissions", "Permissions", "/admin/permissions", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10609", "admin-roles", "Roles", "/admin/roles", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10610", "admin-settings", "Settings", "/admin/settings", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10611", "admin-user-devices", "User Devices", "/admin/user-devices", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10612", "admin-users", "Users", "/admin/users", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10613", "admin-access-catalog", "Access Catalog", "/admin/access-catalog", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10614", "features", "Features", "/features", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10615", "features-payments", "Payments", "/payments", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10616", "control-panel", "Control Panel", "/control-panel", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10617", "control-panel-tenants", "Tenants", "/control-panel/tenants", "ControlPanel"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10618", "control-panel-stamps", "Stamps", "/control-panel/stamps", "ControlPanel"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10619", "admin-org-settings", "Org Settings", "/admin/org-settings", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10620", "admin-iam", "Identity & Access", "/admin/iam", "AdminCenter")
    ];

    private static PermissionContext CreateContext(string id, string key, string label, string description)
    {
        var item = PermissionContext.Create(key, label, description, "System");
        item.Id = Guid.Parse(id);
        item.TenantId = SeedTenantId;
        item.CreatedAt = SeedCreatedAt;
        return item;
    }

    private static PermissionResource CreateResource(string id, string key, string label, string contextKey, string description)
    {
        var item = PermissionResource.Create(key, label, contextKey, description, "System");
        item.Id = Guid.Parse(id);
        item.TenantId = SeedTenantId;
        item.CreatedAt = SeedCreatedAt;
        return item;
    }

    private static PermissionAction CreateAction(string id, string key, string label, string description)
    {
        var item = PermissionAction.Create(key, label, description, "System");
        item.Id = Guid.Parse(id);
        item.TenantId = SeedTenantId;
        item.CreatedAt = SeedCreatedAt;
        return item;
    }

    private static MenuPlacement CreatePlacement(string id, string key, string label, string description)
    {
        var item = MenuPlacement.Create(key, label, description, "System");
        item.Id = Guid.Parse(id);
        item.TenantId = SeedTenantId;
        item.CreatedAt = SeedCreatedAt;
        return item;
    }

    private static MenuIcon CreateIcon(string id, string key, string label)
    {
        var item = MenuIcon.Create(key, label, "Approved MudBlazor icon key.", "System");
        item.Id = Guid.Parse(id);
        item.TenantId = SeedTenantId;
        item.CreatedAt = SeedCreatedAt;
        return item;
    }

    private static MenuRoute CreateRoute(string id, string key, string label, string url, string placementKey)
    {
        var item = MenuRoute.Create(key, label, url, placementKey, "Approved application route.", "System");
        item.Id = Guid.Parse(id);
        item.TenantId = SeedTenantId;
        item.CreatedAt = SeedCreatedAt;
        return item;
    }
}
