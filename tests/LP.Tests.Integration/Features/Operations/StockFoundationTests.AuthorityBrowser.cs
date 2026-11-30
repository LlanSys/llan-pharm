using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using LP.Api.Configuration;
using LP.Api.Extensions;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    [Fact]
    [Trait("Category", "BrowserAcceptance")]
    public async Task PublishedTillDownloadsRealSignedAllocationAndReopensOffline()
    {
        using var data = await Prepare();
        await Open(data, 100);
        var invitation = await SendAuthority<EnrollmentInvitationResponse>(data.Creator, "/api/v1/operations/enrollments", new IssueEnrollmentRequest(data.BranchId, "Allocation till"));
        var repository = new DirectoryInfo(AppContext.BaseDirectory);

        while (repository is not null && !File.Exists(Path.Combine(repository.FullName, "LlanPharm.slnx")))
        {
            repository = repository.Parent;
        }
        Assert.NotNull(repository);
        var root = repository.FullName;
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(server => server.Listen(IPAddress.Loopback, 0));
        await using var host = builder.Build();
        host.UseSecurityHeaders();
        host.UsePublishedTill(new TillHostingSettings { Enabled = true, PublishedPath = Path.Combine(root, "artifacts", "till", "wwwroot") });
        using var api = factory.CreateClient();
        var open = new OpenAuthorityWindowRequest(Guid.CreateVersion7(), invitation.DeviceId, "BROWSER-SHIFT", 720);
        var grantId = Guid.CreateVersion7();
        async Task Forward(HttpContext context)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, context.Request.Path.Value);
            request.Headers.Add("X-Tenant-Id", context.Request.Headers["X-Tenant-Id"].ToString());
            request.Content = new StreamContent(context.Request.Body);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            using var response = await api.SendAsync(request, context.RequestAborted);

            if (context.Request.Path == "/api/v1/operations/pairing" && response.IsSuccessStatusCode)
            {
                var window = await Post(data.Creator, "authority/windows", open);
                await Post(data.Creator, "authority/allocations", new IssueStockAllocationRequest(grantId, window, data.LocationId, data.BatchId, 40, "BROWSER-BUDGET"));
            }
            context.Response.StatusCode = (int)response.StatusCode;
            context.Response.ContentType = "application/json";
            await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
        }
        host.MapPost("/api/v1/operations/pairing", Forward);
        host.MapPost(DeliveryRoot + "challenge", Forward);
        host.MapPost(DeliveryRoot + "download", Forward);
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        await host.StartAsync(timeout.Token);

        try
        {
            var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("LLANPHARM_NODE") ?? "node")
            {
                WorkingDirectory = root,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            start.ArgumentList.Add(Path.Combine(root, "tests", "LP.Tests.Browser", "stock-authority-acceptance.mjs"));
            start.Environment["LP_TEST_TILL_ORIGIN"] = host.Urls.Single();
            start.Environment["LP_TEST_PAIRING_CODE"] = $"{data.Tenant:D}.{invitation.DeviceId:D}.{invitation.Token}";
            using var process = Process.Start(start)!;
            var stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var stderr = process.StandardError.ReadToEndAsync(timeout.Token);

            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                // Stop only this test-owned browser child if acceptance exceeds its deadline.
                process.Kill(entireProcessTree: true);
                throw;
            }
            Assert.True(process.ExitCode == 0, await stderr);
            using var proof = JsonDocument.Parse(await stdout);
            Assert.Equal(40, proof.RootElement.GetProperty("quantity").GetInt64());
            Assert.True(proof.RootElement.GetProperty("reopenedOffline").GetBoolean());
            Assert.False(proof.RootElement.GetProperty("privateKeyExportable").GetBoolean());
        }
        finally { await host.StopAsync(CancellationToken.None); }
    }
}
