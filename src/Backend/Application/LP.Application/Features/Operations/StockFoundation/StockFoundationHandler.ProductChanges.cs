using System.Text.Json;
using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Operations.StockFoundation;

internal sealed partial class StockFoundationHandler
{
    public Task<AppResponse<Guid>> Handle(ProposeCatalogProductChangeCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var request = command.Request;
            var terms = request.Terms is { } draft ? draft with
            {
                Name = draft.Name.Trim(),
                Source = draft.Source.Trim(),
                SourceVersion = draft.SourceVersion.Trim(),
                PermittedUse = draft.PermittedUse.Trim()
            } : null;

            var proposed = terms is null ? null : Canonical(terms);
            var reason = request.Reason.Trim();
            var existing = await unit.CatalogProductChanges.FirstOrDefaultAsync(x => x.OperationId == request.OperationId, ct)
                .ConfigureAwait(false);

            if (existing is not null)
            {
                return existing.ProductId == command.ProductId && existing.ExpectedVersion == request.ExpectedVersion
                    && existing.CreatedBy == Actor && existing.ProposedTerms == proposed && existing.Reason == reason
                    ? AppResponses.Success(existing.Id)
                    : Fail("This operation already identifies a different product change.");
            }

            var product = await CurrentProduct(command.ProductId, ct).ConfigureAwait(false);

            if (product is null || product.Version != request.ExpectedVersion)
            {
                return Fail("Review the current approved product version before proposing a change.");
            }

            var previous = Terms(product);

            if (terms is not null && (previous == terms || !product.AcceptsPolicy(terms.AllowsUndatedLots,
                terms.SealedContainerUnits, terms.SupplyPackUnits)))
            {
                return Fail("Enter changed terms with a compatible expiry and container policy.");
            }

            var row = new CatalogProductChange(request.OperationId, product.Id, product.Version, Canonical(previous),
                proposed, reason, Actor, Now) { TenantId = tenant.TenantId };

            await unit.CatalogProductChanges.CreateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(ReviewCatalogProductChangeCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var request = command.Request;
            var evidence = request.Evidence.Trim();
            var row = await unit.CatalogProductChanges.FirstOrDefaultAsync(x => x.ProductId == command.ProductId && x.Id == command.ChangeId, ct)
                .ConfigureAwait(false);

            if (row is null || row.CreatedBy == Actor)
            {
                return Fail("A different authorized person must review this product change.");
            }

            if (row.ReviewOperationId.HasValue)
            {
                return row.ReviewOperationId == request.OperationId && row.ReviewedBy == Actor && row.Approved == request.Approve
                    && row.ReviewEvidence == evidence ? AppResponses.Success(row.Id) : Fail("This change already has a retained review.");
            }

            if (await unit.CatalogProductChanges.AnyAsync(x => x.ReviewOperationId == request.OperationId, ct).ConfigureAwait(false))
            {
                return Fail("This operation already identifies a different review.");
            }

            var now = Now;

            if (request.Approve)
            {
                var product = await CurrentProduct(row.ProductId, ct).ConfigureAwait(false);

                if (product is null || product.Version != row.ExpectedVersion)
                {
                    return Fail("The approved product version changed. Reject or recapture this proposal.");
                }

                var terms = DecodeTerms(row.ProposedTerms);

                if (ChangesStockPolicy(product, terms) && await unit.StockLedger.HasHeldProductAllocationsAsync(product.Id, ct).ConfigureAwait(false))
                {
                    return Fail("Settle outstanding stock grants before approving retirement or a stock-policy change.");
                }

                if (terms is { AllowsUndatedLots: false } && product.AllowsUndatedLots
                    && await unit.StockBatches.AnyAsync(x => x.ProductId == product.Id && x.ExpiryDate == null, ct).ConfigureAwait(false))
                {
                    return Fail("This product has approved undated lots. Resolve those lots before requiring expiry.");
                }

                var applied = terms is null ? product.TryRetire(row.ExpectedVersion, Actor, now)
                    : product.TryPublish(row.ExpectedVersion, terms.Name, terms.Source, terms.SourceVersion, terms.PermittedUse,
                        terms.AllowsUndatedLots, terms.SealedContainerUnits, terms.SupplyPackUnits, terms.AllowsOpenedContainerReview, Actor, now);

                if (!applied)
                {
                    return Fail("The reviewed terms are unavailable for this product.");
                }

                await unit.CatalogProducts.UpdateAsync(product, ct).ConfigureAwait(false);
            }

            if (!row.TryReview(request.OperationId, request.Approve, evidence, Actor, now))
            {
                return Fail("The product review is unavailable.");
            }

            await unit.CatalogProductChanges.UpdateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<PageResponse<CatalogProductChangeResponse>>> Handle(GetCatalogProductChangesQuery query, CancellationToken ct)
    {
        if (!await unit.CatalogProducts.AnyAsync(x => x.Id == query.ProductId, ct).ConfigureAwait(false))
        {
            return AppResponses.NotFound<PageResponse<CatalogProductChangeResponse>>("This product is unavailable.");
        }

        var rows = await unit.CatalogProductChanges.ListAsync(q => q.Where(x => x.ProductId == query.ProductId)
            .OrderByDescending(x => x.Id).Skip(query.Page * 50).Take(51), ct).ConfigureAwait(false);

        return AppResponses.Success(Page(rows.Select(x => new CatalogProductChangeResponse(x.Id, x.ExpectedVersion,
            DecodeTerms(x.PreviousTerms)!, DecodeTerms(x.ProposedTerms), x.Reason, x.CreatedBy,
            x.Approved, x.ReviewedBy, x.ReviewEvidence, x.PublishedVersion)).ToArray()));
    }

    private Task<CatalogProduct?> CurrentProduct(Guid id, CancellationToken ct)
    {
        return unit.CatalogProducts.FirstOrDefaultAsync(x => x.Id == id && x.ApprovedAt != null && x.RetiredAt == null, ct);
    }

    private static CatalogProductTerms Terms(CatalogProduct product)
    {
        return new CatalogProductTerms(product.Name, product.Source, product.SourceVersion, product.PermittedUse,
            product.AllowsUndatedLots, product.SealedContainerUnits, product.SupplyPackUnits, product.AllowsOpenedContainerReview);
    }

    private static CatalogProductTerms? DecodeTerms(string? text)
    {
        return text is null ? null : JsonSerializer.Deserialize<CatalogProductTerms>(text)
            ?? throw new InvalidOperationException("Retained catalog product terms are unreadable.");
    }

    private static bool ChangesStockPolicy(CatalogProduct product, CatalogProductTerms? terms)
    {
        return terms is null || product.AllowsUndatedLots != terms.AllowsUndatedLots || product.SealedContainerUnits != terms.SealedContainerUnits
            || product.SupplyPackUnits != terms.SupplyPackUnits || product.AllowsOpenedContainerReview != terms.AllowsOpenedContainerReview;
    }
}
