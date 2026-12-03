using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using LP.UI.Blazor.Components.Common;
using LP.UI.Blazor.Features.Shared.Messaging;
using MudBlazor;
namespace LP.UI.Blazor.Features.Operations.Enrollment.Pages;

public partial class BranchTills
{
    private bool CanAdminister => AuthSession.CurrentUser is { TwoFactorEnabled: true, HasMfaProof: true };

    private IReadOnlyList<BranchResponse> _branches = [];
    private IReadOnlyList<TillResponse> _tills = [];
    private IReadOnlyList<EnrollmentAuditResponse> _audit = [];
    private EnrollmentInvitationResponse? _invitation;
    private Guid _branchId;
    private bool _busy;
    private string? _message;
    private string _branchCode = "";
    private string _branchName = "";
    private string _tillName = "";
    private string _reason = "";
    private string PairingCode => _invitation is null ? "" : $"{_invitation.TenantId:D}.{_invitation.DeviceId:D}.{_invitation.Token}";

    protected override Task OnInitializedAsync()
    {
        return CanAdminister ? LoadAsync() : Task.CompletedTask;
    }
    private void ClearCode()
    {
        _invitation = null;
    }
    private bool Accept<T>(AppResponse<T> response)
    {
        if (!response.IsSuccess)
        {
            _message = UserMessageSanitizer.Normalize(response.Message, "The operation could not be completed. Refresh and try again.");
        }
        return response.IsSuccess;
    }
    private async Task LoadAsync()
    {
        _busy = true;
        _message = null;
        ClearCode();

        try
        {
            var result = await Enrollment.BranchesAsync();
            _branches = Accept(result) ? result.Data ?? [] : [];
            _branchId = _branches.Any(item => item.Id == _branchId) ? _branchId : _branches.FirstOrDefault()?.Id ?? Guid.Empty;
            await LoadDetailsAsync();
        }
        finally
        {
            _busy = false;
        }
    }
    private async Task LoadDetailsAsync()
    {
        _tills = [];
        _audit = [];

        if (_branchId != Guid.Empty && AuthSession.HasPermission("tills.manage"))
        {
            var result = await Enrollment.TillsAsync(_branchId);
            _tills = Accept(result) ? result.Data ?? [] : [];
            var audit = await Enrollment.AuditAsync();
            _audit = Accept(audit) ? audit.Data ?? [] : [];
        }
    }
    private async Task SelectBranchAsync(Guid value)
    {
        _busy = true;
        _message = null;
        ClearCode();
        _branchId = value;

        try { await LoadDetailsAsync(); }
        finally { _busy = false; }
    }
    private async Task CreateBranchAsync()
    {
        _busy = true;
        _message = null;

        try
        {
            var result = await Enrollment.CreateAsync(new CreateBranchRequest(_branchCode, _branchName));

            if (Accept(result))
            {
                _branchCode = _branchName = "";
                _branchId = result.Data!.Id;
                await LoadAsync();
            }
        }
        finally { _busy = false; }
    }
    private async Task IssueAsync()
    {
        _busy = true;
        _message = null;
        ClearCode();

        try
        {
            var result = await Enrollment.IssueAsync(new IssueEnrollmentRequest(_branchId, _tillName));

            if (Accept(result))
            {
                _invitation = result.Data;
                _tillName = "";
                await LoadDetailsAsync();
            }
        }
        finally { _busy = false; }
    }
    private async Task<bool> ConfirmAsync(string message)
    {
        var parameters = new DialogParameters<ConfirmDialog>
        {
            { dialog => dialog.Message, message }, { dialog => dialog.ConfirmText, "Confirm" }
        };

        var dialog = await Dialogs.ShowAsync<ConfirmDialog>("Confirm change", parameters);
        return await dialog.Result is { Canceled: false };
    }
    private async Task RevokeAsync(TillResponse till)
    {
        if (string.IsNullOrWhiteSpace(_reason)) { _message = "Enter a reason before revoking a till."; return; }

        if (!await ConfirmAsync($"Revoke {till.Name}? Its registration cannot be reactivated.")) { return; }
        _busy = true;

        try
        {
            if (Accept(await Enrollment.RevokeAsync(till.Id, new RevokeTillRequest(_reason))))
            {
                _reason = "";
                ClearCode();
                await LoadDetailsAsync();
            }
        }
        finally { _busy = false; }
    }
    private async Task DeactivateAsync()
    {
        if (!await ConfirmAsync("Deactivate this branch? New enrollment and enrollment retries will be blocked.")) { return; }
        _busy = true;

        try
        {
            if (Accept(await Enrollment.DeactivateAsync(_branchId))) { await LoadAsync(); }
        }
        finally { _busy = false; }
    }
}
