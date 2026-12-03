using LP.SharedKernel.Features.Operations.StockJournal.Dtos;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.UI.Blazor.Features.Operations.StockFoundation.Pages;

public partial class CatalogStock
{
    private IReadOnlyList<OfflineStaffAssignmentResponse> _staffAssignments = [];
    private IReadOnlyList<JournalWindowResponse> _inventoryWindows = [];
    private Guid _staffOperation = Guid.CreateVersion7();
    private string _staffActor = "", _staffReason = "";
    private bool _consumableWindow, _moreStaff, _moreInventoryWindows;
    private int _staffPage, _inventoryWindowPage;
    private async Task StaffAsync()
    {
        var assignments = await Api.ListAsync<OfflineStaffAssignmentResponse>("authority/staff-assignments", $"?page={_staffPage}");
        _staffAssignments = assignments.Data?.Items ?? [];
        _moreStaff = assignments.Data?.HasMore == true;
        var windows = await Api.ListAsync<JournalWindowResponse>("authority/inventory-windows", $"?page={_inventoryWindowPage}");
        _inventoryWindows = windows.Data?.Items ?? [];
        _moreInventoryWindows = windows.Data?.HasMore == true;

        if (!assignments.IsSuccess || !windows.IsSuccess)
        {
            _message = "Staff assignments or inventory journals could not be refreshed.";
        }
    }
    private async Task AssignStaffAsync()
    {
        if (await ChangeAsync("authority/staff-assignments", new AssignOfflineStaffRequest(_staffOperation, _branchId, _staffActor.Trim(), _staffReason)))
        {
            _staffOperation = Guid.CreateVersion7();
            await StaffAsync();
        }
    }
    private async Task RevokeStaffAsync(Guid id)
    {
        if (await ChangeAsync($"authority/staff-assignments/{id:D}/revoke", new AuthorityReasonRequest(_staffReason)))
        {
            await StaffAsync();
        }
    }
}
