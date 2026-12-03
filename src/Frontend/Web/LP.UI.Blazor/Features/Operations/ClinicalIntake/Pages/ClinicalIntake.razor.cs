using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LP.UI.Blazor.Features.Operations.ClinicalIntake.Services;
using LP.UI.Blazor.Features.Shared.Messaging;
using Microsoft.AspNetCore.Components;

namespace LP.UI.Blazor.Features.Operations.ClinicalIntake.Pages;

public partial class ClinicalIntake
{
    [Inject] private ClinicalIntakeClient Api { get; set; } = null!;
    [Inject] private IAuthSession AuthSession { get; set; } = null!;

    private readonly CancellationTokenSource _lifetime = new();
    private (Guid Tenant, string Actor)? _openedBy;
    private bool _busy;
    private bool _failed;
    private string? _notice;
    private string _term = "";
    private bool _searched;
    private bool _tooMany;
    private IReadOnlyList<PatientRecordResponse> _patients = [];
    private PatientRecordResponse? _selected;
    private PatientRecordResponse? _duplicate;
    private string _name = "";
    private DateOnly? _birth;
    private string _mergeReason = "";
    private bool _confirmMerge;
    private IReadOnlyList<ClinicalIntakeBranchResponse> _branches = [];
    private bool _moreBranches;
    private int _branchPage;
    private Guid _branch;
    private Guid? _evidenceIntake;
    private Guid? _safetyIntake;
    private Guid? _regimenIntake;
    private string _source = "Paper";
    private string _prescriber = "";
    private string _reference = "";
    private DateOnly? _issued;
    private DateOnly? _validThrough;
    private IReadOnlyList<PrescriptionIntakeResponse> _drafts = [];
    private int _intakePage;
    private bool _moreIntakes;

    private RegisterPatientRequest? _registrationAttempt;
    private MergePatientsRequest? _mergeAttempt;
    private (Guid Branch, RecordPrescriptionIntakeRequest Request)? _intakeAttempt;

    private bool CanOpen =>
        AuthSession.IsAuthenticated && AuthSession.CurrentUser is { HasMfaProof: true } user
        && _openedBy == (user.TenantId, user.AppUserId) && Can("view");

    protected override void OnInitialized()
    {
        if (AuthSession.CurrentUser is { } user)
        {
            _openedBy = (user.TenantId, user.AppUserId);
        }

        AuthSession.AuthenticationChanged += OnAuthenticationChanged;
    }

    private void OnAuthenticationChanged()
    {
        _ = InvokeAsync(StateHasChanged);
    }

    private bool Can(string action)
    {
        return AuthSession.HasPermission("clinical." + action);
    }

    private Task SearchAsync()
    {
        return RunAsync(() => SearchCoreAsync(_term));
    }

    private Task FindSurvivorAsync(Guid id)
    {
        _term = id.ToString("D");
        return SearchAsync();
    }

    private async Task SearchCoreAsync(string term)
    {
        _patients = [];
        _searched = false;
        _tooMany = false;
        var response = await Api.PostAsync<PageResponse<PatientRecordResponse>>("patients/search",
            new SearchPatientsRequest(term), _lifetime.Token);

        if (!Check(response))
        {
            return;
        }

        _patients = response.Data!.Items;
        _tooMany = response.Data.HasMore;
        _searched = true;
    }

    private Task RegisterAsync()
    {
        return RunAsync(async () =>
        {
            var draft = new RegisterPatientRequest(Guid.Empty, _name, _birth);

            if (_registrationAttempt is null || (_registrationAttempt with { OperationId = Guid.Empty }) != draft)
            {
                _registrationAttempt = draft with { OperationId = Guid.CreateVersion7() };
            }

            var response = await Api.PostAsync<Guid>("patients", _registrationAttempt, _lifetime.Token);

            if (!Check(response))
            {
                return;
            }

            _registrationAttempt = null;
            _name = "";
            _birth = null;
            _term = response.Data.ToString("D");
            await SearchCoreAsync(_term);

            if (_patients.FirstOrDefault() is { MergedIntoId: null } patient)
            {
                await SelectCoreAsync(patient);
            }

            if (!_failed)
            {
                _notice = "Patient registered.";
            }
        });
    }

    private Task SelectPatientAsync(PatientRecordResponse patient)
    {
        return RunAsync(() => SelectCoreAsync(patient));
    }

    private async Task SelectCoreAsync(PatientRecordResponse patient)
    {
        _selected = patient;
        _branch = Guid.Empty;
        _drafts = [];
        _evidenceIntake = null;
        _safetyIntake = null;
        _regimenIntake = null;
        _moreIntakes = false;
        ClearIntakeFields();

        if (Can("intake"))
        {
            await LoadBranchesAsync(0);
        }
    }

    private void UseDuplicate(PatientRecordResponse duplicate)
    {
        _duplicate = duplicate;
        _confirmMerge = false;
        _mergeReason = "";

        if (_selected is null || _selected.Id == duplicate.Id)
        {
            _notice = "Select the patient record you want to keep.";
            _failed = false;
        }
    }

    private void ClearDuplicate()
    {
        _duplicate = null;
        _confirmMerge = false;
        _mergeReason = "";
    }

