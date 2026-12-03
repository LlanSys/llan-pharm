using System.Net;
using System.Net.Http.Json;
using LP.Application.Features.Operations.StockJournal;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    [Fact]
    public async Task BatchRecallRetainsHeldStockAndCutsOffLaterInventoryEvidence()
    {
        using var data = await Prepare();
        await Open(data, 100);
        var clock = new AuthorityClock(TimeProvider.System.GetUtcNow());
        using var server = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<TimeProvider>(clock)));

        using var manager = AuthorityManager(server, data.Tenant);
        using var staff = await NewJournalStaff(data, server);
        using var device = await RegisterDevice(data, "Synthetic recall till", server);
        var (window, grants) = await ConsumableWindow(data, device, manager, 40);
        var authority = await AuthorizeJournalStaff(data, device, window, staff, manager);
        var earlier = JournalEntry(data, device, window, authority, staff, 1, new string('0', 64),
            clock.GetUtcNow().AddSeconds(1), new JournalLine(grants[0], 3));

        clock.Advance(TimeSpan.FromMinutes(10));
        var route = $"batches/{data.BatchId:D}/recall";
        var request = new RecallBatchRequest(Guid.CreateVersion7(), "SYNTHETIC-NOTICE", "Synthetic recall evidence");

        using (var viewer = Client(data.Tenant, "recall-viewer", "stock.view"))
        using (var denied = await viewer.PostAsJsonAsync(Root + route, request))
        {
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        }

        await Post(manager, route, request);
        Assert.Equal(data.BatchId, await Post(manager, route, request));

        using (var changed = await manager.PostAsJsonAsync(Root + route, request with { Reason = "Different evidence" }))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, changed.StatusCode);
        }

        using (var release = await manager.PostAsJsonAsync(Root + $"batches/{data.BatchId:D}/restriction",
            new BatchRestrictionRequest(Guid.CreateVersion7(), false, "Routine release")))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, release.StatusCode);
        }

        using (var allocate = await manager.PostAsJsonAsync(Root + "authority/allocations",
            new IssueStockAllocationRequest(Guid.CreateVersion7(), window, data.LocationId, data.BatchId, 1, "AFTER-RECALL")))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, allocate.StatusCode);
        }

        var batch = Assert.Single((await Read<BatchResponse>(manager, "batches")).Items);
        Assert.True(batch.IsBlocked);
        Assert.Equal("SYNTHETIC-NOTICE", batch.RecallReference);
        var cutoff = Assert.IsType<DateTimeOffset>(batch.RecalledAt);
        var proof = await JournalProof(device, data.Tenant, window, "inspect", "inspect");
        var inspected = JournalWatermark(await SendAuthority<JournalSignedResponse>(device.Client, JournalRoot + "inspect", proof));
        var held = Assert.Single(inspected.Grants);
        Assert.Equal("RestrictedHeld", held.State);
        Assert.Equal(cutoff, held.RecalledAt);
        Assert.Equal(40, Assert.Single((await Read<BalanceResponse>(manager, "balances")).Items).HeldQuantity);

        var atCutoff = JournalEntry(data, device, window, authority, staff, 2, InventoryJournalProtocol.EntryHash(earlier),
            cutoff, new JournalLine(grants[0], 2));

        using (var rejected = await device.Client.PostAsJsonAsync(JournalRoot + "upload",
            await UploadRequest(device, data.Tenant, window, earlier, atCutoff)))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, rejected.StatusCode);
        }
        Assert.Equal(100, Assert.Single((await Read<BalanceResponse>(manager, "balances")).Items).Quantity);
        var accepted = JournalWatermark(await SendAuthority<JournalSignedResponse>(device.Client, JournalRoot + "upload",
            await UploadRequest(device, data.Tenant, window, earlier)));

        Assert.Equal(1, accepted.AcceptedSequence);
        var position = Assert.Single((await Read<BalanceResponse>(manager, "balances")).Items);
        Assert.Equal(97, position.Quantity);
        Assert.Equal(37, position.HeldQuantity);
        var settlement = await SettlementRequest(device, data.Tenant, window, grants, 1, accepted.AcceptedHash);
        await SendAuthority<JournalSignedResponse>(device.Client, JournalRoot + "settle", settlement);
        Assert.Equal(0, Assert.Single((await Read<BalanceResponse>(manager, "balances")).Items).HeldQuantity);
        Assert.NotNull(Assert.Single((await Read<BatchResponse>(manager, "batches")).Items).RecalledAt);
    }
}
