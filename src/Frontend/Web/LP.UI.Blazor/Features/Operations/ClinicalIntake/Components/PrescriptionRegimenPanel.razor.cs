using System.Globalization;
using System.Text.Json;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LP.UI.Blazor.Features.Operations.ClinicalIntake.Services;
using LP.UI.Blazor.Features.Shared.Messaging;
using Microsoft.AspNetCore.Components;

namespace LP.UI.Blazor.Features.Operations.ClinicalIntake.Components;

public partial class PrescriptionRegimenPanel
{
    [Inject] private ClinicalIntakeClient Api { get; set; } = null!;
    [Inject] private IAuthSession AuthSession { get; set; } = null!;
    [Parameter, EditorRequired] public Guid BranchId { get; set; }
    [Parameter, EditorRequired] public Guid IntakeId { get; set; }
    [Parameter, EditorRequired] public string Caption { get; set; } = "";

    private readonly CancellationTokenSource _lifetime = new();
    private readonly List<SegmentInput> _segments = [new()];
    private IReadOnlyList<PrescriptionRegimenProduct> _products = [];
    private IReadOnlyList<PrescriptionRegimenResponse> _history = [];
    private PrescriptionRegimenProduct? _product;
    private PrescriptionRegimenResponse? _review;
    private Guid? _releaseRevision;

    private bool CanRelease => AuthSession.HasPermission("professional.release")
        && AuthSession.HasPermission("clinical.safety") && AuthSession.HasPermission("clinical.evidence");

    private void ToggleRelease(Guid revisionId)
    {
        _releaseRevision = _releaseRevision == revisionId ? null : revisionId;
    }
    private string _term = "", _pattern = "Standard", _original = "", _clarification = "", _evidence = "";
    private string? _message, _savedDraft, _reviewDraft;
    private bool _searched, _busy, _failed, _more, _confirmed;
    private int _expected, _page, _quantity;
    private Guid _lineId = Guid.CreateVersion7(), _operationId, _reviewOperationId;
    private string Endpoint => $"branches/{BranchId:D}/prescriptions/{IntakeId:D}/regimens";

    protected override Task OnInitializedAsync()
    {
        return ReloadAsync();
    }

    private Task ReloadAsync()
    {
        return RunAsync(ct => LoadAsync(0, ct));
    }

    private Task MoveAsync(int offset)
    {
        return RunAsync(ct => LoadAsync(_page + offset, ct));
    }

    private async Task LoadAsync(int page, CancellationToken ct)
    {
        _history = [];
        _more = false;
        var response = await Api.ReadAsync<PageResponse<PrescriptionRegimenResponse>>(Endpoint, page, ct);

        if (Accept(response))
        {
            _history = response.Data!.Items;
            _page = page;
            _more = response.Data.HasMore;
        }
    }

    private Task SearchAsync()
    {
        return RunAsync(async ct =>
        {
            _products = [];
            _searched = false;
            var response = await Api.PostAsync<IReadOnlyList<PrescriptionRegimenProduct>>(
                Endpoint + "/products/search", new SearchRegimenProductsRequest(_term.Trim()), ct);

            if (Accept(response))
            {
                _products = response.Data!;
                _searched = true;
            }
        });
    }

    private void PickProduct(PrescriptionRegimenProduct product)
    {
        _product = product;
        _products = [];
        _searched = false;
    }

    private void AddSegment()
    {
        if (_segments.Count < 8)
        {
            _segments.Add(new SegmentInput());
        }
    }

    private void RemoveSegment(SegmentInput input)
    {
        if (_segments.Count > 1)
        {
            _segments.Remove(input);
        }
    }

    private void NewLine()
    {
        _lineId = Guid.CreateVersion7();
        _expected = 0;
        _pattern = "Standard";
        _original = "";
        _clarification = "";
        _product = null;
        _segments.Clear();
        _segments.Add(new SegmentInput());
        _savedDraft = null;
        _review = null;
    }

    private void Edit(PrescriptionRegimenResponse row)
    {
        var details = row.Details;
        _lineId = details.LineId;
        _expected = row.Revision;
        _product = row.Product;
        _pattern = details.Pattern;
        _original = details.OriginalInstructions;
        _clarification = details.ClarificationReference ?? "";
        _segments.Clear();
        _segments.AddRange(details.Segments.Select(segment => new SegmentInput
        {
            Schedule = segment.Schedule, Dose = segment.Dose, Unit = segment.Unit, Route = segment.Route,
            Start = segment.StartsAt.ToOffset(TimeSpan.FromHours(3)).DateTime,
            End = segment.EndsBefore.ToOffset(TimeSpan.FromHours(3)).DateTime,
            Interval = segment.IntervalHours, MaxDoses = segment.MaxIn24Hours, Reason = segment.AsNeededFor ?? "",
            Meals = segment.MealTiming,
            Calendar = string.Join(Environment.NewLine, (segment.Occurrences ?? []).Select(FormatEAT))
        }));

        _savedDraft = null;
        _review = null;
    }