    private Task MergeAsync()
    {
        return RunAsync(async () =>
        {
            if (!_confirmMerge || _duplicate is null || _selected is null || _duplicate.Id == _selected.Id)
            {
                return;
            }

            var draft = new MergePatientsRequest(Guid.Empty, _duplicate.Id, _selected.Id, _mergeReason);

            if (_mergeAttempt is null || (_mergeAttempt with { OperationId = Guid.Empty }) != draft)
            {
                _mergeAttempt = draft with { OperationId = Guid.CreateVersion7() };
            }

            var response = await Api.PostAsync<Guid>("patients/merge", _mergeAttempt, _lifetime.Token);

            if (!Check(response))
            {
                return;
            }

            _mergeAttempt = null;
            ClearDuplicate();
            _term = response.Data.ToString("D");
            await SearchCoreAsync(_term);

            if (_branch != Guid.Empty)
            {
                await LoadIntakesAsync(0);
            }

            if (!_failed)
            {
                _notice = "Duplicate linked. Both records and their original histories were retained.";
            }
        });
    }

    private Task MoveBranchesAsync(int offset)
    {
        return RunAsync(async () =>
        {
            _branch = Guid.Empty;
            _drafts = [];
            _evidenceIntake = null;
            _safetyIntake = null;
            _regimenIntake = null;
            await LoadBranchesAsync(_branchPage + offset);
        });
    }

    private async Task LoadBranchesAsync(int page)
    {
        _branches = [];
        _moreBranches = false;
        var response = await Api.ReadAsync<PageResponse<ClinicalIntakeBranchResponse>>("branches", page, _lifetime.Token);

        if (Check(response))
        {
            _branchPage = page;
            _branches = response.Data!.Items;
            _moreBranches = response.Data.HasMore;
        }
    }

    private Task LoadSelectedBranchAsync()
    {
        return RunAsync(async () =>
        {
            _drafts = [];
            _evidenceIntake = null;
            _safetyIntake = null;
            _regimenIntake = null;
            _moreIntakes = false;
            ClearIntakeFields();

            if (_branch != Guid.Empty)
            {
                await LoadIntakesAsync(0);
            }
        });
    }

    private Task MoveIntakesAsync(int offset)
    {
        return RunAsync(() => LoadIntakesAsync(_intakePage + offset));
    }

    private void OpenEvidence(Guid draftId)
    {
        _safetyIntake = null;
        _regimenIntake = null;
        _evidenceIntake = draftId;
    }

    private void OpenSafety(Guid draftId)
    {
        _evidenceIntake = null;
        _safetyIntake = draftId;
        _regimenIntake = null;
    }

    private void OpenRegimen(Guid draftId)
    {
        _evidenceIntake = null;
        _safetyIntake = null;
        _regimenIntake = draftId;
    }

    private async Task LoadIntakesAsync(int page)
    {
        _drafts = [];
        _evidenceIntake = null;
        _safetyIntake = null;
        _regimenIntake = null;
        _moreIntakes = false;

        if (_selected is null)
        {
            return;
        }

        var resource = $"branches/{_branch:D}/patients/{_selected.Id:D}/prescriptions";
        var response = await Api.ReadAsync<PageResponse<PrescriptionIntakeResponse>>(resource, page, _lifetime.Token);

        if (Check(response))
        {
            _drafts = response.Data!.Items;
            _intakePage = page;
            _moreIntakes = response.Data.HasMore;
        }
    }

    private Task RecordAsync()
    {
        return RunAsync(async () =>
        {
            if (_selected is null || _branch == Guid.Empty || !_issued.HasValue)
            {
                return;
            }

            var draft = new RecordPrescriptionIntakeRequest(Guid.Empty, _selected.Id, _source, _prescriber,
                _reference, _issued.Value, _validThrough);

            if (_intakeAttempt is not { } previous || previous.Branch != _branch
                || (previous.Request with { OperationId = Guid.Empty }) != draft)
            {
                _intakeAttempt = (_branch, draft with { OperationId = Guid.CreateVersion7() });
            }

            var response = await Api.PostAsync<Guid>($"branches/{_branch:D}/prescriptions",
                _intakeAttempt.Value.Request, _lifetime.Token);

            if (!Check(response))
            {
                return;
            }

            _intakeAttempt = null;
            ClearIntakeFields();
            await LoadIntakesAsync(0);

            if (!_failed)
            {
                _notice = "Prescription intake draft saved.";
            }
        });
    }

    private void ClearIntakeFields()
    {
        _source = "Paper";
        _prescriber = "";
        _reference = "";
        _issued = null;
        _validThrough = null;
    }

    private bool Check<T>(AppResponse<T> response)
    {
        if (response.IsSuccess)
        {
            return true;
        }

        _failed = true;
        _notice = UserMessageSanitizer.Normalize(response.Message,
            "Check the selected record, entered details and your access. Retry unchanged details after a lost reply.");

        return false;
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (_busy || !CanOpen)
        {
            return;
        }

        _busy = true;
        _notice = null;
        _failed = false;

        try
        {
            await action();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // The page was closed.
        }
        finally
        {
            _busy = false;
        }
    }

    public void Dispose()
    {
        AuthSession.AuthenticationChanged -= OnAuthenticationChanged;
        _lifetime.Cancel();
        _lifetime.Dispose();
        GC.SuppressFinalize(this);
    }
}
