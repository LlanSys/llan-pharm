using System.Text.Json;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using LP.UI.Blazor.Features.Shared.Messaging;
namespace LP.UI.Blazor.Features.Operations.StockFoundation.Pages;

public partial class CatalogStock
{
    private IReadOnlyList<AuthorityWindowResponse> _windows = [];
    private IReadOnlyList<StockAllocationResponse> _allocations = [];
    private IReadOnlyList<AllocationTillResponse> _allocationTills = [];
    private StockSigningInfo? _signing;
    private IReadOnlyList<StockBudgetReturnResponse> _budgetReturns = [];
    private string _returnHandoff = "";
    private int _returnPage;
    private bool _moreReturns;
    private int _windowPage, _allocationPage, _tillPage;
    private bool _moreWindows, _moreAllocations, _moreTills;
    private Guid _allocationDevice, _allocationWindow, _allocationBatch;
    private Guid _windowOperation = Guid.CreateVersion7(), _allocationOperation = Guid.CreateVersion7();
    private int _windowMinutes = 720;
    private long _allocationQuantity;
    private string _windowReference = "", _allocationReference = "", _authorityReason = "";
    private string TillName(Guid id)
    {
        return _allocationTills.FirstOrDefault(x => x.Id == id)?.Name ?? "Till outside this page";
    }

    private async Task AuthorityAsync()
    {
        await StaffAsync();
        var info = await Api.GetAsync<StockSigningInfo>("authority/info");
        _signing = info.Data;
        var filter = _branchId == Guid.Empty ? "" : "&branchId=" + _branchId.ToString("D");
        var tills = await Api.ListAsync<AllocationTillResponse>("authority/tills", $"?page={_tillPage}" + filter);
        _allocationTills = tills.Data?.Items ?? [];
        _moreTills = tills.Data?.HasMore == true;
        var windows = await Api.ListAsync<AuthorityWindowResponse>("authority/windows", $"?page={_windowPage}");
        _windows = windows.Data?.Items ?? [];
        _moreWindows = windows.Data?.HasMore == true;
        var allocations = await Api.ListAsync<StockAllocationResponse>("authority/allocations", $"?page={_allocationPage}");
        _allocations = allocations.Data?.Items ?? [];
        _moreAllocations = allocations.Data?.HasMore == true;

        var returns = await Api.ListAsync<StockBudgetReturnResponse>("authority/unused-returns", $"?page={_returnPage}");
        _budgetReturns = returns.Data?.Items ?? [];
        _moreReturns = returns.Data?.HasMore == true;

        if (!info.IsSuccess || !tills.IsSuccess || !windows.IsSuccess || !allocations.IsSuccess || !returns.IsSuccess)
        {
            _message = "Could not load stock allocations. Refresh and check your access.";
        }
    }
    private async Task OpenWindowAsync()
    {
        if (await ChangeAsync("authority/windows", new OpenAuthorityWindowRequest(_windowOperation, _allocationDevice, _windowReference, _windowMinutes, _consumableWindow)))
        {
            _windowOperation = Guid.CreateVersion7();
        }
    }
    private async Task AllocateAsync()
    {
        if (await ChangeAsync("authority/allocations", new IssueStockAllocationRequest(_allocationOperation, _allocationWindow,
            _locationId, _allocationBatch, _allocationQuantity, _allocationReference)))
        {
            _allocationOperation = Guid.CreateVersion7();
        }
    }
    private async Task CompleteUnusedReturnAsync()
    {
        if (_returnHandoff.Length > 6000)
        {
            _message = "The return handoff is too long. Ask the till to prepare it again.";
            return;
        }

        try
        {
            var proof = JsonSerializer.Deserialize<UnusedBudgetReturnProof>(Convert.FromBase64String(_returnHandoff.Trim()), JsonSerializerOptions.Web);

            if (proof is null)
            {
                _message = "Paste the unused-budget handoff from the registered till.";
                return;
            }

            if (await ChangeAsync("authority/unused-returns", new CompleteUnusedBudgetReturnRequest(proof, _authorityReason)))
            {
                _returnHandoff = "";
                _message = "Unused budgets returned. Refresh the till to obtain the durable receipt; its old window remains frozen.";
            }
        }
        catch (Exception error) when (error is FormatException or JsonException)
        {
            // Handoffs contain proof material. Translate malformed input without logging it.
            _message = "The return handoff is invalid. Copy a fresh handoff from the registered till.";
        }
    }
    private async Task CloseWindowAsync(Guid id)
    {
        await ChangeAsync($"authority/windows/{id:D}/close-unused", new AuthorityReasonRequest(_authorityReason));
    }
    private async Task RevokeAllocationAsync(Guid id)
    {
        await ChangeAsync($"authority/allocations/{id:D}/revoke", new AuthorityReasonRequest(_authorityReason));
    }
}