    private Task SaveAsync()
    {
        return RunAsync(async ct =>
        {
            if (_product is not { } product)
            {
                return;
            }

            var segments = new List<PrescriptionRegimenSegment>(_segments.Count);

            foreach (var input in _segments)
            {
                if (input.Start is not { } start || input.End is not { } end
                    || start.Year is < 2000 or > 2100 || end.Year is < 2000 or > 2100
                    || !ReadCalendar(input, out var calendar))
                {
                    _failed = true;
                    _message = "Enter start and end dates between 2000 and 2100. Use YYYY-MM-DD HH:mm for calendar entries.";
                    return;
                }

                segments.Add(new PrescriptionRegimenSegment(input.Schedule, input.Dose, input.Unit.Trim(), input.Route,
                    FromEAT(start), FromEAT(end), input.Schedule == "Calendar" ? null : input.Interval, calendar,
                    input.Schedule == "AsNeeded" ? input.MaxDoses : null,
                    input.Schedule == "AsNeeded" ? input.Reason.Trim() : null,
                    input.Route == "Oral" ? input.Meals : "Unspecified"));
            }

            var draft = new RecordPrescriptionRegimenRequest(Guid.Empty, _lineId, _expected, product.ProductId,
                _pattern, _original, string.IsNullOrWhiteSpace(_clarification) ? null : _clarification.Trim(), segments);

            var identity = JsonSerializer.Serialize(draft);

            if (_savedDraft != identity)
            {
                _savedDraft = identity;
                _operationId = Guid.CreateVersion7();
            }

            var saved = await Api.PostAsync<PrescriptionRegimenResponse>(Endpoint,
                draft with { OperationId = _operationId }, ct);

            if (Accept(saved))
            {
                if (saved.Data is { IsLatest: true } row)
                {
                    Edit(row);
                }
                await LoadAsync(0, ct);

                if (!_failed)
                {
                    _message = "Draft saved. Check the quantity explanation and label preview below.";
                }
            }
        });
    }

    private bool MayReview(PrescriptionRegimenResponse row)
    {
        return row.IsLatest && row.Review is null && row.Quantity.CanReview
            && row.PreparedBy != AuthSession.CurrentUser?.AppUserId && AuthSession.HasPermission("professional.review");
    }

    private void OpenReview(PrescriptionRegimenResponse row)
    {
        _review = row;
        _quantity = row.Quantity.SuggestedQuantity ?? 0;
        _evidence = "";
        _confirmed = false;
        _reviewDraft = null;
    }

    private Task ReviewAsync()
    {
        return RunAsync(async ct =>
        {
            if (!_confirmed || _review is not { } review || !MayReview(review))
            {
                return;
            }

            var draft = new ReviewPrescriptionRegimenRequest(Guid.Empty, review.Id, _quantity, _evidence.Trim());
            var identity = JsonSerializer.Serialize(draft);

            if (_reviewDraft != identity)
            {
                _reviewDraft = identity;
                _reviewOperationId = Guid.CreateVersion7();
            }

            var saved = await Api.PostAsync<PrescriptionRegimenResponse>(Endpoint + "/review",
                draft with { OperationId = _reviewOperationId }, ct);

            if (Accept(saved))
            {
                _review = null;
                await LoadAsync(0, ct);

                if (!_failed)
                {
                    _message = "Quantity and label review saved for this revision.";
                }
            }
        });
    }

    private static bool ReadCalendar(SegmentInput input, out IReadOnlyList<DateTimeOffset>? result)
    {
        result = null;

        if (input.Schedule != "Calendar")
        {
            return true;
        }

        var dates = new List<DateTimeOffset>();

        foreach (var line in input.Calendar.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (!DateTime.TryParseExact(line, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None,
                out var local) || local.Year is < 2000 or > 2100)
            {
                return false;
            }
            dates.Add(FromEAT(local));
        }
        result = dates;
        return dates.Count > 0;
    }

    private static DateTimeOffset FromEAT(DateTime value)
    {
        return new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Unspecified), TimeSpan.FromHours(3))
            .ToUniversalTime();
    }

    private static string FormatEAT(DateTimeOffset value)
    {
        return value.ToOffset(TimeSpan.FromHours(3)).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
    }

    private bool Accept<T>(AppResponse<T> response)
    {
        if (response.IsSuccess)
        {
            return true;
        }

        _failed = true;
        _message = UserMessageSanitizer.Normalize(response.Message, "Check the selected draft, entered instructions and current access.");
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

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        GC.SuppressFinalize(this);
    }

    private sealed class SegmentInput
    {
        public string Schedule { get; set; } = "FixedInterval";
        public decimal Dose { get; set; }
        public string Unit { get; set; } = "";
        public string Route { get; set; } = "";
        public DateTime? Start { get; set; }
        public DateTime? End { get; set; }
        public int? Interval { get; set; }
        public int? MaxDoses { get; set; }
        public string Reason { get; set; } = "";
        public string Meals { get; set; } = "Unspecified";
        public string Calendar { get; set; } = "";
    }
}
