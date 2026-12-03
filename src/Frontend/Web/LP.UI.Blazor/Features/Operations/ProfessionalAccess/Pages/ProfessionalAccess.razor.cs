using System.Globalization;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
using LP.UI.Blazor.Features.Shared.Messaging;
namespace LP.UI.Blazor.Features.Operations.ProfessionalAccess.Pages;

public partial class ProfessionalAccess
{
    private bool _busy;
    private string? _message;
    private readonly CancellationTokenSource _stop = new();
    private readonly Dictionary<string, int> _pages = [];
    private readonly Dictionary<string, bool> _more = [];
    private readonly Dictionary<string, Guid> _retryIds = [];
    private IReadOnlyList<ProfessionalCredentialResponse> _mine = [], _credentials = [];
    private IReadOnlyList<BranchDutyResponse> _myDuties = [], _duties = [];
    private IReadOnlyList<BranchPermitResponse> _permits = [];
    private IReadOnlyList<ProfessionalPolicyResponse> _policies = [], _myPolicies = [];
    private IReadOnlyList<ProfessionalAuditResponse> _audit = [];
    private IReadOnlyList<OwnedBranchResponse> _branches = [];
    private ProfessionalAccessDecision? _decision;
    private Guid _branchId, _myBranchId, _approvalCredential;
    private Guid _credentialOperation = Guid.CreateVersion7(), _dutyOperation = Guid.CreateVersion7(), _permitOperation = Guid.CreateVersion7(), _policyOperation = Guid.CreateVersion7();
    private string _subject = "", _kind = "Pharmacist", _registration = "", _licence = "", _evidence = "", _duty = "Professional", _reason = "", _premises = "", _category = "", _responsible = "", _rules = "", _source = "", _reviewEvidence = "", _assessAction = "review";
    private DateTime? _validFrom, _validUntil;
    private int _version = 1;
    private readonly bool[] _pharmacist = new bool[4], _technologist = new bool[4];
    private static readonly (string Key, string Label)[] Actions = [("review", "Review Prescriptions"), ("substitute", "Authorize Substitution"), ("release", "Release Supply"), ("restricted", "Restricted Supply")];
    private bool Ready => AuthSession.CurrentUser is { TwoFactorEnabled: true, HasMfaProof: true };
    private bool Can(string action)
    {
        return AuthSession.HasPermission("professional." + action);
    }

    private int Number(string resource)
    {
        return _pages.GetValueOrDefault(resource);
    }

    private static string Utc(DateTimeOffset value)
    {
        return value.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
    }

    private static string PolicyState(ProfessionalPolicyResponse policy, DateTimeOffset now)
    {
        return policy.RevokedAt.HasValue ? "Revoked" : !policy.ApprovedAt.HasValue ? "Draft - Review Required" : policy.ValidFrom > now ? "Scheduled" : policy.ValidUntil <= now ? "Expired" : "Approved - Check Current Evidence";
    }

    private string BranchName(Guid id)
    {
        return _branches.FirstOrDefault(x => x.Id == id)?.Name ?? _myDuties.FirstOrDefault(x => x.BranchId == id)?.BranchName ?? id.ToString("D");
    }

