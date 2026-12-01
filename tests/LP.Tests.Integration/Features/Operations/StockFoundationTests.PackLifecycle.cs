using System.Net;
using System.Net.Http.Json;
using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Persistence.Features.Operations.DataContext;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    [Fact]
    public async Task PackLifecyclePublishesOneWinnerAndFencesOldDraftsWithoutChangingPostings()
    {
        using var data = await Prepare();
        var opening = new CreateStockDocumentRequest(Guid.CreateVersion7(), data.LocationId, "Opening", "PACK-INITIAL",
            "Synthetic count", [new(data.BatchId, 2, data.PackId, 0)]);

        var posted = await Post(data.Creator, "documents", opening);
        await Post(data.Reviewer, $"documents/{posted:D}/post", new ApprovalRequest("Synthetic count reviewed"));
        var before = opening with { OperationId = Guid.CreateVersion7(), Kind = "Receipt", Reference = "PACK-OLD-DRAFT" };
        var stale = await Post(data.Creator, "documents", before);
        var oldFormat = await Post(data.Creator, "documents",
            before with { OperationId = Guid.CreateVersion7(), Reference = "PACK-LEGACY-DRAFT" });

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var options = scope.ServiceProvider.GetRequiredService<DbContextOptions<OperationsPostgreSqlDBContext>>();
            await using var db = new OperationsPostgreSqlDBContext(options, TimeProvider.System,
                new JournalTenant(data.Tenant), new EvidenceTestActor("pack-lifecycle-fixture"));

            var line = await db.Set<StockDocumentLine>().SingleAsync(x => x.DocumentId == oldFormat);
            db.Entry(line).Property(x => x.PackId).CurrentValue = null;
            await db.SaveChangesAsync();
        }

        var changes = $"packs/{data.PackId:D}/changes";
        var proposal = new ProposeProductPackChangeRequest(Guid.CreateVersion7(), "Revise", "One hundred and twenty", 120, "Synthetic pack sheet correction");
        var first = await Post(data.Creator, changes, proposal);
        Assert.Equal(first, await Post(data.Creator, changes, proposal));
        var second = await Post(data.Creator, changes, proposal with
        {
            OperationId = Guid.CreateVersion7(), Name = "One hundred and fifty", UnitsPerPack = 150
        });

        var firstRoute = changes + $"/{first:D}/review";
        var secondRoute = changes + $"/{second:D}/review";
        var approval = new ReviewProductPackChangeRequest(Guid.CreateVersion7(), true, "Synthetic source reviewed");

        using (var self = await data.Creator.PostAsJsonAsync(Root + firstRoute, approval))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, self.StatusCode);
        }

        using (var manager = Client(data.Tenant, "pack-proposer", "catalog.manage,catalog.view"))
        using (var withoutApproval = await manager.PostAsJsonAsync(Root + firstRoute, approval))
        {
            Assert.Equal(HttpStatusCode.Forbidden, withoutApproval.StatusCode);
        }

        var secondApproval = approval with { OperationId = Guid.CreateVersion7() };
        var attempts = await Task.WhenAll(data.Reviewer.PostAsJsonAsync(Root + firstRoute, approval),
            data.Reviewer.PostAsJsonAsync(Root + secondRoute, secondApproval));

        using var firstResponse = attempts[0];
        using var secondResponse = attempts[1];
        Assert.Single(attempts, x => x.IsSuccessStatusCode);
        Assert.Single(attempts, x => x.StatusCode == HttpStatusCode.UnprocessableEntity);
        var firstWon = firstResponse.IsSuccessStatusCode;
        var approvedRoute = firstWon ? firstRoute : secondRoute;
        var approvedOperation = firstWon ? approval : secondApproval;
        var replacement = await Post(data.Reviewer, approvedRoute, approvedOperation);
        Assert.NotEqual(data.PackId, replacement);
        var factor = firstWon ? 120 : 150;

        var scan = await data.Creator.GetFromJsonAsync<AppResponse<PackResponse>>(Root + "barcode?code=syn-100");
        Assert.Equal(replacement, scan!.Data!.Id);
        Assert.Equal(2, scan.Data.Version);
        Assert.Equal(factor, scan.Data.UnitsPerPack);
        var current = Assert.Single((await Read<PackResponse>(data.Creator, "packs")).Items);
        Assert.Equal(replacement, current.Id);
        Assert.Equal("SYN-100", current.Barcode);
        var all = (await Read<PackResponse>(data.Creator, "packs?includeEnded=true")).Items;
        var original = Assert.Single(all, x => x.Id == data.PackId);
        Assert.NotNull(original.EndedAt);
        Assert.Equal(100, original.UnitsPerPack);
        Assert.Equal(1, original.Version);

        Assert.Equal(stale, await Post(data.Creator, "documents", before));

        using (var outdated = await data.Reviewer.PostAsJsonAsync(Root + $"documents/{stale:D}/post",
            new ApprovalRequest("Stale pack draft")))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, outdated.StatusCode);
        }

        using (var oldDraft = await data.Reviewer.PostAsJsonAsync(Root + $"documents/{oldFormat:D}/post",
            new ApprovalRequest("Legacy stale pack draft")))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, oldDraft.StatusCode);
        }

        using (var oldPack = await data.Creator.PostAsJsonAsync(Root + "documents",
            before with { OperationId = Guid.CreateVersion7(), Reference = "PACK-OLD-SELECTION" }))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, oldPack.StatusCode);
        }

        var after = before with { OperationId = Guid.CreateVersion7(), Reference = "PACK-RERECORDED",
            Lines = [new(data.BatchId, 2, replacement, 0)] };

        var receipt = await Post(data.Creator, "documents", after);
        await Post(data.Reviewer, $"documents/{receipt:D}/post", new ApprovalRequest("Current pack checked"));
        var reports = (await Read<StockDocumentResponse>(data.Creator, "documents")).Items;
        var previousLine = Assert.Single(Assert.Single(reports, x => x.Id == posted).Lines);
        Assert.Equal(200, previousLine.Delta);
        Assert.Equal(100, previousLine.PackFactor);
        Assert.Equal(1, previousLine.PackVersion);
        var currentLine = Assert.Single(Assert.Single(reports, x => x.Id == receipt).Lines);
        Assert.Equal(factor * 2, currentLine.Delta);
        Assert.Equal(2, currentLine.PackVersion);
        var quantity = Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items);
        Assert.Equal(200 + factor * 2, quantity.Quantity);
        Assert.Equal(quantity.Quantity, quantity.LedgerQuantity);

        var nextRoute = $"packs/{replacement:D}/changes";
        var next = await Post(data.Creator, nextRoute, proposal with { OperationId = Guid.CreateVersion7(), Name = "Corrected pack label" });
        var versionThree = await Post(data.Reviewer, nextRoute + $"/{next:D}/review", approvedOperation with { OperationId = Guid.CreateVersion7() });
        var third = Assert.Single((await Read<PackResponse>(data.Creator, "packs")).Items);
        Assert.Equal(versionThree, third.Id);
        Assert.Equal(3, third.Version);
        Assert.Equal(3, (await Read<ProductPackChangeResponse>(data.Creator, $"packs/{third.Id:D}/changes")).Items.Count);
    }

    [Fact]
    public async Task PackLifecycleRetainsRejectionAndRetirementAndKeepsBarcodesTenantScoped()
    {
        using var data = await Prepare();
        using var foreign = await Prepare();
        var route = $"packs/{data.PackId:D}/changes";
        var retirement = new ProposeProductPackChangeRequest(Guid.CreateVersion7(), "Retire", null, null, "Synthetic vendor withdrawal");

        using (var outside = await foreign.Reviewer.PostAsJsonAsync(Root + route, retirement))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, outside.StatusCode);
        }

        using (var absent = await foreign.Reviewer.GetAsync(Root + route))
        {
            Assert.Equal(HttpStatusCode.NotFound, absent.StatusCode);
        }

        var denied = await Post(data.Creator, route, retirement);
        var reject = new ReviewProductPackChangeRequest(Guid.CreateVersion7(), false, "Synthetic evidence incomplete");
        await Post(data.Reviewer, route + $"/{denied:D}/review", reject);
        Assert.Equal(data.PackId, Assert.Single((await Read<PackResponse>(data.Creator, "packs")).Items).Id);
        var retire = await Post(data.Creator, route, retirement with { OperationId = Guid.CreateVersion7() });
        await Post(data.Reviewer, route + $"/{retire:D}/review", reject with
        {
            OperationId = Guid.CreateVersion7(), Approve = true, Evidence = "Synthetic withdrawal confirmed"
        });

        using var missing = await data.Creator.GetAsync(Root + "barcode?code=SYN-100");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Empty((await Read<PackResponse>(data.Creator, "packs")).Items);
        Assert.Equal(foreign.PackId, Assert.Single((await Read<PackResponse>(foreign.Creator, "packs")).Items).Id);

        using (var duplicate = await data.Reviewer.PostAsJsonAsync(Root + "packs",
            new CreatePackRequest(data.ProductId, "Reused barcode", 20, "each", "syn-100")))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, duplicate.StatusCode);
        }

        var items = (await Read<ProductPackChangeResponse>(data.Creator, route)).Items;
        Assert.False(Assert.Single(items, x => x.Id == denied).Approved);
        Assert.True(Assert.Single(items, x => x.Id == retire).Approved);
        Assert.NotNull(Assert.Single((await Read<PackResponse>(data.Creator, "packs?includeEnded=true")).Items).EndedAt);
    }
}
