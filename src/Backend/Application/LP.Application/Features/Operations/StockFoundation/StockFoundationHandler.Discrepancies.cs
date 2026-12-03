using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Operations.StockFoundation;

internal sealed partial class StockFoundationHandler
{
    public Task<AppResponse<Guid>> Handle(ReportTransferDiscrepancyCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var request = command.Request;
            const string kind = "TransferShortageReported";
            var canonical = Canonical(request);
            var replay = await InventoryWorkReplayAsync(request.OperationId, kind, command.Id, canonical, ct).ConfigureAwait(false);

            if (replay is not null)
            {
                return replay;
            }

            var row = await unit.StockTransfers.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);
            var line = row?.Lines.SingleOrDefault(x => x.BatchId == request.BatchId);

            if (row?.IssuedAt is null || line is null || request.Quantity > line.Receivable || line.Disputed != 0)
            {
                return Fail("Report an unresolved shortage only against an issued batch with undisputed transit stock.");
            }

            var reference = request.Reference.Trim().ToUpperInvariant();

            if (await unit.TransferDiscrepancies.AnyAsync(x => x.TransferLineId == line.Id && x.Reference == reference, ct)
                .ConfigureAwait(false))
            {
                return Fail("This shortage reference was already reported for the transfer batch.");
            }

            if (!line.ReportShortage(request.Quantity))
            {
                return Fail("The shortage exceeds the receivable transit quantity.");
            }

            var now = Now;
            var report = new TransferDiscrepancy(request.OperationId, line.Id, request.Quantity, reference,
                request.Reason, Actor, now)
            {
                TenantId = tenant.TenantId
            };

            await unit.TransferDiscrepancies.CreateAsync(report, ct).ConfigureAwait(false);
            await unit.StockTransfers.UpdateAsync(row, ct).ConfigureAwait(false);
            await RecordInventoryWorkAsync(request.OperationId, kind, row.Id, canonical, now, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(ReviewTransferDiscrepancyCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var request = command.Request;
            const string kind = "TransferShortageReviewed";
            var canonical = Canonical(command);
            var replay = await InventoryWorkReplayAsync(request.OperationId, kind, command.Id, canonical, ct).ConfigureAwait(false);

            if (replay is not null)
            {
                return replay;
            }

            var report = await unit.TransferDiscrepancies.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

            if (report is null || !report.CanReview(Actor))
            {
                return Fail("A different authorized reviewer must resolve the open shortage.");
            }

            var row = await unit.StockTransfers.FirstOrDefaultAsync(x => x.Id == command.TransferId, ct).ConfigureAwait(false);
            var line = row?.Lines.SingleOrDefault(x => x.Id == report.TransferLineId);

            if (row?.IssuedAt is null || line is null || !line.ResolveShortage(report.Quantity, request.ConfirmLoss))
            {
                return Fail("This report does not match open transit custody for the selected transfer.");
            }

            var now = Now;
            report.Review(Actor, request.ConfirmLoss, request.Evidence, now);
            await unit.TransferDiscrepancies.UpdateAsync(report, ct).ConfigureAwait(false);
            await unit.StockTransfers.UpdateAsync(row, ct).ConfigureAwait(false);
            await RecordInventoryWorkAsync(request.OperationId, kind, report.Id, canonical, now, ct).ConfigureAwait(false);
            return await SaveAsync(report.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<PageResponse<TransferDiscrepancyResponse>>> Handle(GetTransferDiscrepanciesQuery query,
        CancellationToken ct)
    {
        var transfer = await unit.StockTransfers.FirstOrDefaultAsync(x => x.Id == query.TransferId, ct).ConfigureAwait(false);

        if (transfer is null)
        {
            return AppResponses.Failure<PageResponse<TransferDiscrepancyResponse>>("The transfer is unavailable.");
        }

        var lines = transfer.Lines.ToDictionary(x => x.Id);
        var ids = lines.Keys.ToArray();
        var rows = await unit.TransferDiscrepancies.ListAsync(q => q.Where(x => ids.Contains(x.TransferLineId))
            .OrderByDescending(x => x.Id).Skip(query.Page * 50).Take(51), ct).ConfigureAwait(false);

        var results = rows.Select(x =>
        {
            var line = lines[x.TransferLineId];
            return new TransferDiscrepancyResponse(x.Id, line.BatchId, line.ProductSnapshot, x.Quantity, x.Reference,
                x.Reason, x.CreatedBy, x.ReportedAt, x.ConfirmedLoss, x.ReviewedBy, x.ReviewedAt, x.ReviewEvidence);
        }).ToArray();

        return AppResponses.Success(Page(results));
    }
}
