using LP.Domain.Features.IAM.Permissions.Entities;

namespace LP.Persistence.Features.IAM.Permissions.Seeds;

internal static class PermissionSeed
{
    private static readonly DateTimeOffset SeedCreatedAt = new(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    private static readonly Guid SeedTenantId = new("0194f700-0000-7000-8000-000000000001");

    internal static IReadOnlyList<Permission> Items =>
    [
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10101", "IAM", "users", "view", "View application users."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10102", "IAM", "users", "create", "Create application users."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10103", "IAM", "users", "edit", "Update application users."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10104", "IAM", "users", "deactivate", "Deactivate application users."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10105", "IAM", "users", "manage_roles", "Manage user role assignments."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10106", "IAM", "users", "manage_permissions", "Manage direct user permissions."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10201", "IAM", "roles", "view", "View platform roles."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10202", "IAM", "roles", "create", "Create platform roles."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10203", "IAM", "roles", "edit", "Update platform roles."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10204", "IAM", "roles", "delete", "Delete platform roles."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10205", "IAM", "roles", "manage_permissions", "Manage role permission assignments."),












        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10601", "Platform", "menus", "view", "View menu catalog."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10602", "Platform", "menus", "create", "Create menu items."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10603", "Platform", "menus", "edit", "Update menu items."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10604", "Platform", "menus", "delete", "Delete menu items."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10701", "Shared", "payments", "view", "View payment history and provider readiness."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10702", "Shared", "payments", "create", "Initiate payment checkout flows."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10703", "Shared", "payments", "admin", "Manage M-Pesa payment administration actions."),
        Create("0194f700-0000-7000-8000-000000000092", "Shared", "tasks", "assign", "Assign operational tasks within this workspace."),
        Create("0194f701-0000-7000-8000-000000000001", "Operations", "branches", "view", "View chain branches."),
        Create("0194f701-0000-7000-8000-000000000002", "Operations", "branches", "manage", "Manage branches across this chain."),
        Create("0194f701-0000-7000-8000-000000000003", "Operations", "tills", "manage", "Issue and revoke branch till enrollment."),
        Create("0194f702-0000-7000-8000-000000000001", "Operations", "catalog", "view", "View the chain catalog."),
        Create("0194f702-0000-7000-8000-000000000002", "Operations", "catalog", "manage", "Draft local ingredients, formulations and products."),
        Create("0194f702-0000-7000-8000-000000000003", "Operations", "catalog", "approve", "Review source evidence and approve catalog and pack definitions."),
        Create("0194f702-0000-7000-8000-000000000004", "Operations", "stock", "view", "View stock, custody and reconciliation across the chain."),
        Create("0194f702-0000-7000-8000-000000000005", "Operations", "stock", "manage", "Prepare owned stock locations, batches and reviewed stock documents."),
        Create("0194f702-0000-7000-8000-000000000006", "Operations", "stock", "approve", "Approve stock postings, transfers and batch restrictions across the chain."),
        Create("0194f702-0000-7000-8000-000000000007", "Operations", "stock", "transfer", "Request, issue and receive transfers within one legal owner."),
        Create("0194f703-0000-7000-8000-000000000001", "Operations", "stock", "allocate", "Issue and revoke bounded till stock allocations."),
        Create("0194f704-0000-7000-8000-000000000001", "Operations", "stock", "consume", "Record authorized inventory use within assigned branch stock rights."),
        Create("0194f705-0000-7000-8000-000000000001", "Operations", "professional", "access", "Read your own professional evidence and branch duties."),
        Create("0194f705-0000-7000-8000-000000000002", "Operations", "professional", "view", "View retained professional, premises, policy and audit records across this chain."),
        Create("0194f705-0000-7000-8000-000000000003", "Operations", "professional", "manage", "Assign branch duties and prepare or revoke professional policy versions."),
        Create("0194f705-0000-7000-8000-000000000004", "Operations", "professional", "verify", "Independently record and revoke reviewed personal and premises licence evidence."),
        Create("0194f705-0000-7000-8000-000000000005", "Operations", "professional", "approve", "Approve your designated branch policy using your own current professional evidence."),
        Create("0194f705-0000-7000-8000-000000000006", "Operations", "professional", "review", "Check current professional eligibility for prescription review."),
        Create("0194f705-0000-7000-8000-000000000007", "Operations", "professional", "substitute", "Check current professional eligibility for substitution authorization."),
        Create("0194f705-0000-7000-8000-000000000008", "Operations", "professional", "release", "Check current professional eligibility for supply release."),
        Create("0194f705-0000-7000-8000-000000000009", "Operations", "professional", "restricted", "Check current professional eligibility for restricted supply."),
        Create("0194f706-0000-7000-8000-000000000001", "Operations", "clinical", "view", "Search minimal patient identity records in this chain."),
        Create("0194f706-0000-7000-8000-000000000002", "Operations", "clinical", "register", "Register a patient identity."),
        Create("0194f706-0000-7000-8000-000000000003", "Operations", "clinical", "merge", "Confirm a duplicate patient merge with retained history."),
        Create("0194f706-0000-7000-8000-000000000004", "Operations", "clinical", "intake", "Read and record prescription intake drafts within a current professional branch duty."),
        Create("0194f707-0000-7000-8000-000000000001", "Operations", "clinical", "evidence", "Manage protected prescription attachments and download clean files within an assigned branch."),
        Create("0194f708-0000-7000-8000-000000000001", "Operations", "clinical", "safety", "Record and view private prescription safety information within a current branch duty."),
        Create("0194f709-0000-7000-8000-000000000001", "Operations", "clinical", "regimen", "Record and view structured prescription regimens and quantity explanations within a current branch duty."),
        Create("0194f710-0000-7000-8000-000000000011", "Accounting", "accounting", "view", "View books, journals, periods and ledger reports."),
        Create("0194f710-0000-7000-8000-000000000012", "Accounting", "accounting", "configure", "Set up books, the chart of accounts and posting roles."),
        Create("0194f710-0000-7000-8000-000000000013", "Accounting", "accounting", "prepare_journals", "Prepare and discard draft manual and opening journals."),
        Create("0194f710-0000-7000-8000-000000000014", "Accounting", "accounting", "post_journals", "Post and reverse journals that another person prepared."),
        Create("0194f710-0000-7000-8000-000000000015", "Accounting", "accounting", "manage_periods", "Open fiscal years and close or reopen periods."),
        Create("0194f710-0000-7000-8000-000000000016", "Accounting", "accounting", "prepare_payables", "Keep supplier accounts and prepare supplier invoices, credit notes, payments and allocations."),
        Create("0194f710-0000-7000-8000-000000000017", "Accounting", "accounting", "post_payables", "Post supplier invoices, credit notes and payments that another person prepared."),
        Create("0194f710-0000-7000-8000-000000000018", "Accounting", "accounting", "prepare_cash", "Import bank and M-Pesa statements, match them to the ledger, and prepare receipts, payments and transfers."),
        Create("0194f710-0000-7000-8000-000000000019", "Accounting", "accounting", "post_cash", "Post receipts, payments and transfers that another person prepared."),
        Create("0194f710-0000-7000-8000-00000000001a", "Accounting", "accounting", "prepare_receivables", "Keep customer and scheme accounts, prepare customer receipts, deposits and refunds, and allocate them to invoices."),
        Create("0194f710-0000-7000-8000-00000000001b", "Accounting", "accounting", "post_receivables", "Post customer receipts, deposits and refunds that another person prepared."),
        Create("0194f710-0000-7000-8000-00000000001c", "Accounting", "accounting", "override_close", "Close a period or year despite failed checks, with a recorded reason."),
        Create("0194f710-0000-7000-8000-00000000001d", "Accounting", "accounting", "close_year", "Close a fiscal year: move its profit to retained earnings and lock its periods for good."),
        Create("0194f710-0000-7000-8000-00000000001e", "Accounting", "accounting", "prepare_assets", "Keep asset categories, and prepare fixed assets and their disposals."),
        Create("0194f710-0000-7000-8000-00000000001f", "Accounting", "accounting", "post_assets", "Approve fixed assets and post disposals that another person prepared, and run depreciation."),
        .. PlatformItems
    ];

    private static IReadOnlyList<Permission> PlatformItems =>
    [
        Create("0194f700-0000-7000-8000-000000000096", "IAM", "tenant-settings", "view", "View workspace organization settings."),
        Create("0194f700-0000-7000-8000-000000000097", "IAM", "tenant-settings", "create", "Create workspace organization settings."),
        Create("0194f700-0000-7000-8000-000000000098", "IAM", "tenant-settings", "update", "Update workspace organization settings."),
        Create("0194f700-0000-7000-8000-000000000099", "IAM", "tenant-settings", "delete", "Delete workspace organization settings."),
        Create("0194f700-0000-7000-8000-000000000094", "ControlPlane", "control_plane", "view_platform_staff", "View platform staff and their access history."),
        Create("0194f700-0000-7000-8000-000000000095", "ControlPlane", "control_plane", "manage_platform_staff", "Manage platform staff membership and operation grants."),
        Create("0194f700-0000-7000-8000-000000000093", "ControlPlane", "control_plane", "manage_tasks", "Assign platform operational tasks."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12001", "ControlPlane", "control_plane", "view_tenants", "Platform operation: view tenants."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12002", "ControlPlane", "control_plane", "create_tenants", "Platform operation: create tenants."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12003", "ControlPlane", "control_plane", "edit_tenants", "Platform operation: edit tenants."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12004", "ControlPlane", "control_plane", "manage_tenant_administrators", "Platform operation: manage tenant administrators."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12005", "ControlPlane", "control_plane", "manage_tenant_lifecycle", "Platform operation: manage tenant lifecycle."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12006", "ControlPlane", "control_plane", "manage_tenant_modules", "Platform operation: manage tenant modules."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12007", "ControlPlane", "control_plane", "migrate_tenants", "Platform operation: migrate tenants."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12008", "ControlPlane", "control_plane", "view_stamps", "Platform operation: view stamps."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12009", "ControlPlane", "control_plane", "manage_stamps", "Platform operation: manage stamps."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12010", "ControlPlane", "control_plane", "view_modules", "Platform operation: view modules."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12011", "ControlPlane", "control_plane", "manage_modules", "Platform operation: manage modules."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12012", "ControlPlane", "control_plane", "view_audit", "Platform operation: view audit."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12013", "ControlPlane", "control_plane", "view_support", "Platform operation: view support."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12014", "ControlPlane", "control_plane", "manage_support", "Platform operation: manage support."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12015", "ControlPlane", "control_plane", "enter_demo", "Platform operation: enter demo."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12016", "ControlPlane", "control_plane", "reset_demo", "Platform operation: reset demo."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12017", "ControlPlane", "control_plane", "view_kyc", "Platform operation: view kyc."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12018", "ControlPlane", "control_plane", "upload_kyc_documents", "Platform operation: upload kyc documents."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12019", "ControlPlane", "control_plane", "download_kyc_documents", "Platform operation: download kyc documents."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12020", "ControlPlane", "control_plane", "review_kyc_documents", "Platform operation: review kyc documents."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12021", "ControlPlane", "control_plane", "manage_kyc_submissions", "Platform operation: manage kyc submissions."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12022", "ControlPlane", "control_plane", "approve_kyc", "Platform operation: approve kyc."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12023", "ControlPlane", "control_plane", "manage_kyc_retention", "Platform operation: manage kyc retention."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12024", "ControlPlane", "control_plane", "manage_kyc_holds", "Platform operation: manage kyc holds."),
    ];

    private static Permission Create(string id, string context, string resource, string action, string description)
    {
        var permission = Permission.Create(context, resource, action, description, context == "ControlPlane" ? "00000000-0000-0000-0000-000000000001" : "System");
        permission.SetModule(context switch
        {
            "Operations" => "core",
            "Accounting" => "accounting",
            _ => resource == "payments" ? "payments" : "iam"
        });

        permission.Id = Guid.Parse(id);
        permission.TenantId = SeedTenantId;
        permission.CreatedAt = SeedCreatedAt;
        return permission;
    }
}
