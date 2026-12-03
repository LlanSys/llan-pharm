using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LP.Api.Configuration;
using LP.Api.Extensions;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    [Theory]
    [InlineData("recovery")]
    [InlineData("storage")]
    [InlineData("expiry")]
    [InlineData("recall-fefo")]
    [InlineData("catalog-policy")]
    [Trait("Category", "BrowserAcceptance")]
    public async Task PublishedInventoryTillProvesStaffUseAndReconciliation(string scenario)
    {
        using var data = await Prepare();
        await Open(data, 100);
        var earlyBatch = Guid.Empty;
        var undatedBatch = Guid.Empty;
        using var otherTill = scenario == "recall-fefo" ? await RegisterDevice(data, "Other FEFO till") : null;

        if (otherTill is not null)
        {
            earlyBatch = await Post(data.Creator, "batches", new CreateBatchRequest(data.OwnerId, data.ProductId, "LOT-EARLY", Future(10)));
            var opening = await Post(data.Creator, "documents", Document(data.LocationId, earlyBatch, "Opening", "FEFO-EARLY", 30));
            await Post(data.Reviewer, $"documents/{opening:D}/post", new ApprovalRequest("Synthetic early lot quantity"));
            var otherWindow = Guid.CreateVersion7();
            await Post(data.Creator, "authority/windows", new OpenAuthorityWindowRequest(otherWindow, otherTill.Id, "OTHER-FEFO", 720, true));
            await Post(data.Creator, "authority/allocations", new IssueStockAllocationRequest(Guid.CreateVersion7(),
                otherWindow, data.LocationId, earlyBatch, 20, "OTHER-EARLY"));
        }

        if (scenario == "catalog-policy")
        {
            var route = $"products/{data.ProductId:D}/changes";
            var terms = new CatalogProductTerms("Synthetic stock", "Synthetic browser policy", "2", "Test only",
                true, null, 5, false);

            var change = await Post(data.Creator, route, new ProposeCatalogProductChangeRequest(Guid.CreateVersion7(),
                1, "Revise", terms, "Synthetic undated and full-pack policy"));

            await Post(data.Reviewer, route + $"/{change:D}/review",
                new ReviewCatalogProductChangeRequest(Guid.CreateVersion7(), true, "Synthetic browser policy checked"));

            undatedBatch = await Post(data.Creator, "batches", new CreateBatchRequest(data.OwnerId, data.ProductId, "LOT-UNDATED", null, true));
            var draft = await Post(data.Creator, "documents", Document(data.LocationId, undatedBatch, "Opening", "UNDATED-BROWSER", 30));
            await Post(data.Reviewer, $"documents/{draft:D}/post", new ApprovalRequest("Synthetic undated lot opened"));
        }

        using var staff = await NewJournalStaff(data);
        await Post(data.Creator, "authority/staff-assignments", new AssignOfflineStaffRequest(Guid.CreateVersion7(), data.BranchId, staff.ActorId, "Reviewed browser actor"));
        var invitation = await SendAuthority<EnrollmentInvitationResponse>(data.Creator, "/api/v1/operations/enrollments", new IssueEnrollmentRequest(data.BranchId, "Inventory browser till"));
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "LlanPharm.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        var root = directory.FullName;
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(server => server.Listen(IPAddress.Loopback, 0));
        await using var host = builder.Build();
        host.UseSecurityHeaders();
        host.UsePublishedTill(new TillHostingSettings { Enabled = true, PublishedPath = Path.Combine(root, "artifacts", "till", "wwwroot") });
        using var api = factory.CreateClient();
        var window = Guid.CreateVersion7();
        var grant = Guid.CreateVersion7();
        var lostUpload = 0;
        var lostSettlement = 0;
        async Task Forward(HttpContext context)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, context.Request.Path.Value);
            request.Headers.Add("X-Tenant-Id", context.Request.Headers["X-Tenant-Id"].ToString());
            request.Content = new StreamContent(context.Request.Body);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            using var response = await api.SendAsync(request, context.RequestAborted);

            if (context.Request.Path == "/api/v1/operations/pairing" && response.IsSuccessStatusCode)
            {
                await Post(data.Creator, "authority/windows", new OpenAuthorityWindowRequest(window, invitation.DeviceId, "BROWSER-INVENTORY", 720, true));
                await Post(data.Creator, "authority/allocations", new IssueStockAllocationRequest(grant, window, data.LocationId, data.BatchId, 40, "BROWSER-GRANT"));

                if (earlyBatch != Guid.Empty)
                {
                    await Post(data.Creator, "authority/allocations", new IssueStockAllocationRequest(Guid.CreateVersion7(),
                        window, data.LocationId, earlyBatch, 3, "BROWSER-EARLY"));
                }

                if (undatedBatch != Guid.Empty)
                {
                    await Post(data.Creator, "authority/allocations", new IssueStockAllocationRequest(Guid.CreateVersion7(),
                        window, data.LocationId, undatedBatch, 15, "BROWSER-UNDATED"));
                }
            }

            if (scenario == "recovery" && response.IsSuccessStatusCode &&
                ((context.Request.Path == JournalRoot + "upload" && Interlocked.Exchange(ref lostUpload, 1) == 0)
                || (context.Request.Path == JournalRoot + "settle" && Interlocked.Exchange(ref lostSettlement, 1) == 0)))
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return;
            }
            context.Response.StatusCode = (int)response.StatusCode;
            context.Response.ContentType = "application/json";
            await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
        }
        host.MapPost("/api/v1/operations/pairing", Forward);
        host.MapPost(DeliveryRoot + "challenge", Forward);
        host.MapPost(DeliveryRoot + "download", Forward);

        foreach (var action in new[] { "inspect", "upload", "settle" })
        {
            host.MapPost(JournalRoot + action, Forward);
        }
        // Test-only bridge: real MFA/permission-protected self-authorization by the actual synthetic human account.
        host.MapPost("/test/authorize-inventory-staff", async (HttpContext context) =>
        {
            var key = await context.Request.ReadFromJsonAsync<StaffKeyRequest>(context.RequestAborted);
            Assert.NotNull(key);
            var id = await Post(staff.Client, "authority/staff-authorities", key);
            var response = await staff.Client.GetFromJsonAsync<AppResponse<StockSignedEnvelope>>(Root + $"authority/staff-authorities/{id:D}", context.RequestAborted);
            Assert.True(response!.IsSuccess);
            await context.Response.WriteAsJsonAsync(response.Data, context.RequestAborted);
        });

        if (scenario == "recall-fefo")
        {
            host.MapPost("/test/recall-inventory-batch", async () =>
            {
                await Post(data.Reviewer, $"batches/{data.BatchId:D}/recall",
                    new RecallBatchRequest(Guid.CreateVersion7(), "SYNTHETIC-TILL-NOTICE", "Synthetic browser recall"));
            });
        }

        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        await host.StartAsync(timeout.Token);

        try
        {
            var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("LLANPHARM_NODE") ?? "node") { WorkingDirectory = root, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            start.ArgumentList.Add(Path.Combine(root, "tests", "LP.Tests.Browser", "inventory-journal-acceptance.mjs"));
            start.Environment["LP_TEST_TILL_ORIGIN"] = host.Urls.Single();
            start.Environment["LP_TEST_PAIRING_CODE"] = $"{data.Tenant:D}.{invitation.DeviceId:D}.{invitation.Token}";
            start.Environment["LP_JOURNAL_SCENARIO"] = scenario;
            using var process = Process.Start(start)!;
            var stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var stderr = process.StandardError.ReadToEndAsync(timeout.Token);

            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException) { process.Kill(entireProcessTree: true); throw; }
            Assert.True(process.ExitCode == 0, await stderr);
            using var evidence = JsonDocument.Parse(await stdout);
            Assert.True(evidence.RootElement.GetProperty("passed").GetBoolean());
            var balances = (await Read<BalanceResponse>(data.Creator, "balances")).Items;
            var balance = Assert.Single(balances, x => x.BatchId == data.BatchId);
            Assert.Equal(scenario switch { "expiry" => 100, "storage" or "catalog-policy" => 60, "recall-fefo" => 98, _ => 95 }, balance.Quantity);
            Assert.Equal(scenario switch { "expiry" => 40, "recall-fefo" => 38, _ => 0 }, balance.HeldQuantity);

            if (scenario == "recall-fefo")
            {
                var earlier = Assert.Single(balances, x => x.BatchId == earlyBatch);
                Assert.Equal(27, earlier.Quantity);
                Assert.Equal(20, earlier.HeldQuantity);
            }

            if (scenario == "catalog-policy")
            {
                var undated = Assert.Single(balances, x => x.BatchId == undatedBatch);
                Assert.Null(undated.ExpiryDate);
                Assert.Equal(25, undated.Quantity);
                Assert.Equal(0, undated.HeldQuantity);
            }

            if (scenario == "recovery")
            {
                Assert.Equal(1, lostUpload);
                Assert.Equal(1, lostSettlement);
            }
        }
        finally { await host.StopAsync(CancellationToken.None); }
    }
}
