using System.Text.Json;
using LP.Application.Features.IAM.Users.Contracts.Interfaces;
using LP.Application.Features.Operations.ProfessionalAccess;
using LP.Domain.Features.Operations.ClinicalIntake.Entities;
using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Features.Operations.ProfessionalAccess.Enums;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.ClinicalIntake;

internal sealed class PrescriptionRegimenHandler(IOperationsUnitOfWork unit, ICurrentTenantProvider tenant,
    ICurrentActorProvider actor, IActiveHumanAccount accounts, IPrescriptionRegimenProtection protection,
    ProfessionalAccessEvaluator authority, TimeProvider clock) :
    IRequestHandler<RecordPrescriptionRegimenCommand, AppResponse<PrescriptionRegimenResponse>>,
    IRequestHandler<ReviewPrescriptionRegimenCommand, AppResponse<PrescriptionRegimenResponse>>,
    IRequestHandler<GetPrescriptionRegimensQuery, AppResponse<PageResponse<PrescriptionRegimenResponse>>>,
    IRequestHandler<SearchRegimenProductsQuery, AppResponse<IReadOnlyList<PrescriptionRegimenProduct>>>
{
    private const int PageSize = 20;
    private const string Unreadable = "The regimen record could not be read. Check workspace protection keys.";
    private const string ReplayConflict = "This operation already has different details.";

    public Task<AppResponse<PrescriptionRegimenResponse>> Handle(RecordPrescriptionRegimenCommand command,
        CancellationToken ct)
    {
        var request = command.Request;
        return UnderScope(command.BranchId, command.IntakeId, async now =>
        {
            var prior = await unit.PrescriptionRegimenRevisions.FirstOrDefaultAsync(
                x => x.OperationId == request.OperationId, ct).ConfigureAwait(false);

            if (prior is not null)
            {
                var priorDraft = prior.IntakeId == command.IntakeId && prior.CreatedBy == actor.ActorId
                    ? Read<PrescriptionRegimenDocument>(prior, prior.ProtectedDocument) : null;

                if (priorDraft is null || JsonSerializer.Serialize(priorDraft.Request) != JsonSerializer.Serialize(request))
                {
                    return Fail<PrescriptionRegimenResponse>(ReplayConflict);
                }
                return AsResponse(prior, priorDraft, await IsLatest(prior, ct).ConfigureAwait(false));
            }

            var latest = await unit.PrescriptionRegimenRevisions.FirstOrDefaultAsync(q => q
                .Where(x => x.IntakeId == command.IntakeId && x.LineId == request.LineId)
                .OrderByDescending(x => x.Revision).Select(x => new { x.Revision }), ct).ConfigureAwait(false);

            var current = latest?.Revision ?? 0;

            if (current != request.ExpectedRevision)
            {
                return Fail<PrescriptionRegimenResponse>("The regimen line changed. Reload the latest revision.");
            }

            var product = (await FindProducts(request.ProductId, null, ct).ConfigureAwait(false)).SingleOrDefault();

            if (product is null)
            {
                return Fail<PrescriptionRegimenResponse>("Select a product with a current approved formulation.");
            }

            var document = new PrescriptionRegimenDocument(request, product,
                PrescriptionRegimenCalculator.Explain(request, product));

            var id = Guid.CreateVersion7();
            var row = new PrescriptionRegimenRevision(id, request.OperationId, command.IntakeId, request.LineId,
                current + 1, Protect(id, document), actor.ActorId, now) { TenantId = tenant.TenantId };

            await unit.PrescriptionRegimenRevisions.CreateAsync(row, ct).ConfigureAwait(false);
            await unit.CompleteAsync(ct).ConfigureAwait(false);
            return AsResponse(row, document, true);
        }, ct);
    }

    public Task<AppResponse<PrescriptionRegimenResponse>> Handle(ReviewPrescriptionRegimenCommand command,
        CancellationToken ct)
    {
        var request = command.Request;
        return UnderScope(command.BranchId, command.IntakeId, async now =>
        {
            var row = await unit.PrescriptionRegimenRevisions.FirstOrDefaultAsync(
                x => x.Id == request.RevisionId && x.IntakeId == command.IntakeId, ct).ConfigureAwait(false);

            if (row is null || row.CreatedBy == actor.ActorId || !await IsLatest(row, ct).ConfigureAwait(false))
            {
                return Fail<PrescriptionRegimenResponse>("A separate reviewer must review the latest revision of this line.");
            }

            var document = Read<PrescriptionRegimenDocument>(row, row.ProtectedDocument);

            if (document is null)
            {
                return Fail<PrescriptionRegimenResponse>(Unreadable);
            }

            var decision = await authority.EvaluateUnderLockAsync(command.BranchId, ProfessionalAction.ReviewPrescription,
                false, now, ct).ConfigureAwait(false);

            if (!decision.Allowed || decision.PolicyId is not { } policyId || decision.PolicyVersion is not { } policyVersion
                || decision.CredentialId is not { } credentialId || decision.DutyId is not { } dutyId
                || decision.PermitId is not { } permitId)
            {
                return Fail<PrescriptionRegimenResponse>(decision.Reason);
            }

            if (row.ReviewOperationId is { } previous)
            {
                var saved = Read<PrescriptionRegimenReviewResponse>(row, row.ProtectedReview, review: true);
                return previous == request.OperationId && saved is not null && row.ReviewedBy == actor.ActorId
                    && saved.ConfirmedQuantity == request.Quantity && saved.EvidenceReference == request.EvidenceReference.Trim()
                    ? AsResponse(row, document, true)
                    : Fail<PrescriptionRegimenResponse>("This revision already has a retained review.");
            }

            if (await unit.PrescriptionRegimenRevisions.AnyAsync(x => x.ReviewOperationId == request.OperationId, ct)
                .ConfigureAwait(false))
            {
                return Fail<PrescriptionRegimenResponse>(ReplayConflict);
            }

            if (!document.Quantity.CanReview || document.Quantity.LabelPreview is not { } label)
            {
                return Fail<PrescriptionRegimenResponse>("Resolve the listed inputs before confirming quantity or label.");
            }

            if (document.Quantity.SuggestedQuantity is { } exact && request.Quantity != exact)
            {
                return Fail<PrescriptionRegimenResponse>("The confirmation must match the explained quantity. Correct the regimen if needed.");
            }

            var products = await FindProducts(document.Product.ProductId, null, ct).ConfigureAwait(false);

            if (products.SingleOrDefault() != document.Product)
            {
                return Fail<PrescriptionRegimenResponse>("The approved product or formulation changed. Save a new draft before review.");
            }

            var review = new PrescriptionRegimenReviewResponse(request.Quantity, request.EvidenceReference.Trim(),
                label, actor.ActorId, now, policyId, policyVersion, credentialId, dutyId, permitId);

            if (!row.TryReview(request.OperationId, Protect(row.Id, review, review: true), actor.ActorId, now))
            {
                return Fail<PrescriptionRegimenResponse>("Review is unavailable for this revision.");
            }

            await unit.PrescriptionRegimenRevisions.UpdateAsync(row, ct).ConfigureAwait(false);
            await unit.CompleteAsync(ct).ConfigureAwait(false);
            return AsResponse(row, document, true);
        }, ct);
    }

    public Task<AppResponse<PageResponse<PrescriptionRegimenResponse>>> Handle(GetPrescriptionRegimensQuery query,
        CancellationToken ct)
    {
        return UnderScope(query.BranchId, query.IntakeId, async _ =>
        {
            var rows = await unit.PrescriptionRegimenRevisions.ListAsync(q => q.Where(x => x.IntakeId == query.IntakeId)
                .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
                .Skip(query.Page * PageSize).Take(PageSize + 1), ct).ConfigureAwait(false);

            var lineIds = rows.Select(x => x.LineId).Distinct().ToArray();
            var highest = await unit.PrescriptionRegimenRevisions.ListAsync(q => q
                .Where(x => x.IntakeId == query.IntakeId && lineIds.Contains(x.LineId))
                .GroupBy(x => x.LineId).Select(x => new { LineId = x.Key, Revision = x.Max(y => y.Revision) }), ct)
                .ConfigureAwait(false);

            var latest = highest.ToDictionary(x => x.LineId, x => x.Revision);
            var responses = new List<PrescriptionRegimenResponse>(PageSize);

            foreach (var row in rows.Take(PageSize))
            {
                var document = Read<PrescriptionRegimenDocument>(row, row.ProtectedDocument);

                if (document is null)
                {
                    return Fail<PageResponse<PrescriptionRegimenResponse>>(Unreadable);
                }

                var result = AsResponse(row, document, latest[row.LineId] == row.Revision);

                if (result.Data is not { } data)
                {
                    return Fail<PageResponse<PrescriptionRegimenResponse>>(Unreadable);
                }
                responses.Add(data);
            }

            return AppResponses.Success(new PageResponse<PrescriptionRegimenResponse>(responses, rows.Count > PageSize));
        }, ct);
    }

    public Task<AppResponse<IReadOnlyList<PrescriptionRegimenProduct>>> Handle(SearchRegimenProductsQuery query,
        CancellationToken ct)
    {
        return UnderScope<IReadOnlyList<PrescriptionRegimenProduct>>(query.BranchId, query.IntakeId, async _ =>
            AppResponses.Success(await FindProducts(null, query.Request.Query, ct)
                .ConfigureAwait(false)), ct);
    }

    private async Task<IReadOnlyList<PrescriptionRegimenProduct>> FindProducts(Guid? id, string? term, CancellationToken ct)
    {
        var search = term ?? "";
        var exactId = id.GetValueOrDefault();
        var products = await unit.CatalogProducts.ListAsync(q => (id.HasValue
                ? q.Where(x => x.Id == exactId)
                : unit.CatalogProducts.WhereAnyContains(q, search, x => x.Sku, x => x.Name))
            .Where(x => x.Category == "Medicine" && x.ApprovedAt != null && x.RetiredAt == null && x.FormulationId != null && !x.IsDeleted)
            .OrderBy(x => x.Name).ThenBy(x => x.Id).Take(50)
            .Select(x => new { x.Id, x.FormulationId, x.Name, x.BaseUnit, x.SourceVersion, x.Version }), ct)
            .ConfigureAwait(false);

        var formulationIds = products.Select(x => x.FormulationId!.Value).Distinct().ToArray();
        var forms = await unit.CatalogFormulations.ListAsync(q => q.Where(x => formulationIds.Contains(x.Id)
            && !x.IsDeleted && x.VerifiedAt != null).Select(x => new { x.Id, x.Route, x.SourceVersion }), ct)
            .ConfigureAwait(false);

        var byId = forms.ToDictionary(x => x.Id);
        return products.Where(x => byId.ContainsKey(x.FormulationId!.Value)).Select(x =>
        {
            var form = byId[x.FormulationId!.Value];
            return new PrescriptionRegimenProduct(x.Id, form.Id, x.Name, x.BaseUnit, form.Route,
                $"{x.SourceVersion} / {form.SourceVersion}", x.Version);
        }).Take(25).ToArray();
    }

    private async Task<bool> IsLatest(PrescriptionRegimenRevision row, CancellationToken ct)
    {
        return !await unit.PrescriptionRegimenRevisions.AnyAsync(x => x.IntakeId == row.IntakeId
            && x.LineId == row.LineId && x.Revision > row.Revision, ct).ConfigureAwait(false);
    }

    private Task<AppResponse<T>> UnderScope<T>(Guid branchId, Guid intakeId,
        Func<DateTimeOffset, Task<AppResponse<T>>> operation, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockTenantAsync(ct).ConfigureAwait(false);
            var wall = clock.GetUtcNow();
            var now = new DateTimeOffset(wall.Ticks - wall.Ticks % 10, TimeSpan.Zero);

            if (!await accounts.IsEligibleAsync(actor.ActorId, ct).ConfigureAwait(false)
                || !await ClinicalIntakeScope.CanUseBranchAsync(unit, branchId, actor.ActorId, now, ct)
                    .ConfigureAwait(false)
                || !await unit.PrescriptionIntakes.AnyAsync(x => x.Id == intakeId && x.BranchId == branchId, ct)
                    .ConfigureAwait(false))
            {
                return Fail<T>("The regimen is unavailable for this draft or branch.");
            }

            return await operation(now).ConfigureAwait(false);
        }, ct);
    }

    private AppResponse<PrescriptionRegimenResponse> AsResponse(PrescriptionRegimenRevision row,
        PrescriptionRegimenDocument document, bool latest)
    {
        var review = Read<PrescriptionRegimenReviewResponse>(row, row.ProtectedReview, review: true);

        if (row.ReviewOperationId is not null && review is null)
        {
            return Fail<PrescriptionRegimenResponse>(Unreadable);
        }

        return AppResponses.Success(new PrescriptionRegimenResponse(row.Id, row.Revision, latest, row.CreatedBy,
            row.CreatedAt, document.Request, document.Product, document.Quantity, review));
    }

    private T? Read<T>(PrescriptionRegimenRevision row, byte[]? encrypted, bool review = false) where T : class
    {
        if (encrypted is null || protection.TryUnprotect(tenant.TenantId, row.Id, encrypted, review) is not { } json)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private byte[] Protect<T>(Guid id, T data, bool review = false)
    {
        return protection.Protect(tenant.TenantId, id, JsonSerializer.Serialize(data), review);
    }

    private static AppResponse<T> Fail<T>(string message)
    {
        return AppResponses.Failure<T>(message);
    }
}
