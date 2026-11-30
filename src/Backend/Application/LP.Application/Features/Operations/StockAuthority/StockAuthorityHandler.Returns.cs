using System.Text.Json;
using LP.Domain.Features.Operations.StockAuthority.Entities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
namespace LP.Application.Features.Operations.StockAuthority;

internal sealed partial class StockAuthorityHandler
{
    public Task<AppResponse<Guid>> Handle(CompleteUnusedBudgetReturnCommand command, CancellationToken ct)
    {
        return Write(async () =>
        {
            var proof = command.Request.Proof;
            var reason = command.Request.Reason.Trim();
            // Challenge/signature may be renewed; immutable business content and the audit reason cannot change.
            var canonical = JsonSerializer.Serialize(new
            {
                proof.ReturnId,
                proof.WindowId,
                proof.DeviceId,
                proof.InstallationId,
                proof.ManifestHash,
                proof.AllocationCount,
                Reason = reason
            });

            var previous = await unit.StockBudgetReturns.FirstOrDefaultAsync(x => x.Id == proof.ReturnId, ct).ConfigureAwait(false);

            if (previous is not null)
            {
                return previous.Canonical == canonical ? AppResponses.Success(previous.Id) : Fail("This return identity already has different content.");
            }

            if (await Taken(proof.ReturnId, ct).ConfigureAwait(false))
            {
                return Fail("That operation identifier is in use.");
            }
            var now = Now();
            var read = new DownloadAllocationsRequest(proof.DeviceId, proof.InstallationId, 0, proof.Challenge, proof.Signature, proof.WindowId);

            if (!cryptography.Configured || !cryptography.VerifyChallenge(tenant.TenantId, read, now))
            {
                return Fail("The return proof is unavailable or expired. Keep the till frozen and prepare a fresh handoff.");
            }
            var window = await unit.AuthorityWindows.FirstOrDefaultAsync(x => x.Id == proof.WindowId, ct).ConfigureAwait(false);
            var till = await unit.Tills.FirstOrDefaultAsync(x => x.Id == proof.DeviceId, ct).ConfigureAwait(false);

            if (window is null || window.ClosedAt.HasValue || window.BudgetReturnId.HasValue
                || window.DeviceId != proof.DeviceId || window.InstallationId != proof.InstallationId
                || till?.PublicKey is null || till.RevokedAt.HasValue || till.InstallationId != proof.InstallationId
                || till.BranchId != window.BranchId || !StockBudgetReturnProtocol.Verify(tenant.TenantId, proof, till.PublicKey)
                || !await unit.Branches.AnyAsync(x => x.Id == window.BranchId && x.IsActive && x.LegalOwnerId == window.LegalOwnerId, ct).ConfigureAwait(false))
            {
                return Fail("The current installation and unresolved stock window could not be verified.");
            }
            var allocations = await unit.StockAllocations.ListAsync(q => q.Where(x => x.WindowId == window.Id)
                .OrderBy(x => x.Id).Take(StockBudgetReturnProtocol.MaximumAllocations + 1), ct).ConfigureAwait(false);

            if (allocations.Count is < 1 or > StockBudgetReturnProtocol.MaximumAllocations
                || allocations.Count != proof.AllocationCount || StockBudgetReturnProtocol.Manifest(allocations.Select(x => x.Id)) != proof.ManifestHash)
            {
                return Fail("The complete allocation manifest changed or is missing. Keep the source frozen and refresh its handoff.");
            }

            var deviceKeyHash = StockAuthorityProof.KeyHash(till.PublicKey);

            foreach (var allocation in allocations)
            {
                var budget = StockBudgetReturnProtocol.ReadBudget(new StockSignedEnvelope(allocation.KeyId,
                    allocation.Payload, allocation.Signature), cryptography.VerificationKeys);

                if (budget is null || budget.GrantId != allocation.Id || budget.WindowId != window.Id
                    || budget.TenantId != tenant.TenantId || budget.BranchId != window.BranchId
                    || budget.LegalOwnerId != window.LegalOwnerId || budget.DeviceId != till.Id
                    || budget.InstallationId != proof.InstallationId || budget.DeviceKeyHash != deviceKeyHash
                    || budget.LocationId != allocation.LocationId || budget.BatchId != allocation.BatchId
                    || budget.Quantity != allocation.Quantity || budget.IssuedAt != allocation.IssuedAt || budget.ExpiresAt != allocation.ExpiresAt)
                {
                    return Fail("Only intact, never-consumable version-1 stock budgets can use this return. Consumption requires its own reconciliation.");
                }
            }

            if (!await unit.StockLedger.IsAllocationStockConsistentAsync(window.Id, ct).ConfigureAwait(false))
            {
                return Fail("Stock, ledger and held quantities do not reconcile. The return remains blocked.");
            }
            var payload = new StockBudgetReturnReceiptPayload(1, "unused-stock-budget-return", proof.ReturnId, window.Id,
                tenant.TenantId, window.BranchId, till.Id, proof.InstallationId, proof.ManifestHash,
                allocations.Count, now, "budget-only-return-v1");

            var receipt = cryptography.Sign(payload);
            var returned = new StockBudgetReturn(proof.ReturnId, window.Id, till.Id, proof.InstallationId, proof.ManifestHash,
                allocations.Count, canonical, actor.ActorId, reason, now, receipt.KeyId, receipt.Payload, receipt.Signature)
            {
                TenantId = tenant.TenantId
            };

            await unit.StockBudgetReturns.CreateAsync(returned, ct).ConfigureAwait(false);
            window.CloseAfterBudgetReturn(returned.Id, actor.ActorId, reason, now);
            await unit.AuthorityWindows.UpdateAsync(window, ct).ConfigureAwait(false);
            return await Save(returned.Id, ct).ConfigureAwait(false);
        }, ct);
    }
    public async Task<AppResponse<PageResponse<StockBudgetReturnResponse>>> Handle(GetStockBudgetReturnsQuery command, CancellationToken ct)
    {
        var rows = await unit.StockBudgetReturns.ListAsync(q => q.OrderByDescending(x => x.CompletedAt).ThenByDescending(x => x.Id)
            .Skip(command.Page * 50).Take(51).Select(x => new StockBudgetReturnResponse(x.Id, x.WindowId, x.DeviceId,
                x.AllocationCount, x.CompletedAt, x.CreatedBy, x.Reason)), ct).ConfigureAwait(false);

        return AppResponses.Success(Page(rows));
    }
}
