using System.Net;
using System.Net.Http.Json;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    private const string ProfessionalRoot = "/api/v1/operations/professional-access/";
    private const string ProfessionalPermissions = "professional.access,professional.view,professional.manage,professional.verify,professional.approve,professional.review,professional.substitute,professional.release,professional.restricted";
    private async Task<ProfessionalFixture> ProfessionalSetup(bool approve = true, Action<IServiceCollection>? configure = null)
    {
        var data = await Prepare();
        var clock = new AuthorityClock(TimeProvider.System.GetUtcNow());
        var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            configure?.Invoke(services);
        }));

        var manager = await NewJournalStaff(data, host);
        var reviewer = await NewJournalStaff(data, host);
        var technologist = await NewJournalStaff(data, host);

        foreach (var user in new[] { manager, reviewer, technologist })
        {
            user.Client.DefaultRequestHeaders.Remove("X-Test-Permissions");
            user.Client.DefaultRequestHeaders.Add("X-Test-Permissions", ProfessionalPermissions);
        }
        var fixture = new ProfessionalFixture(data, host, clock, manager, reviewer, technologist);
        var now = clock.GetUtcNow();
        fixture.Credential = await ProPost(manager.Client, "credentials", new RecordProfessionalCredentialRequest(Guid.CreateVersion7(), reviewer.ActorId, "Pharmacist", "P-" + reviewer.ActorId, "LIC-P", now.AddDays(-1), now.AddDays(60), "Synthetic independent licence review"));
        fixture.TechCredential = await ProPost(manager.Client, "credentials", new RecordProfessionalCredentialRequest(Guid.CreateVersion7(), technologist.ActorId, "PharmaceuticalTechnologist", "PT-" + technologist.ActorId, "LIC-PT", now.AddDays(-1), now.AddDays(60), "Synthetic independent technologist review"));
        fixture.ReviewerDuty = await ProPost(manager.Client, "duties", new AssignBranchDutyRequest(Guid.CreateVersion7(), data.BranchId, reviewer.ActorId, "Professional", now.AddDays(60), "Synthetic branch assignment"));
        fixture.TechDuty = await ProPost(manager.Client, "duties", new AssignBranchDutyRequest(Guid.CreateVersion7(), data.BranchId, technologist.ActorId, "Professional", now.AddDays(60), "Synthetic branch assignment"));
        fixture.Permit = await ProPost(manager.Client, "premises", new RecordBranchPermitRequest(Guid.CreateVersion7(), data.BranchId, "PREMISES-" + data.BranchId, "PREMISES-LIC", "Synthetic reviewed setting", now.AddDays(-1), now.AddDays(60), "Synthetic premises review"));
        fixture.Policy = await ProPost(manager.Client, "policies", ProPolicy(fixture, 1, now.AddDays(30)));

        if (approve)
        {
            await ProPost(reviewer.Client, $"policies/{fixture.Policy:D}/approve", new ProfessionalReviewRequest(Guid.CreateVersion7(), fixture.Credential, "Synthetic responsible professional review"));
        }

        return fixture;
    }
    private static DraftProfessionalPolicyRequest ProPolicy(ProfessionalFixture f, int version, DateTimeOffset until)
    {
        return new(Guid.CreateVersion7(), f.Data.BranchId, version, f.Reviewer.ActorId, 15, 1, f.Clock.GetUtcNow().AddHours(-1), until, "Synthetic test scope only; actual clinical rules require the named professional reviewer.", "Synthetic source evidence, not PPB or patient data.");
    }

    private static async Task<Guid> ProPost(HttpClient client, string resource, object request)
    {
        using var response = await client.PostAsJsonAsync(ProfessionalRoot + resource, request);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        var result = await response.Content.ReadFromJsonAsync<AppResponse<Guid>>();
        Assert.True(result!.IsSuccess);
        return result.Data;
    }
    private static async Task<ProfessionalAccessDecision> ProAssess(ProfessionalFixture f, HttpClient client, string action = "review", Guid? branch = null, bool offline = false)
    {
        using var response = await client.PostAsync(ProfessionalRoot + $"branches/{branch ?? f.Data.BranchId:D}/assess-{action}" + (offline ? "?offline=true" : ""), null);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<ProfessionalAccessDecision>>())!.Data!;
    }
    private sealed class ProfessionalFixture(Data data, WebApplicationFactory<Program> host, AuthorityClock clock, JournalStaff manager, JournalStaff reviewer, JournalStaff tech) : IDisposable
    {
        public Data Data { get; } = data;
        public WebApplicationFactory<Program> Host { get; } = host;
        public AuthorityClock Clock { get; } = clock;
        public JournalStaff Manager { get; } = manager;
        public JournalStaff Reviewer { get; } = reviewer;
        public JournalStaff Tech { get; } = tech;
        public Guid Credential
        {
            get; set;
        }
        public Guid TechCredential
        {
            get; set;
        }
        public Guid ReviewerDuty
        {
            get; set;
        }
        public Guid TechDuty
        {
            get; set;
        }
        public Guid Permit
        {
            get; set;
        }
        public Guid Policy
        {
            get; set;
        }
        public void Dispose()
        {
            Manager.Dispose();
            Reviewer.Dispose();
            Tech.Dispose();
            Host.Dispose();
            Data.Dispose();
        }
    }
}
