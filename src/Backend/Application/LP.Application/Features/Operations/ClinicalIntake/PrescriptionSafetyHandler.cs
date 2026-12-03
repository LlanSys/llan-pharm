using System.Text.Json;
using LP.Application.Features.IAM.Users.Contracts.Interfaces;
using LP.Domain.Features.Operations.ClinicalIntake.Entities;
using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.ClinicalIntake;

internal sealed class PrescriptionSafetyHandler(IOperationsUnitOfWork unit, ICurrentTenantProvider tenant,
    ICurrentActorProvider actor, IActiveHumanAccount accounts, IPrescriptionSafetyProtection protection,
    IClinicalDiagnosisCatalog catalog, TimeProvider clock) :
    IRequestHandler<RecordPrescriptionSafetyCommand, AppResponse<PrescriptionSafetyRevisionResponse>>,
    IRequestHandler<GetPrescriptionSafetyQuery, AppResponse<PageResponse<PrescriptionSafetyRevisionResponse>>>,
    IRequestHandler<SearchDiagnosisCatalogQuery, AppResponse<IReadOnlyList<DiagnosisCatalogEntry>>>
{
    private const int PageSize = 10;
    private const string Unreadable = "Safety records are unavailable. Check the workspace protection keys.";

    public Task<AppResponse<PrescriptionSafetyRevisionResponse>> Handle(RecordPrescriptionSafetyCommand command,
        CancellationToken ct)
    {
        var request = command.Request;
        return InScope(command.BranchId, command.IntakeId, async now =>
        {
            var prior = await unit.PrescriptionSafetyRevisions.FirstOrDefaultAsync(
                x => x.OperationId == request.OperationId, ct).ConfigureAwait(false);

            if (prior is not null)
            {
                var previous = prior.IntakeId == command.IntakeId && prior.CreatedBy == actor.ActorId
                    ? Read(prior) : null;

                return previous is not null && JsonSerializer.Serialize(previous.Request) == JsonSerializer.Serialize(request)
                    ? AppResponses.Success(ToResponse(prior, previous, now))
                    : AppResponses.Failure<PrescriptionSafetyRevisionResponse>("This operation already has different details.");
            }

            if (request.Interaction is { } check && check.CheckedAt > now)
            {
                return AppResponses.Failure<PrescriptionSafetyRevisionResponse>("The interaction check time is in the future.");
            }

            DiagnosisCatalogEntry? selected = null;

            if (request.Diagnosis is { } diagnosis)
            {
                selected = catalog.Find(diagnosis.Key);

                if (selected is null)
                {
                    return AppResponses.Failure<PrescriptionSafetyRevisionResponse>(
                        "Select a diagnosis code from the currently approved catalogue.");
                }
            }

            var latest = await unit.PrescriptionSafetyRevisions.FirstOrDefaultAsync(q => q
                .Where(x => x.IntakeId == command.IntakeId).OrderByDescending(x => x.Revision)
                .Select(x => new { x.Revision }), ct).ConfigureAwait(false);

            var current = latest?.Revision ?? 0;

            if (current != request.ExpectedRevision)
            {
                return AppResponses.Failure<PrescriptionSafetyRevisionResponse>(
                    "The safety record changed. Reload the latest revision before saving.");
            }

            var document = new PrescriptionSafetyDocument(request, selected);
            var id = Guid.CreateVersion7();
            var payload = protection.Protect(tenant.TenantId, id, JsonSerializer.Serialize(document));
            var revision = new PrescriptionSafetyRevision(id, request.OperationId, command.IntakeId, current + 1,
                payload, actor.ActorId, now) { TenantId = tenant.TenantId };

            await unit.PrescriptionSafetyRevisions.CreateAsync(revision, ct).ConfigureAwait(false);
            await unit.CompleteAsync(ct).ConfigureAwait(false);
            return AppResponses.Success(ToResponse(revision, document, now));
        }, ct);
    }

    public Task<AppResponse<PageResponse<PrescriptionSafetyRevisionResponse>>> Handle(GetPrescriptionSafetyQuery query,
        CancellationToken ct)
    {
        return InScope(query.BranchId, query.IntakeId, async now =>
        {
            var rows = await unit.PrescriptionSafetyRevisions.ListAsync(q => q.Where(x => x.IntakeId == query.IntakeId)
                .OrderByDescending(x => x.Revision).Skip(query.Page * PageSize).Take(PageSize + 1), ct)
                .ConfigureAwait(false);

            var items = new List<PrescriptionSafetyRevisionResponse>(PageSize);

            foreach (var row in rows.Take(PageSize))
            {
                var document = Read(row);

                if (document is null)
                {
                    return AppResponses.Failure<PageResponse<PrescriptionSafetyRevisionResponse>>(Unreadable);
                }
                items.Add(ToResponse(row, document, now));
            }

            return AppResponses.Success(new PageResponse<PrescriptionSafetyRevisionResponse>(items, rows.Count > PageSize));
        }, ct);
    }

    public Task<AppResponse<IReadOnlyList<DiagnosisCatalogEntry>>> Handle(SearchDiagnosisCatalogQuery query,
        CancellationToken ct)
    {
        return InScope(query.BranchId, query.IntakeId, _ => Task.FromResult(AppResponses.Success(
            catalog.Search(query.Request.System, query.Request.Query.Trim()))), ct);
    }

    private Task<AppResponse<T>> InScope<T>(Guid branchId, Guid intakeId,
        Func<DateTimeOffset, Task<AppResponse<T>>> operation, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockTenantAsync(ct).ConfigureAwait(false);
            var now = clock.GetUtcNow();

            if (!await accounts.IsEligibleAsync(actor.ActorId, ct).ConfigureAwait(false)
                || !await ClinicalIntakeScope.CanUseBranchAsync(unit, branchId, actor.ActorId, now, ct)
                    .ConfigureAwait(false)
                || !await unit.PrescriptionIntakes.AnyAsync(x => x.Id == intakeId && x.BranchId == branchId, ct)
                    .ConfigureAwait(false))
            {
                return AppResponses.Failure<T>("Safety information is unavailable for this draft or branch.");
            }

            return await operation(now).ConfigureAwait(false);
        }, ct);
    }

    private PrescriptionSafetyDocument? Read(PrescriptionSafetyRevision row)
    {
        var json = protection.TryUnprotect(tenant.TenantId, row.Id, row.ProtectedPayload);

        if (json is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<PrescriptionSafetyDocument>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static PrescriptionSafetyRevisionResponse ToResponse(PrescriptionSafetyRevision row,
        PrescriptionSafetyDocument document, DateTimeOffset now)
    {
        var interaction = document.Request.Interaction;
        var status = interaction switch
        {
            null => "NotChecked",
            { SourceValidUntil: null } => "ManualFreshnessUnknown",
            { SourceValidUntil: { } until } when until <= now => "ManualStale",
            _ => "ManualWithinReportedValidity"
        };

        return new PrescriptionSafetyRevisionResponse(row.Id, row.Revision, row.CreatedBy, row.CreatedAt,
            document.Request, status, document.Diagnosis);
    }
}
