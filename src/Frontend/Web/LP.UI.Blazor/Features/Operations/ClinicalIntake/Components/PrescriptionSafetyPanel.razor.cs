using System.Globalization;
using System.Text.Json;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.UI.Blazor.Features.Operations.ClinicalIntake.Services;
using LP.UI.Blazor.Features.Shared.Messaging;
using Microsoft.AspNetCore.Components;

namespace LP.UI.Blazor.Features.Operations.ClinicalIntake.Components;

public partial class PrescriptionSafetyPanel
{
    [Inject] private ClinicalIntakeClient Api { get; set; } = null!;
    [Parameter, EditorRequired] public Guid BranchId { get; set; }
    [Parameter, EditorRequired] public Guid IntakeId { get; set; }
    [Parameter, EditorRequired] public string Caption { get; set; } = "";

    private readonly CancellationTokenSource _lifetime = new();
    private readonly List<AllergyInput> _allergies = [];
    private IReadOnlyList<PrescriptionSafetyRevisionResponse> _history = [];
    private IReadOnlyList<DiagnosisCatalogEntry> _codes = [];
    private DiagnosisCatalogEntry? _diagnosis;
    private string _allergyStatus = "Unknown", _allergySource = "", _scope = "", _source = "", _release = "",
        _system = "ICD-10", _term = "", _certainty = "", _diagnosisSource = "", _concern = "";
    private DateTime? _checkedAt;
    private DateTime? _validUntil;
    private bool _busy, _failed, _readable, _recordInteraction, _hasMore, _searched;
    private int _page, _expectedRevision;
    private string? _message;
    private string? _pendingPayload;
    private Guid _operationId;
    private string Endpoint => $"branches/{BranchId:D}/prescriptions/{IntakeId:D}/safety";

    protected override Task OnInitializedAsync()
    {
        return ReloadAsync();
    }

    private Task ReloadAsync()
    {
        return RunAsync(ct => LoadAsync(0, applyLatest: true, ct));
    }

    private Task MoveAsync(int offset)
    {
        return RunAsync(ct => LoadAsync(_page + offset, applyLatest: false, ct));
    }

    private async Task LoadAsync(int page, bool applyLatest, CancellationToken ct)
    {
        if (applyLatest)
        {
            _readable = false;
        }

        _history = [];
        _hasMore = false;
        var response = await Api.ReadAsync<PageResponse<PrescriptionSafetyRevisionResponse>>(Endpoint, page, ct);

        if (!Accept(response))
        {
            return;
        }

        _page = page;
        _history = response.Data!.Items;
        _hasMore = response.Data.HasMore;

        if (applyLatest)
        {
            LoadLatest(_history.FirstOrDefault());
            _readable = true;
        }
    }

    private void LoadLatest(PrescriptionSafetyRevisionResponse? revision)
    {
        var details = revision?.Details;
        _expectedRevision = revision?.Revision ?? 0;
        _allergyStatus = details?.AllergyStatus ?? "Unknown";
        _allergySource = details?.AllergySource ?? "";
        _allergies.Clear();

        if (details is not null)
        {
            _allergies.AddRange(details.Allergies.Select(item => new AllergyInput
            {
                Substance = item.Substance, Reaction = item.Reaction ?? ""
            }));
        }

        var interaction = details?.Interaction;
        _recordInteraction = interaction is not null;
        _scope = interaction?.Scope ?? "";
        _source = interaction?.Source ?? "";
        _release = interaction?.Release ?? "";
        _checkedAt = interaction?.CheckedAt.UtcDateTime;
        _validUntil = interaction?.SourceValidUntil?.UtcDateTime;
        _diagnosis = revision?.Diagnosis;
        _certainty = details?.Diagnosis?.Certainty ?? "";
        _diagnosisSource = details?.Diagnosis?.PrescriberEvidenceReference ?? "";
        _concern = details?.PatientConcern ?? "";
        _pendingPayload = null;
        _codes = [];
        _searched = false;
    }

    private void AddAllergy()
    {
        if (_allergies.Count < 10)
        {
            _allergies.Add(new AllergyInput());
        }
    }

