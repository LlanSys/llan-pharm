using LP.Application.Features.Operations.StockAuthority.Contracts;
using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Features.Operations.StockAuthority.Entities;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;
using System.Text.Json;
namespace LP.Application.Features.Operations.StockAuthority;

internal sealed partial class StockAuthorityHandler(IOperationsUnitOfWork unit, ICurrentTenantProvider tenant,
    ICurrentActorProvider actor, TimeProvider clock, IStockAuthorityCryptography cryptography) :
    IRequestHandler<CompleteUnusedBudgetReturnCommand, AppResponse<Guid>>,
    IRequestHandler<GetStockBudgetReturnsQuery, AppResponse<PageResponse<StockBudgetReturnResponse>>>,
    IRequestHandler<OpenAuthorityWindowCommand, AppResponse<Guid>>,
    IRequestHandler<IssueStockAllocationCommand, AppResponse<Guid>>,
    IRequestHandler<CloseAuthorityWindowCommand, AppResponse<Guid>>,
    IRequestHandler<RevokeStockAllocationCommand, AppResponse<Guid>>,
    IRequestHandler<GetAuthorityWindowsQuery, AppResponse<PageResponse<AuthorityWindowResponse>>>,
    IRequestHandler<GetStockAllocationsQuery, AppResponse<PageResponse<StockAllocationResponse>>>,
    IRequestHandler<GetAllocationTillsQuery, AppResponse<PageResponse<AllocationTillResponse>>>,
    IRequestHandler<GetStockSigningInfoQuery, AppResponse<StockSigningInfo>>,
    IRequestHandler<AllocationChallengeCommand, AppResponse<AllocationChallengeResponse>>,
    IRequestHandler<DownloadAllocationsCommand, AppResponse<AllocationDeliveryResponse>>
{
    private DateTimeOffset Now()
    {
        var now = clock.GetUtcNow();
        return new DateTimeOffset(now.Ticks - now.Ticks % 10, TimeSpan.Zero);
    }
    private static AppResponse<Guid> Fail(string message)
    {
        return AppResponses.Failure<Guid>(message);
    }

    private Task<AppResponse<Guid>> Write(Func<Task<AppResponse<Guid>>> action, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockTenantAsync(ct).ConfigureAwait(false);
            return await action().ConfigureAwait(false);
        }, ct);
    }
    private async Task<AppResponse<Guid>> Save(Guid id, CancellationToken ct)
    {
        await unit.CompleteAsync(ct).ConfigureAwait(false);
        return AppResponses.Success(id);
    }
    private async Task<bool> Taken(Guid id, CancellationToken ct)
    {
        return await unit.OfflineStaffAssignments.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false)
            || await unit.OfflineStaffAuthorities.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false)
            || await unit.StockConsumptionEntries.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false)
            || await unit.StockWindowSettlements.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false)
            || await unit.AuthorityWindows.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false)
            || await unit.StockAllocations.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false)
            || await unit.StockBudgetReturns.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false)
            || await unit.StockDocuments.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false)
            || await unit.StockTransfers.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false)
            || await unit.InventoryEvents.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false);
    }
    public Task<AppResponse<Guid>> Handle(OpenAuthorityWindowCommand command, CancellationToken ct)
    {
        return Write(async () =>
        {
            var request = command.Request;
            var canonical = JsonSerializer.Serialize(request);
            var previous = await unit.AuthorityWindows.FirstOrDefaultAsync(x => x.Id == request.OperationId, ct).ConfigureAwait(false);

            if (previous is not null)
            {
                return previous.Canonical == canonical ? AppResponses.Success(previous.Id) : Fail("This operation already has different content.");
            }

            if (await Taken(request.OperationId, ct).ConfigureAwait(false))
            {
                return Fail("That operation identifier is in use.");
            }
            var till = await unit.Tills.FirstOrDefaultAsync(x => x.Id == request.DeviceId, ct).ConfigureAwait(false);

            if (till?.InstallationId is not Guid installation || till.RevokedAt.HasValue || till.PublicKey is null)
            {
                return Fail("Choose a currently registered till.");
            }
            var branch = await unit.Branches.FirstOrDefaultAsync(x => x.Id == till.BranchId, ct).ConfigureAwait(false);

            if (branch is null || !branch.IsActive || branch.LegalOwnerId is not Guid owner)
            {
                return Fail("The till needs an active, legally owned branch.");
            }

            if (await unit.AuthorityWindows.AnyAsync(x => x.DeviceId == till.Id && !x.ClosedAt.HasValue, ct).ConfigureAwait(false))
            {
                return Fail("This till already has an unresolved allocation window. Expiry does not close outstanding authority.");
            }
            var reference = request.Reference.Trim().ToUpperInvariant();

            if (await unit.AuthorityWindows.AnyAsync(x => x.DeviceId == till.Id && x.Reference == reference, ct).ConfigureAwait(false))
            {
                return Fail("That window reference has already been used for this till.");
            }
            var window = new StockAuthorityWindow(request.OperationId, branch.Id, owner, till.Id, installation,
                request.Reference, canonical, actor.ActorId, Now(), request.DurationMinutes, request.Consumable)
            {
                TenantId = tenant.TenantId
            };

            await unit.AuthorityWindows.CreateAsync(window, ct).ConfigureAwait(false);
            return await Save(window.Id, ct).ConfigureAwait(false);
        }, ct);
    }
    public Task<AppResponse<Guid>> Handle(IssueStockAllocationCommand command, CancellationToken ct)
    {
        return Write(async () =>
        {
            var request = command.Request;
            var canonical = JsonSerializer.Serialize(request);
            var previous = await unit.StockAllocations.FirstOrDefaultAsync(x => x.Id == request.OperationId, ct).ConfigureAwait(false);

            if (previous is not null)
            {
                return previous.Canonical == canonical ? AppResponses.Success(previous.Id) : Fail("This allocation operation has different content.");
            }

            if (await Taken(request.OperationId, ct).ConfigureAwait(false))
            {
                return Fail("That operation identifier is in use.");
            }

            if (!cryptography.Configured)
            {
                return Fail("Stock allocation signing must be configured before issuing authority.");
            }
            var now = Now();
            var window = await unit.AuthorityWindows.FirstOrDefaultAsync(x => x.Id == request.WindowId, ct).ConfigureAwait(false);

            if (window is null || !window.IsOpenAt(now))
            {
                return Fail("The allocation window is closed or expired.");
            }
            var till = await unit.Tills.FirstOrDefaultAsync(x => x.Id == window.DeviceId, ct).ConfigureAwait(false);
            var branch = await unit.Branches.FirstOrDefaultAsync(x => x.Id == window.BranchId, ct).ConfigureAwait(false);
            var location = await unit.StockLocations.FirstOrDefaultAsync(x => x.Id == request.LocationId, ct).ConfigureAwait(false);
            var batch = await unit.StockBatches.FirstOrDefaultAsync(x => x.Id == request.BatchId, ct).ConfigureAwait(false);

            if (till is null || till.RevokedAt.HasValue || till.InstallationId != window.InstallationId || till.PublicKey is null
                || branch is null || !branch.IsActive || branch.LegalOwnerId != window.LegalOwnerId
                || location is null || location.Kind != "Available" || location.BranchId != branch.Id
                || location.LegalOwnerId != window.LegalOwnerId || batch is null || batch.LegalOwnerId != window.LegalOwnerId)
            {
                return Fail("The allocation's device, branch, storage or legal ownership is unavailable.");
            }
            var product = await unit.CatalogProducts.FirstOrDefaultAsync(x => x.Id == batch.ProductId && x.ApprovedAt.HasValue && x.RetiredAt == null, ct).ConfigureAwait(false);
            var zone = TimeZoneInfo.FindSystemTimeZoneById(branch.TimeZoneId);
            var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
            var endDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(window.ExpiresAt.AddTicks(-1), zone).DateTime);

            if (product is null || !batch.IsEligible(date) || !batch.IsEligible(endDate)
                || (batch.ExpiryDate is null && !product.AllowsUndatedLots))
            {
                return Fail("This batch must remain approved and eligible throughout the requested window. Choose a shorter window or another batch.");
            }

            var consumable = window.Purpose == "inventory-consumption";
            var increment = product.SupplyIncrement();

            if (consumable && (increment is null || request.Quantity % increment != 0))
            {
                return Fail("Use an exact multiple of the current approved sealed-container or supply pack quantity.");
            }

            if (!consumable && batch.ExpiryDate is null)
            {
                return Fail("An undated lot requires the current inventory workflow.");
            }

            var revisedTerms = consumable && (batch.ExpiryDate is null || increment > 1);
            var policy = revisedTerms ? "inventory-12h-v2" : consumable ? "inventory-12h-v1" : "pilot-12h-v1";

            if ((await unit.StockAllocations.ListAsync(q => q.Where(x => x.WindowId == window.Id)
                .OrderBy(x => x.Id).Skip(StockBudgetReturnProtocol.MaximumAllocations - 1).Take(1).Select(x => x.Id), ct).ConfigureAwait(false)).Any())
            {
                return Fail("This working shift reached its supported allocation-record limit. Return its unused budgets before opening another shift.");
            }
            var reference = request.Reference.Trim().ToUpperInvariant();

            if (await unit.StockAllocations.AnyAsync(x => x.WindowId == window.Id && x.Reference == reference, ct).ConfigureAwait(false))
            {
                return Fail("That allocation reference is already used in this window.");
            }
            var balance = await unit.StockBalances.FirstOrDefaultAsync(x => x.LocationId == location.Id && x.BatchId == batch.Id, ct).ConfigureAwait(false);
            var movements = await unit.StockMovements.ListAsync(q => q.Where(x => x.LocationId == location.Id && x.BatchId == batch.Id)
                .GroupBy(x => x.BatchId).Select(g => g.Sum(x => x.Delta)), ct).ConfigureAwait(false);

            var ledger = movements.SingleOrDefault();
            var held = await unit.StockAllocations.ListAsync(q => q.Where(x => x.LocationId == location.Id && x.BatchId == batch.Id && !x.Window.BudgetReturnId.HasValue && !x.Window.SettlementId.HasValue)
                .GroupBy(x => x.BatchId).Select(g => g.Sum(x => x.Quantity - x.ConsumedQuantity)), ct).ConfigureAwait(false);

            var reserved = held.SingleOrDefault();

            if (balance is null || balance.Quantity != ledger || reserved > balance.Quantity)
            {
                return Fail("Stock and allocation projections do not reconcile. Issuance is blocked.");
            }

            if (request.Quantity > balance.Quantity - reserved)
            {
                return Fail("The request exceeds unallocated stock.");
            }
            var payload = new StockAllocationPayload(1, window.Purpose, request.OperationId, window.Id,
                tenant.TenantId, window.LegalOwnerId, branch.Id, till.Id, window.InstallationId,
                StockAuthorityProof.KeyHash(till.PublicKey), location.Id, product.Id, batch.Id, request.Quantity,
                product.Name, product.BaseUnit, batch.Lot, batch.ExpiryDate, now, window.ExpiresAt, policy, revisedTerms ? increment : null);

            var signed = cryptography.Sign(payload);
            var allocation = new StockAllocation(request.OperationId, window.Id, location.Id, batch.Id, request.Quantity,
                request.Reference, canonical, actor.ActorId, signed.KeyId, signed.Payload, signed.Signature, now, window.ExpiresAt)
            {
                TenantId = tenant.TenantId
            };

            await unit.StockAllocations.CreateAsync(allocation, ct).ConfigureAwait(false);
            return await Save(allocation.Id, ct).ConfigureAwait(false);
        }, ct);
    }
    public Task<AppResponse<Guid>> Handle(CloseAuthorityWindowCommand command, CancellationToken ct)
    {
        return Write(async () =>
        {
            var row = await unit.AuthorityWindows.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null)
            {
                return Fail("The window is unavailable.");
            }

            if (await unit.StockAllocations.AnyAsync(x => x.WindowId == row.Id, ct).ConfigureAwait(false))
            {
                return Fail("Issued authority requires consumption settlement before its window can close.");
            }
            row.CloseUnused(actor.ActorId, command.Request.Reason, Now());
            await unit.AuthorityWindows.UpdateAsync(row, ct).ConfigureAwait(false);
            return await Save(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }
    public Task<AppResponse<Guid>> Handle(RevokeStockAllocationCommand command, CancellationToken ct)
    {
        return Write(async () =>
        {
            var row = await unit.StockAllocations.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null)
            {
                return Fail("The allocation is unavailable.");
            }
            row.Revoke(actor.ActorId, command.Request.Reason, Now());
            await unit.StockAllocations.UpdateAsync(row, ct).ConfigureAwait(false);
            return await Save(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }
    private static PageResponse<T> Page<T>(IReadOnlyList<T> rows)
    {
        return new(rows.Take(50).ToArray(), rows.Count > 50);
    }

    public async Task<AppResponse<PageResponse<AuthorityWindowResponse>>> Handle(GetAuthorityWindowsQuery command, CancellationToken ct)
    {
        var rows = await unit.AuthorityWindows.ListAsync(q => q.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip(command.Page * 50).Take(51).Select(x => new AuthorityWindowResponse(x.Id, x.DeviceId, x.BranchId, x.Reference, x.StartsAt, x.ExpiresAt, x.ClosedAt)), ct).ConfigureAwait(false);

        return AppResponses.Success(Page(rows));
    }
    public async Task<AppResponse<PageResponse<StockAllocationResponse>>> Handle(GetStockAllocationsQuery command, CancellationToken ct)
    {
        var rows = await unit.StockAllocations.ListAsync(q => q.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip(command.Page * 50).Take(51).Select(x => new StockAllocationResponse(x.Id, x.WindowId,
                x.Window.DeviceId, x.LocationId, x.BatchId, x.Quantity, x.Reference, x.ExpiresAt, x.RevokedAt, x.Window.BudgetReturnId, x.ConsumedQuantity, x.Window.SettlementId, x.Window.Purpose)), ct).ConfigureAwait(false);

        return AppResponses.Success(Page(rows));
    }
    public async Task<AppResponse<PageResponse<AllocationTillResponse>>> Handle(GetAllocationTillsQuery command, CancellationToken ct)
    {
        var rows = await unit.Tills.ListAsync(q => q.Where(x => x.EnrolledAt.HasValue && !x.RevokedAt.HasValue
            && (!command.BranchId.HasValue || x.BranchId == command.BranchId.Value))
            .OrderBy(x => x.Id).Skip(command.Page * 50).Take(51).Select(x => new AllocationTillResponse(x.Id, x.BranchId, x.Name)), ct).ConfigureAwait(false);

        return AppResponses.Success(Page(rows));
    }
    public Task<AppResponse<StockSigningInfo>> Handle(GetStockSigningInfoQuery command, CancellationToken ct)
    {
        return Task.FromResult(AppResponses.Success(new StockSigningInfo(cryptography.Configured, cryptography.KeyId, 720)));
    }
    public Task<AppResponse<AllocationChallengeResponse>> Handle(AllocationChallengeCommand command, CancellationToken ct)
    {
        return Task.FromResult(AppResponses.Success(new AllocationChallengeResponse(cryptography.Challenge(tenant.TenantId, command.Request, Now()))));
    }
    public Task<AppResponse<AllocationDeliveryResponse>> Handle(DownloadAllocationsCommand command, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            // Linearize proof, live revocation and signing with the same tenant lock as enrollment/stock mutations.
            await unit.LockTenantAsync(ct).ConfigureAwait(false);
            return await DownloadAsync(command.Request, ct).ConfigureAwait(false);
        }, ct);
    }
    private async Task<AppResponse<AllocationDeliveryResponse>> DownloadAsync(DownloadAllocationsRequest request, CancellationToken ct)
    {
        var now = Now();

        if (!cryptography.Configured || !cryptography.VerifyChallenge(tenant.TenantId, request, now))
        {
            return AppResponses.Failure<AllocationDeliveryResponse>("The device proof is unavailable or expired.");
        }
        var till = await unit.Tills.FirstOrDefaultAsync(x => x.Id == request.DeviceId, ct).ConfigureAwait(false);

        if (till?.PublicKey is null || till.RevokedAt.HasValue || till.InstallationId != request.InstallationId
            || !StockAuthorityProof.Verify(tenant.TenantId, request, till.PublicKey)
            || !await unit.Branches.AnyAsync(x => x.Id == till.BranchId && x.IsActive, ct).ConfigureAwait(false))
        {
            return AppResponses.Failure<AllocationDeliveryResponse>("The current device registration could not be verified.");
        }
        var rows = await unit.StockAllocations.ListAsync(q => q.Where(x => x.Window.DeviceId == till.Id
            && x.Window.InstallationId == request.InstallationId && (!request.WindowId.HasValue || x.WindowId == request.WindowId.Value)).OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip(request.Page * 50).Take(51), ct).ConfigureAwait(false);

        var ids = rows.Select(x => x.BatchId).Distinct().ToArray();
        var batches = await unit.StockBatches.ListAsync(q => q.Where(x => ids.Contains(x.Id)), ct).ConfigureAwait(false);
        var products = batches.Select(x => x.ProductId).Distinct().ToArray();
        var approved = await unit.CatalogProducts.ListAsync(q => q.Where(x => products.Contains(x.Id) && x.ApprovedAt.HasValue && x.RetiredAt == null)
            .Select(x => x.Id), ct).ConfigureAwait(false);

        var eligible = batches.Where(x => !x.IsBlocked && approved.Contains(x.ProductId)).Select(x => x.Id).ToHashSet();

        if (rows.Any(x => !cryptography.VerificationKeys.ContainsKey(x.KeyId)))
        {
            return AppResponses.Failure<AllocationDeliveryResponse>("An allocation verification key is unavailable. Contact your administrator.");
        }
        var windowIds = rows.Select(x => x.WindowId).Distinct().ToArray();
        var returns = await unit.StockBudgetReturns.ListAsync(q => q.Where(x => windowIds.Contains(x.WindowId)).Take(51), ct).ConfigureAwait(false);

        if (returns.Any(x => !cryptography.VerificationKeys.ContainsKey(x.KeyId)))
        {
            return AppResponses.Failure<AllocationDeliveryResponse>("A return verification key is unavailable. Contact your administrator.");
        }
        var receipts = returns.ToDictionary(x => x.WindowId, x => new StockSignedEnvelope(x.KeyId, x.Payload, x.Signature));
        var settled = await unit.StockWindowSettlements.ListAsync(q => q.Where(x => windowIds.Contains(x.WindowId)).Take(51), ct).ConfigureAwait(false);

        if (settled.Any(x => !cryptography.VerificationKeys.ContainsKey(x.KeyId)))
        {
            return AppResponses.Failure<AllocationDeliveryResponse>("A settlement verification key is unavailable.");
        }

        var settlements = settled.ToDictionary(x => x.WindowId, x => new StockSignedEnvelope(x.KeyId, x.Payload, x.Signature));
        var items = rows.Take(50).Select(x => new AllocationDeliveryItem(new StockSignedEnvelope(x.KeyId, x.Payload, x.Signature),
            settlements.ContainsKey(x.WindowId) ? "Settled" : receipts.ContainsKey(x.WindowId) ? "Returned" : x.RevokedAt.HasValue ? "RevokedHeld" : now >= x.ExpiresAt ? "ExpiredHeld" : !eligible.Contains(x.BatchId) ? "RestrictedHeld" : "Issued", receipts.GetValueOrDefault(x.WindowId), settlements.GetValueOrDefault(x.WindowId))).ToArray();

        var delivery = new AllocationDeliveryPayload(1, "stock-allocation-delivery", tenant.TenantId, till.BranchId,
            till.Id, request.InstallationId, StockAuthorityProof.RequestHash(request.Challenge), now, request.Page, rows.Count > 50, items);

        return AppResponses.Success(new AllocationDeliveryResponse(cryptography.VerificationKeys, cryptography.Sign(delivery)));
    }
}
