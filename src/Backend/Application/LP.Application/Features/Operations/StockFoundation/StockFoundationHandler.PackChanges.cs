using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Operations.StockFoundation;

internal sealed partial class StockFoundationHandler
{
    public Task<AppResponse<Guid>> Handle(ProposeProductPackChangeCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var request = command.Request;
            var old = await unit.ProductPackChanges.FirstOrDefaultAsync(x => x.OperationId == request.OperationId, ct)
                .ConfigureAwait(false);

            var name = request.Name?.Trim();
            var reason = request.Reason.Trim();

            if (old is not null)
            {
                return old.PackId == command.PackId && old.CreatedBy == Actor && old.Action == request.Action
                    && old.ProposedName == name && old.ProposedUnits == request.UnitsPerPack && old.Reason == reason
                    ? AppResponses.Success(old.Id)
                    : Fail("That operation already identifies a different pack change.");
            }

            var pack = await unit.ProductPacks.FirstOrDefaultAsync(x => x.Id == command.PackId && x.EndedAt == null, ct)
                .ConfigureAwait(false);

            if (pack is null)
            {
                return Fail("Select the current pack version to propose a change.");
            }

            if (request.Action == "Revise" && (pack.Version == int.MaxValue
                || (pack.Name == name && pack.UnitsPerPack == request.UnitsPerPack)))
            {
                return Fail("Enter a changed name or conversion for a pack that can be revised.");
            }

            var row = new ProductPackChange(request.OperationId, pack.Id, request.Action, name, request.UnitsPerPack,
                reason, Actor, Now) { TenantId = tenant.TenantId };

            await unit.ProductPackChanges.CreateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(ReviewProductPackChangeCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var request = command.Request;
            var row = await unit.ProductPackChanges.FirstOrDefaultAsync(x => x.PackId == command.PackId && x.Id == command.ChangeId, ct)
                .ConfigureAwait(false);

            var evidence = request.Evidence.Trim();

            if (row is null || row.CreatedBy == Actor)
            {
                return Fail("A different authorized person must review this pack change.");
            }

            if (row.ReviewOperationId.HasValue)
            {
                return row.ReviewOperationId == request.OperationId && row.ReviewedBy == Actor
                    && row.Approved == request.Approve && row.ReviewEvidence == evidence
                    ? AppResponses.Success(row.ReplacementId ?? row.Id)
                    : Fail("This pack change already has a retained decision.");
            }

            if (await unit.ProductPackChanges.AnyAsync(x => x.ReviewOperationId == request.OperationId, ct).ConfigureAwait(false))
            {
                return Fail("That operation already identifies a different review.");
            }

            var now = Now;
            ProductPack? pack = null;
            ProductPack? replacement = null;

            if (request.Approve)
            {
                pack = await unit.ProductPacks.FirstOrDefaultAsync(x => x.Id == row.PackId && x.EndedAt == null, ct)
                    .ConfigureAwait(false);

                if (pack is null)
                {
                    return Fail("This pack version is no longer current. Review or reject the stale proposal.");
                }

                if (row.Action == "Revise")
                {
                    if (!await unit.CatalogProducts.AnyAsync(x => x.Id == pack.ProductId && x.ApprovedAt != null && x.RetiredAt == null
                        && x.BaseUnit == pack.BaseUnit, ct).ConfigureAwait(false))
                    {
                        return Fail("The product or its approved stock unit is unavailable.");
                    }

                    replacement = pack.CreateSuccessor(row.ProposedName!, row.ProposedUnits!.Value, Actor);
                }
            }

            if (!row.TryReview(request.OperationId, request.Approve, evidence, replacement?.Id, Actor, now)
                || (pack is not null && !pack.TryEnd(Actor, now)))
            {
                return Fail("This pack change cannot be reviewed.");
            }

            if (pack is not null)
            {
                await unit.ProductPacks.UpdateAsync(pack, ct).ConfigureAwait(false);
            }

            if (replacement is not null)
            {
                await unit.ProductPacks.CreateAsync(replacement, ct).ConfigureAwait(false);
            }

            await unit.ProductPackChanges.UpdateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(replacement?.Id ?? row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<PageResponse<ProductPackChangeResponse>>> Handle(GetProductPackChangesQuery query, CancellationToken ct)
    {
        var series = await unit.ProductPacks.FirstOrDefaultAsync(q => q.Where(x => x.Id == query.PackId)
            .Select(x => (Guid?)(x.SeriesRootId ?? x.Id)), ct).ConfigureAwait(false);

        if (series is null)
        {
            return AppResponses.NotFound<PageResponse<ProductPackChangeResponse>>("The pack is unavailable in this chain.");
        }

        var items = await unit.ProductPackChanges.ListAsync(q => q
            .Where(x => x.Pack.Id == series.Value || x.Pack.SeriesRootId == series.Value)
            .OrderByDescending(x => x.Id).Skip(query.Page * 50).Take(51)
            .Select(x => new ProductPackChangeResponse(x.Id, x.PackId, x.Pack.Version, x.Pack.EndedAt,
                x.Action, x.ProposedName, x.ProposedUnits, x.Reason, x.CreatedBy, x.CreatedAt, x.Approved,
                x.ReviewedBy, x.ReviewedAt, x.ReviewEvidence, x.ReplacementId)), ct).ConfigureAwait(false);

        return AppResponses.Success(Page(items));
    }
}
