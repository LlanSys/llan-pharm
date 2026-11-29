using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.SharedKernel.Dtos.Common;

namespace LP.Application.Features.Operations.StockFoundation;
internal sealed partial class StockFoundationHandler
{
    public Task<AppResponse<Guid>> Handle(RejectStockWorkCommand command, CancellationToken ct) => WriteAsync(async () =>
    {
        var now = Now;

        if (command.IsTransfer)
        {
            var row = await unit.StockTransfers.FirstOrDefaultAsync(item => item.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null || !row.Cancel(Actor, command.Request.Reason, now))
            {
                return Fail("Only unissued transfer drafts can be cancelled.");
            }

            await unit.StockTransfers.UpdateAsync(row, ct).ConfigureAwait(false);
        }
        else
        {
            var row = await unit.StockDocuments.FirstOrDefaultAsync(item => item.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null || !row.Cancel(Actor, command.Request.Reason, now))
            {
                return Fail("Posted stock documents cannot be rejected or edited. Use a reviewed correction.");
            }

            await unit.StockDocuments.UpdateAsync(row, ct).ConfigureAwait(false);
        }

        return await SaveAsync(command.Id, ct).ConfigureAwait(false);
    }, ct);
}
