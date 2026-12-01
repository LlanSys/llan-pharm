using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.SharedKernel.Dtos.Common;

namespace LP.Application.Features.Operations.StockFoundation;

internal sealed partial class StockFoundationHandler
{
    public Task<AppResponse<Guid>> Handle(RecallBatchCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var request = command.Request;
            var canonical = Canonical(request);
            var replay = await ReplayAsync(request.OperationId, "BatchRecall", command.Id, canonical, ct).ConfigureAwait(false);

            if (replay is not null)
            {
                return replay;
            }

            if (await unit.StockDocuments.AnyAsync(x => x.Id == request.OperationId, ct).ConfigureAwait(false)
                || await unit.StockTransfers.AnyAsync(x => x.Id == request.OperationId, ct).ConfigureAwait(false)
                || await AuthorityOperationTakenAsync(request.OperationId, ct).ConfigureAwait(false))
            {
                return Fail("That operation identifier is already in use.");
            }

            var batch = await unit.StockBatches.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);
            var instant = Now;
            // Stock entries carry JavaScript UTC millisecond timestamps.
            var cutoff = new DateTimeOffset(instant.UtcTicks - instant.UtcTicks % TimeSpan.TicksPerMillisecond, TimeSpan.Zero);

            if (batch is null || !batch.TryRecall(request.Reference, request.Reason, Actor, cutoff))
            {
                return Fail("The batch is unavailable or already recalled.");
            }

            await unit.StockBatches.UpdateAsync(batch, ct).ConfigureAwait(false);
            await unit.InventoryEvents.CreateAsync(new InventoryEvent(request.OperationId, "BatchRecall", batch.Id,
                canonical, Actor, cutoff) { TenantId = tenant.TenantId }, ct).ConfigureAwait(false);

            return await SaveAsync(batch.Id, ct).ConfigureAwait(false);
        }, ct);
    }
}
