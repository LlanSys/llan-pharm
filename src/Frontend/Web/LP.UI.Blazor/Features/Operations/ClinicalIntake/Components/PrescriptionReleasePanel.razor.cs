using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LP.UI.Blazor.Features.Operations.ClinicalIntake.Services;
using LP.UI.Blazor.Features.Shared.Messaging;
using Microsoft.AspNetCore.Components;

namespace LP.UI.Blazor.Features.Operations.ClinicalIntake.Components;

public partial class PrescriptionReleasePanel
{
    [Parameter, EditorRequired] public string Endpoint { get; set; } = "";
    [Parameter, EditorRequired] public PrescriptionRegimenResponse Regimen { get; set; } = null!;
    [Inject] private ClinicalIntakeClient Api { get; set; } = null!;
    [Inject] private IAuthSession AuthSession { get; set; } = null!;

    private readonly CancellationTokenSource _lifetime = new();
    private PrescriptionReleaseState? _state;
    private RecordPrescriptionReleaseDecisionRequest? _decisionAttempt;
    private RecordPrescriptionSupplyRuleRequest? _ruleAttempt;
    private string _classification = "", _ruleEvidence = "", _outcome = "Hold";
    private string _assessment = "", _substitutionConcern = "", _rationale = "", _evidenceId = "";
    private string? _message;
    private bool _allowPartial, _failed, _busy, _confirmed;
    private int _quantity, _page;

    private bool CanAuthorize => _state is
        { IsCurrentRevision: true, HasPriorRevisionAuthorization: false, Rule.Classification: "Routine",
          PrescribedQuantity: > 0, RemainingQuantity: > 0,
          Safety.CanUseForRelease: true, CleanEvidence.Count: > 0 } && Regimen.Review is not null;

    private bool CanSubmit => !string.IsNullOrWhiteSpace(_rationale) && (_outcome == "Hold" ||
        (CanAuthorize && _quantity > 0 && _quantity <= _state!.RemainingQuantity
         && Guid.TryParse(_evidenceId, out _) && _confirmed && !string.IsNullOrWhiteSpace(_assessment)));

    protected override Task OnInitializedAsync()
    {
        return LoadAsync(0);
    }

    private Task LoadAsync(int page)
    {
        return RunAsync(ct => RefreshAsync(page, ct));
    }

    private async Task RefreshAsync(int page, CancellationToken ct)
    {
        var response = await Api.ReadAsync<PrescriptionReleaseState>(Endpoint, page, ct);

        if (!Accept(response))
        {
            _state = null;
            return;
        }

        var next = response.Data;

        if (_state?.Safety?.Id != next?.Safety?.Id || _state?.Rule?.Id != next?.Rule?.Id
            || _state?.Sequence != next?.Sequence || _state?.CurrentPolicyId != next?.CurrentPolicyId)
        {
            _confirmed = false;
        }

        _state = next;
        _page = page;
    }

    private Task SaveRuleAsync()
    {
        return RunAsync(async ct =>
        {
            if (_state is not { IsCurrentRevision: true, CanReviewSupplyRule: true, CurrentPolicyId: { } policy }
                || !AuthSession.HasPermission("professional.approve"))
            {
                return;
            }

            var request = new RecordPrescriptionSupplyRuleRequest(Guid.Empty, policy, _state.Rule?.Id, _classification,
                _classification == "Routine" && _allowPartial, _ruleEvidence.Trim());

            if (_ruleAttempt is null || (_ruleAttempt with { OperationId = Guid.Empty }) != request)
            {
                _ruleAttempt = request with { OperationId = Guid.CreateVersion7() };
            }

            var saved = await Api.PostAsync<PrescriptionSupplyRuleResponse>(Endpoint + "/rule", _ruleAttempt, ct);

            if (Accept(saved))
            {
                _ruleAttempt = null;
                _ruleEvidence = "";
                _classification = "";
                _allowPartial = false;
                _confirmed = false;
                await RefreshAsync(0, ct);

                if (!_failed)
                {
                    _message = "Reviewed product rule recorded.";
                }
            }
        });
    }

    private Task SaveDecisionAsync()
    {
        return RunAsync(async ct =>
        {
            if (!CanSubmit || _state is not { IsCurrentRevision: true, CurrentPolicyId: not null } state)
            {
                return;
            }

            var authorize = _outcome == "Authorize";
            var request = new RecordPrescriptionReleaseDecisionRequest(Guid.Empty, state.Sequence, _outcome,
                authorize ? _quantity : 0, authorize ? state.Rule?.Id : null,
                authorize ? state.Safety?.Id : null, authorize ? Guid.Parse(_evidenceId) : null,
                _rationale.Trim(), authorize ? _assessment.Trim() : null,
                !authorize && !string.IsNullOrWhiteSpace(_substitutionConcern) ? _substitutionConcern.Trim() : null);

            if (_decisionAttempt is null || (_decisionAttempt with { OperationId = Guid.Empty }) != request)
            {
                _decisionAttempt = request with { OperationId = Guid.CreateVersion7() };
            }

            var saved = await Api.PostAsync<PrescriptionReleaseDecisionResponse>(Endpoint, _decisionAttempt, ct);

            if (Accept(saved))
            {
                _decisionAttempt = null;
                _quantity = 0;
                _confirmed = false;
                _rationale = _assessment = _substitutionConcern = "";
                _outcome = "Hold";
                await RefreshAsync(0, ct);

                if (!_failed)
                {
                    _message = authorize ? "Prescription quantity authorized." : "Hold recorded.";
                }
            }
        });
    }

    private bool Accept<T>(AppResponse<T> response)
    {
        if (response.IsSuccess && response.Data is not null)
        {
            return true;
        }

        _failed = true;
        _message = UserMessageSanitizer.Normalize(response.Message, "The release request could not be completed.");
        return false;
    }

    private async Task RunAsync(Func<CancellationToken, Task> action)
    {
        if (_busy || !AuthSession.IsAuthenticated || AuthSession.CurrentUser is not { HasMfaProof: true })
        {
            return;
        }

        _busy = true;
        _failed = false;
        _message = null;

        try
        {
            await action(_lifetime.Token);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // The parent regimen panel closed before the request finished.
        }
        finally
        {
            _busy = false;
        }
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        GC.SuppressFinalize(this);
    }
}