    private void RemoveAllergy(AllergyInput item)
    {
        _allergies.Remove(item);
    }

    private Task FindCodesAsync()
    {
        return RunAsync(async ct =>
        {
            _codes = [];
            _searched = false;
            var response = await Api.PostAsync<IReadOnlyList<DiagnosisCatalogEntry>>(
                Endpoint + "/diagnosis/search", new SearchDiagnosisCatalogRequest(_system, _term.Trim()), ct);

            if (Accept(response))
            {
                _codes = response.Data!;
                _searched = true;
            }
        });
    }

    private void SelectCode(DiagnosisCatalogEntry code)
    {
        _diagnosis = code;
        _certainty = "";
        _diagnosisSource = "";
        _codes = [];
        _searched = false;
    }

    private void ClearDiagnosis()
    {
        _diagnosis = null;
        _certainty = "";
        _diagnosisSource = "";
    }

    private Task SaveAsync()
    {
        return RunAsync(async ct =>
        {
            if (_recordInteraction && _checkedAt is null)
            {
                _message = "Enter the UTC time when the reference was checked.";
                _failed = true;
                return;
            }

            var allergies = _allergyStatus == "Reported"
                ? _allergies.Select(x => new ReportedAllergy(x.Substance.Trim(), Optional(x.Reaction))).ToArray()
                : [];

            var interaction = _recordInteraction && _checkedAt is { } checkedAt
                ? new InteractionSourceNote(_scope.Trim(), _source.Trim(), _release.Trim(), AsUtc(checkedAt),
                    _validUntil is { } validUntil ? AsUtc(validUntil) : null) : null;

            var diagnosis = _diagnosis is { } selected
                ? new DiagnosisCodeSelection(selected.Key, _certainty, _diagnosisSource.Trim()) : null;

            var draft = new RecordPrescriptionSafetyRequest(Guid.Empty, _expectedRevision, _allergyStatus, allergies,
                _allergyStatus == "Unknown" ? null : Optional(_allergySource), interaction, diagnosis, Optional(_concern));

            var identity = JsonSerializer.Serialize(draft);

            if (_pendingPayload != identity)
            {
                _pendingPayload = identity;
                _operationId = Guid.CreateVersion7();
            }

            var saved = await Api.PostAsync<PrescriptionSafetyRevisionResponse>(Endpoint,
                draft with { OperationId = _operationId }, ct);

            if (Accept(saved))
            {
                await LoadAsync(0, applyLatest: true, ct);

                if (!_failed)
                {
                    _message = "Safety revision saved.";
                }
            }
        });
    }

    private bool Accept<T>(AppResponse<T> response)
    {
        if (response.IsSuccess)
        {
            return true;
        }

        _failed = true;
        _message = UserMessageSanitizer.Normalize(response.Message,
            "The request did not complete. Check your access and entered information.");

        return false;
    }

    private async Task RunAsync(Func<CancellationToken, Task> action)
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        _message = null;
        _failed = false;

        try
        {
            await action(_lifetime.Token);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // The draft panel was closed.
        }
        finally
        {
            _busy = false;
        }
    }

    private static string? Optional(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static DateTimeOffset AsUtc(DateTime value)
    {
        return new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc));
    }

    private static string Utc(DateTimeOffset value)
    {
        return value.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
    }

    private static string AllergyLabel(string status)
    {
        return status switch
        {
            "NoKnownAllergies" => "No known allergies reported",
            "Reported" => "Allergies reported",
            _ => "Allergy history unknown"
        };
    }

    private static string InteractionLabel(string status)
    {
        return status switch
        {
            "ManualFreshnessUnknown" => "Manual reference checked, freshness unknown",
            "ManualStale" => "Manual reference is past its stated validity",
            "ManualWithinReportedValidity" => "Manual reference within its stated validity",
            _ => "Interactions not checked"
        };
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        GC.SuppressFinalize(this);
    }

    private sealed class AllergyInput
    {
        public string Substance { get; set; } = "";
        public string Reaction { get; set; } = "";
    }
}