    protected override async Task OnInitializedAsync()
    {
        if (Ready)
        {
            await RefreshAsync();
        }
    }
    private async Task<IReadOnlyList<T>> ReadAsync<T>(string resource)
    {
        var response = await Api.ListAsync<T>(resource, Number(resource), _stop.Token);

        if (!response.IsSuccess || response.Data is null)
        {
            _more[resource] = false;
            _message = UserMessageSanitizer.Normalize(response.Message, "Professional records could not refresh. Keep unsent inputs and retry.");
            return [];
        }
        _more[resource] = response.Data.HasMore;
        return response.Data.Items;
    }
    private async Task LoadAsync()
    {
        _mine = await ReadAsync<ProfessionalCredentialResponse>("my-credentials");
        _myDuties = await ReadAsync<BranchDutyResponse>("my-duties");
        _myPolicies = await ReadAsync<ProfessionalPolicyResponse>("my-policies");

        if (Can("view"))
        {
            _branches = await ReadAsync<OwnedBranchResponse>("branches");
            _credentials = await ReadAsync<ProfessionalCredentialResponse>("credentials");
            _duties = await ReadAsync<BranchDutyResponse>("duties");
            _permits = await ReadAsync<BranchPermitResponse>("premises");
            _policies = await ReadAsync<ProfessionalPolicyResponse>("policies");
            _audit = await ReadAsync<ProfessionalAuditResponse>("audit");
        }
    }
    private async Task RefreshAsync()
    {
        if (_busy || !Ready)
        {
            return;
        }

        _busy = true;
        _message = null;

        try
        {
            await LoadAsync();
        }
        finally { _busy = false; }
    }
    private async Task MoveAsync(string resource, int delta)
    {
        if (_busy)
        {
            return;
        }

        _pages[resource] = Math.Max(0, Number(resource) + delta);
        await RefreshAsync();
    }
    private bool Dates()
    {
        if (!_validFrom.HasValue || !_validUntil.HasValue || _validFrom >= _validUntil)
        {
            _message = "Enter the reviewed start and exclusive end time in UTC.";
            return false;
        }
        return true;
    }
    private DateTimeOffset From => new(DateTime.SpecifyKind(_validFrom!.Value, DateTimeKind.Utc));
    private DateTimeOffset Until => new(DateTime.SpecifyKind(_validUntil!.Value, DateTimeKind.Utc));
    private async Task<bool> ChangeAsync<T>(string resource, T request)
    {
        if (_busy || !Ready)
        {
            return false;
        }

        _busy = true;
        _message = null;

        try
        {
            var response = await Api.WriteAsync(resource, request, _stop.Token);

            if (!response.IsSuccess)
            {
                _message = UserMessageSanitizer.Normalize(response.Message, "The operation did not complete. Retry the same unchanged input after a lost reply.");
                return false;
            }
            _decision = null;
            _message = "The operation is recorded. Refresh current authority before further professional work.";
            await LoadAsync();
            return true;
        }
        finally { _busy = false; }
    }
    private async Task CredentialAsync()
    {
        if (!Dates())
        {
            return;
        }

        if (await ChangeAsync("credentials", new RecordProfessionalCredentialRequest(_credentialOperation, _subject.Trim(), _kind, _registration, _licence, From, Until, _evidence)))
        {
            _credentialOperation = Guid.CreateVersion7();
        }
    }
    private async Task DutyAsync()
    {
        if (!_validUntil.HasValue)
        {
            _message = "Enter the branch duty expiry in UTC.";
            return;
        }

        if (await ChangeAsync("duties", new AssignBranchDutyRequest(_dutyOperation, _branchId, _subject.Trim(), _duty, Until, _reason)))
        {
            _dutyOperation = Guid.CreateVersion7();
        }
    }
    private async Task PermitAsync()
    {
        if (!Dates())
        {
            return;
        }

        if (await ChangeAsync("premises", new RecordBranchPermitRequest(_permitOperation, _branchId, _premises, _licence, _category, From, Until, _evidence)))
        {
            _permitOperation = Guid.CreateVersion7();
        }
    }
    private static string ActionNames(int mask)
    {
        return string.Join(", ", Actions.Where((action, index) => (mask & (1 << index)) != 0).Select(action => action.Label));
    }

    private static int Mask(bool[] values)
    {
        return values.Select((value, index) => value ? 1 << index : 0).Aggregate(0, (sum, value) => sum | value);
    }

    private async Task PolicyAsync()
    {
        if (!Dates())
        {
            return;
        }

        if (await ChangeAsync("policies", new DraftProfessionalPolicyRequest(_policyOperation, _branchId, _version, _responsible.Trim(), Mask(_pharmacist), Mask(_technologist), From, Until, _rules, _source)))
        {
            _policyOperation = Guid.CreateVersion7();
        }
    }
    private Guid RetryId(string key)
    {
        if (!_retryIds.TryGetValue(key, out var id))
        {
            _retryIds[key] = id = Guid.CreateVersion7();
        }

        return id;
    }
    private async Task ApproveAsync(Guid id)
    {
        var key = "approve:" + id.ToString("D");

        if (await ChangeAsync($"policies/{id:D}/approve", new ProfessionalReviewRequest(RetryId(key), _approvalCredential, _reviewEvidence)))
        {
            _retryIds.Remove(key);
        }
    }
    private async Task RetireIdentityAsync(Guid id)
    {
        var key = "identity:" + id.ToString("D");

        if (await ChangeAsync($"identities/{id:D}/retire", new ProfessionalReasonRequest(RetryId(key), _reason)))
        {
            _retryIds.Remove(key);
        }
    }
    private async Task RevokeAsync(string resource, Guid id)
    {
        var key = resource + ":" + id.ToString("D");

        if (await ChangeAsync($"{resource}/{id:D}/revoke", new ProfessionalReasonRequest(RetryId(key), _reason)))
        {
            _retryIds.Remove(key);
        }
    }
    private async Task AssessAsync()
    {
        if (_busy || !Ready)
        {
            return;
        }

        _busy = true;
        _message = null;
        _decision = null;

        try
        {
            var response = await Api.AssessAsync(_myBranchId, _assessAction, _stop.Token);

            if (response.IsSuccess)
            {
                _decision = response.Data;
            }
            else
            {
                _message = UserMessageSanitizer.Normalize(response.Message, "Current professional authority could not be checked.");
            }
        }
        finally { _busy = false; }
    }
    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _stop.Dispose();
    }
}
