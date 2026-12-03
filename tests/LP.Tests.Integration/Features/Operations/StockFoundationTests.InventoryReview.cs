using System.Net;
using System.Net.Http.Json;
using LP.Application.Features.Operations.StockJournal;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;

namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    [Fact]
    public async Task InventoryReviewReconcilesBlindCountWithTransferAndTillJournalBeforeApplyingOnlyVariance()
    {
        using var data = await Prepare();
        await Open(data, 100);
        var start = new StartStocktakeRequest(Guid.CreateVersion7(), data.LocationId, "COUNT-LIVE", [data.BatchId]);
        var stocktake = await Post(data.Creator, "stocktakes", start);
        Assert.Equal(stocktake, await Post(data.Creator, "stocktakes", start));

        var route = $"stocktakes/{stocktake:D}";
        var blind = await InventoryDetail<StocktakeResponse>(data.Creator, route);
        Assert.Null(Assert.Single(blind.Lines).CutoffQuantity);
        Assert.Null(Assert.Single(blind.Lines).ExpectedAtObservation);
        Assert.Null(Assert.Single(blind.Lines).Variance);
        Assert.Equal(stocktake, Assert.Single((await Read<StocktakeSummary>(data.Reviewer,
            $"stocktakes?locationId={data.LocationId:D}")).Items).Id);

        await ProductRequestDenied(data.Creator, "stocktakes", start with
        {
            OperationId = Guid.CreateVersion7(),
            Reference = "OVERLAP"
        });

        await ProductRequestDenied(data.Creator, "documents", Document(data.LocationId, data.BatchId, "Adjustment", "DURING-COUNT", 98));

        using var noMfa = Client(data.Tenant, "without-mfa", mfa: false);

        using (var response = await noMfa.GetAsync(Root + route))
        {
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        var transfer = await Post(data.Creator, "transfers", new CreateStockTransferRequest(Guid.CreateVersion7(),
            data.LocationId, data.DestinationId, "COUNT-MOVEMENT", [new(data.BatchId, 15)]));

        await Post(data.Reviewer, $"transfers/{transfer:D}/approve", new ApprovalRequest("Count movement reviewed"));
        await Post(data.Creator, $"transfers/{transfer:D}/issue", null);

        using var device = await RegisterDevice(data, "Stocktake till");
        using var staff = await NewJournalStaff(data);
        var (window, grants) = await ConsumableWindow(data, device, quantities: [10]);
        var authority = await AuthorizeJournalStaff(data, device, window, staff);
        var checkpoint = new StocktakeCheckpointRequest(Guid.CreateVersion7(), blind.CheckpointId);
        await ProductRequestDenied(data.Creator, route + "/checkpoint", checkpoint);

        var entry = JournalEntry(data, device, window, authority, staff, 1, new string('0', 64),
            TimeProvider.System.GetUtcNow(), new JournalLine(Assert.Single(grants), 5));

        var accepted = JournalWatermark(await SendAuthority<JournalSignedResponse>(device.Client, JournalRoot + "upload",
            await UploadRequest(device, data.Tenant, window, entry)));

        await SendAuthority<JournalSignedResponse>(device.Client, JournalRoot + "settle",
            await SettlementRequest(device, data.Tenant, window, grants, 1, accepted.AcceptedHash));

        var submit = new SubmitStocktakeRequest(Guid.CreateVersion7(), blind.CheckpointId, [new(data.BatchId, 78)]);
        await ProductRequestDenied(data.Creator, route + "/submit", submit);
        await ProductRequestDenied(data.Reviewer, route + "/checkpoint", checkpoint);
        await Post(data.Creator, route + "/checkpoint", checkpoint);
        Assert.Equal(stocktake, await Post(data.Creator, route + "/checkpoint", checkpoint));

        var refreshed = await InventoryDetail<StocktakeResponse>(data.Creator, route);
        Assert.Null(Assert.Single(refreshed.Lines).ExpectedAtObservation);
        Assert.Equal(blind.Summary.Cutoff, refreshed.Summary.Cutoff);
        await Post(data.Creator, route + "/submit", submit with
        {
            CheckpointId = refreshed.CheckpointId
        });

        var counted = Assert.Single((await InventoryDetail<StocktakeResponse>(data.Reviewer, route)).Lines);
        Assert.Equal(100, counted.CutoffQuantity);
        Assert.Equal(-20, counted.NetMovementsToObservation);
        Assert.Equal(80, counted.ExpectedAtObservation);
        Assert.Equal(78, counted.CountedQuantity);
        Assert.Equal(-2, counted.Variance);

        var laterReceipt = await Post(data.Creator, "documents", Document(data.LocationId, data.BatchId, "Receipt", "COUNT-AFTER", 10));
        await Post(data.Reviewer, $"documents/{laterReceipt:D}/post", new ApprovalRequest("Independent receipt review"));
        var decision = new ReviewStocktakeRequest(Guid.CreateVersion7(), true, "Reviewed cutoff and actual variance",
            [new(data.BatchId, "Unexplained")]);

        await ProductRequestDenied(data.Creator, route + "/review", decision);
        await ProductRequestDenied(data.Reviewer, route + "/review", decision with
        {
            Reasons = []
        });

        Assert.Equal(stocktake, await Post(data.Reviewer, route + "/review", decision));
        Assert.Equal(stocktake, await Post(data.Reviewer, route + "/review", decision));

        var reviewed = await InventoryDetail<StocktakeResponse>(data.Reviewer, route);
        Assert.True(reviewed.Summary.Approved);
        Assert.Equal("stock-reviewer", reviewed.ReviewedBy);
        Assert.Equal("Unexplained", Assert.Single(reviewed.Lines).Reason);
        var balance = Assert.Single((await Read<BalanceResponse>(data.Creator, $"balances?locationId={data.LocationId:D}")).Items);
        Assert.Equal(88, balance.Quantity);
        Assert.Equal(balance.Quantity, balance.LedgerQuantity);
        Assert.Equal(-2, Assert.Single((await Read<MovementResponse>(data.Reviewer, "movements")).Items,
            x => x.OperationId == decision.OperationId).Delta);
    }

    [Fact]
    public async Task InventoryReviewSeparatesPartialDispatchQuarantineReceiptAndReviewedTransitLoss()
    {
        using var data = await Prepare();
        await Open(data, 200);
        var id = await Post(data.Creator, "transfers", new CreateStockTransferRequest(Guid.CreateVersion7(),
            data.LocationId, data.DestinationId, "PARTIAL-DISPATCH", [new(data.BatchId, 60)]));

        var route = $"transfers/{id:D}";
        await Post(data.Reviewer, route + "/approve", new ApprovalRequest("Approved up to 60 units"));
        var dispatch = new DispatchStockTransferRequest(Guid.CreateVersion7(), [new(data.BatchId, 40)]);
        await ProductRequestDenied(data.Creator, route + "/dispatch", dispatch with
        {
            Lines = [new(data.BatchId, 61)]
        });

        Assert.Equal(id, await Post(data.Creator, route + "/dispatch", dispatch));
        Assert.Equal(id, await Post(data.Creator, route + "/dispatch", dispatch));
        await ProductRequestDenied(data.Creator, route + "/dispatch", dispatch with
        {
            OperationId = Guid.CreateVersion7()
        });

        await Post(data.Creator, route + "/receive", new ReceiveStockTransferRequest(Guid.CreateVersion7(), "HEALTHY",
            [new(data.BatchId, 15)]));

        await Post(data.Creator, route + "/receive", new ReceiveStockTransferRequest(Guid.CreateVersion7(), "DAMAGED",
            [new(data.BatchId, 5)], data.QuarantineId));

        var missing = new ReportTransferDiscrepancyRequest(Guid.CreateVersion7(), data.BatchId, 20, "MISSING",
            "Receiver and carrier counted twenty missing");

        await Post(data.Creator, route + "/discrepancies", missing);
        await Post(data.Creator, route + "/discrepancies", missing);
        await ProductRequestDenied(data.Creator, route + "/receive", new ReceiveStockTransferRequest(Guid.CreateVersion7(),
            "UNRESOLVED", [new(data.BatchId, 1)]));

        var unresolved = Assert.Single(Assert.Single((await Read<StockTransferResponse>(data.Creator, "transfers")).Items).Lines);
        Assert.Equal(40, unresolved.Dispatched);
        Assert.Equal(20, unresolved.Received);
        Assert.Equal(20, unresolved.InTransit);
        Assert.Equal(20, unresolved.Disputed);
        Assert.Equal(0, unresolved.Lost);

        var reportRoute = route + $"/discrepancies/{missing.OperationId:D}/review";
        var reopen = new ReviewTransferDiscrepancyRequest(Guid.CreateVersion7(), false, "Carrier locating consignment");
        await ProductRequestDenied(data.Creator, reportRoute, reopen);
        await Post(data.Reviewer, reportRoute, reopen);
        Assert.Equal(missing.OperationId, await Post(data.Reviewer, reportRoute, reopen));
        await Post(data.Creator, route + "/receive", new ReceiveStockTransferRequest(Guid.CreateVersion7(), "FOUND",
            [new(data.BatchId, 4)]));

        var loss = missing with
        {
            OperationId = Guid.CreateVersion7(),
            Quantity = 16,
            Reference = "CONFIRMED-SHORTAGE"
        };

        await Post(data.Creator, route + "/discrepancies", loss);
        await Post(data.Reviewer, route + $"/discrepancies/{loss.OperationId:D}/review",
            new ReviewTransferDiscrepancyRequest(Guid.CreateVersion7(), true, "Carrier investigation confirmed sixteen lost"));

        var final = Assert.Single(Assert.Single((await Read<StockTransferResponse>(data.Creator, "transfers")).Items).Lines);
        Assert.Equal(0, final.InTransit);
        Assert.Equal(0, final.Disputed);
        Assert.Equal(16, final.Lost);
        Assert.Equal(24, final.Received);
        Assert.Equal(2, (await Read<TransferDiscrepancyResponse>(data.Reviewer, route + "/discrepancies")).Items.Count);

        var stock = (await Read<BalanceResponse>(data.Reviewer, "balances")).Items;
        Assert.Equal(160, Assert.Single(stock, x => x.LocationId == data.LocationId).Quantity);
        Assert.Equal(19, Assert.Single(stock, x => x.LocationId == data.DestinationId).Quantity);
        Assert.Equal(5, Assert.Single(stock, x => x.LocationId == data.QuarantineId).Quantity);
        Assert.Equal(200, stock.Sum(x => x.Quantity) + final.InTransit + final.Lost);
    }

    [Fact]
    public async Task InventoryReviewExplainsReorderPositionsAndWithholdsExactProposalForUnsettledTills()
    {
        using var data = await Prepare();
        await Open(data, 100);
        var shipment = await Post(data.Creator, "transfers", new CreateStockTransferRequest(Guid.CreateVersion7(),
            data.LocationId, data.DestinationId, "INBOUND", [new(data.BatchId, 30)]));

        await Post(data.Reviewer, $"transfers/{shipment:D}/approve", new ApprovalRequest("Inbound reviewed"));
        await Post(data.Creator, $"transfers/{shipment:D}/issue", null);
        await Post(data.Creator, $"transfers/{shipment:D}/discrepancies", new ReportTransferDiscrepancyRequest(
            Guid.CreateVersion7(), data.BatchId, 5, "INBOUND-MISSING", "Carrier is checking custody"));

        await Post(data.Creator, "transfers", new CreateStockTransferRequest(Guid.CreateVersion7(),
            data.LocationId, data.DestinationId, "PLANNED", [new(data.BatchId, 20)]));

        await Post(data.Creator, "documents", Document(data.DestinationId, data.BatchId, "Receipt", "PENDING", 7));

        var dest = $"reorder-proposal?locationId={data.DestinationId:D}&productId={data.ProductId:D}&minimum=30&target=60";
        var proposal = await InventoryDetail<ReorderProposalResponse>(data.Reviewer, dest);
        Assert.Equal(0m, proposal.Available);
        Assert.Equal(25m, proposal.EligibleInbound);
        Assert.Equal(5m, proposal.UnresolvedInbound);
        Assert.Equal(20m, proposal.PlannedInbound);
        Assert.Equal(7m, proposal.PendingReceipts);
        Assert.Equal(35m, proposal.ProposedUnits);
        Assert.Null(proposal.IncompleteReason);

        using var device = await RegisterDevice(data, "Reorder till");
        var (window, grants) = await ConsumableWindow(data, device, quantities: [10]);
        var source = $"reorder-proposal?locationId={data.LocationId:D}&productId={data.ProductId:D}&minimum=80&target=120";
        var incomplete = await InventoryDetail<ReorderProposalResponse>(data.Reviewer, source);
        Assert.Equal(70m, incomplete.EligibleOnHand);
        Assert.Equal(10m, incomplete.ReservedForTills);
        Assert.Equal(60m, incomplete.Available);
        Assert.Equal(1, incomplete.OpenTillWindows);
        Assert.Null(incomplete.ProposedUnits);
        Assert.Contains("unsettled", incomplete.IncompleteReason, StringComparison.OrdinalIgnoreCase);

        await SendAuthority<JournalSignedResponse>(device.Client, JournalRoot + "settle",
            await SettlementRequest(device, data.Tenant, window, grants, 0, new string('0', 64)));

        var settled = await InventoryDetail<ReorderProposalResponse>(data.Reviewer, source);
        Assert.NotNull(settled.LatestTillSettlementAt);
        Assert.Equal(0m, settled.ReservedForTills);
        Assert.Equal(50m, settled.ProposedUnits);
        Assert.Null(settled.IncompleteReason);
    }

    private static async Task<T> InventoryDetail<T>(HttpClient client, string route)
    {
        using var response = await client.GetAsync(Root + route);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<T>>())!.Data!;
    }
}
