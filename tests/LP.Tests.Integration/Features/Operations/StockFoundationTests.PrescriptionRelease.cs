using System.Net;
using System.Net.Http.Json;
using LP.Application.Features.Operations.ClinicalIntake;
using LP.Domain.Features.Operations.ClinicalIntake.Enums;
using LP.Persistence.Features.Operations.DataContext;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    private const string ReleasePermissions = RegimenPermissions + ",clinical.safety,clinical.evidence,professional.release,professional.approve";

    [Fact]
    public async Task PrescriptionReleaseSerializesCompetingRequestsAndRetainsASeparateHold()
    {
        var scanner = new EvidenceScannerStub { Status = PrescriptionEvidenceStatus.Clean };
        using var fixture = await ProfessionalSetup(configure: services => services.AddSingleton<IPrescriptionEvidenceScanner>(scanner));
        var (path, regimen, evidence, safety) = await PrepareRelease(fixture);
        var reviewer = fixture.Reviewer.Client;

        var ruleRequest = new RecordPrescriptionSupplyRuleRequest(Guid.CreateVersion7(), fixture.Policy, null,
            "Routine", true, "DEMO-REVIEWED-BRANCH-SCOPE");

        using (var wrongRole = await fixture.Tech.Client.PostAsJsonAsync(path + "/rule", ruleRequest))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, wrongRole.StatusCode);
        }

        var rule = await PostRelease<PrescriptionSupplyRuleResponse>(reviewer, path + "/rule", ruleRequest);
        Assert.Equal(rule, await PostRelease<PrescriptionSupplyRuleResponse>(reviewer, path + "/rule", ruleRequest));
        var release = new RecordPrescriptionReleaseDecisionRequest(Guid.CreateVersion7(), 0, "Authorize", 3,
            rule.Id, safety, evidence, "Synthetic partial authorization", "Synthetic alert review recorded", null);

        SetClinicalPermissions(reviewer, ReleasePermissions.Replace(",professional.release", "", StringComparison.Ordinal));
        await RejectRelease(reviewer, path, release, HttpStatusCode.Forbidden);
        SetClinicalPermissions(reviewer, ReleasePermissions);

        var alternate = release with { OperationId = Guid.CreateVersion7() };
        var responses = await Task.WhenAll(reviewer.PostAsJsonAsync(path, release), reviewer.PostAsJsonAsync(path, alternate));

        using var first = responses[0];
        using var second = responses[1];
        Assert.Single(responses, response => response.IsSuccessStatusCode);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.UnprocessableEntity);

        var accepted = first.IsSuccessStatusCode ? release : alternate;
        var initial = await PostRelease<PrescriptionReleaseDecisionResponse>(reviewer, path, accepted);
        Assert.Equal(1, initial.Sequence);
        Assert.Equal(regimen.Id, initial.RegimenRevisionId);
        Assert.Equal(fixture.Reviewer.ActorId, initial.ReviewerId);

        await RejectRelease(reviewer, path, release with
        {
            OperationId = Guid.CreateVersion7(), ExpectedSequence = 1, Quantity = 2
        });

        var hold = new RecordPrescriptionReleaseDecisionRequest(Guid.CreateVersion7(), 1, "Hold", 0,
            null, null, null, "Synthetic substitution requires review", null, "Fictional alternative proposed");

        await PostRelease<PrescriptionReleaseDecisionResponse>(reviewer, path, hold);
        var state = (await reviewer.GetFromJsonAsync<AppResponse<PrescriptionReleaseState>>(path))!.Data!;
        Assert.Equal(4, state.PrescribedQuantity);
        Assert.Equal(3, state.AuthorizedQuantity);
        Assert.Equal(1, state.RemainingQuantity);
        Assert.Equal("Hold", state.Decisions[0].Details.Outcome);
        Assert.Equal("Fictional alternative proposed", state.Decisions[0].Details.SubstitutionConcern);

        var final = release with { OperationId = Guid.CreateVersion7(), ExpectedSequence = 2, Quantity = 1 };
        await PostRelease<PrescriptionReleaseDecisionResponse>(reviewer, path, final);
        await RejectRelease(reviewer, path, final with { OperationId = Guid.CreateVersion7(), ExpectedSequence = 3 });

        var regimenPath = path[..path.IndexOf($"/{regimen.Id:D}/release", StringComparison.Ordinal)];
        var correction = await PostRegimen(fixture.Tech.Client, regimenPath, regimen.Details with
        {
            ExpectedRevision = 1, OperationId = Guid.CreateVersion7(),
            Segments = [regimen.Details.Segments[0] with { MealTiming = "AfterMeals" }]
        });

        await PostRegimen(reviewer, regimenPath + "/review",
            new ReviewPrescriptionRegimenRequest(Guid.CreateVersion7(), correction.Id, 4, "DEMO-CORRECTION-REVIEW"));

        var correctedPath = regimenPath + $"/{correction.Id:D}/release";
        var corrected = (await reviewer.GetFromJsonAsync<AppResponse<PrescriptionReleaseState>>(correctedPath))!.Data!;
        Assert.True(corrected.HasPriorRevisionAuthorization);
        Assert.Equal(0, corrected.RemainingQuantity);
        Assert.Equal("tablet", corrected.Decisions[0].Unit);
        await RejectRelease(reviewer, correctedPath, final with { OperationId = Guid.CreateVersion7(), ExpectedSequence = 3 });

        await ProPost(fixture.Manager.Client, $"policies/{fixture.Policy:D}/revoke",
            new ProfessionalReasonRequest(Guid.CreateVersion7(), "Synthetic revocation"));

        await RejectRelease(reviewer, path, final);
    }

    [Fact]
    public async Task PrescriptionReleaseRejectsRestrictedMissingAndStaleEvidence()
    {
        var scanner = new EvidenceScannerStub { Status = PrescriptionEvidenceStatus.Clean };
        using var fixture = await ProfessionalSetup(configure: services => services.AddSingleton<IPrescriptionEvidenceScanner>(scanner));
        var (path, _, evidence, safety) = await PrepareRelease(fixture);
        var client = fixture.Reviewer.Client;
        var ruleRequest = new RecordPrescriptionSupplyRuleRequest(Guid.CreateVersion7(), fixture.Policy, null,
            "Restricted", false, "DEMO-RESTRICTED");

        var restricted = await PostRelease<PrescriptionSupplyRuleResponse>(client, path + "/rule", ruleRequest);
        var request = new RecordPrescriptionReleaseDecisionRequest(Guid.CreateVersion7(), 0, "Authorize", 4,
            restricted.Id, safety, evidence, "Synthetic review", "Synthetic assessment", null);

        await RejectRelease(client, path, request);

        var routine = await PostRelease<PrescriptionSupplyRuleResponse>(client, path + "/rule", ruleRequest with
        {
            OperationId = Guid.CreateVersion7(), ExpectedRuleId = restricted.Id, Classification = "Routine",
            EvidenceReference = "DEMO-ROUTINE-FULL-ONLY"
        });

        await RejectRelease(client, path, request);
        request = request with { RuleId = routine.Id };

        await RejectRelease(client, path, request with { EvidenceId = Guid.CreateVersion7() });
        await RejectRelease(client, path, request with { SafetyRevisionId = Guid.CreateVersion7() });
        await RejectRelease(client, path, request with { Quantity = 2 });

        var root = path[..path.IndexOf("/regimens/", StringComparison.Ordinal)];
        var pending = await UploadEvidence(client, root + "/evidence", Guid.CreateVersion7(), "%PDF-1.4\n% Pending"u8.ToArray());
        await RejectRelease(client, path, request with { EvidenceId = pending.Id });

        await using var scope = fixture.Host.Services.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<DbContextOptions<OperationsPostgreSqlDBContext>>();
        await using var db = new OperationsPostgreSqlDBContext(options, fixture.Clock,
            new JournalTenant(fixture.Data.Tenant), new EvidenceTestActor(fixture.Reviewer.ActorId));

        var stored = await db.PrescriptionEvidenceRecords.SingleAsync(x => x.Id == evidence);
        db.Entry(stored).Property(x => x.ProtectedContent).CurrentValue = [1, 2, 3, 4];
        await db.SaveChangesAsync();
        await RejectRelease(client, path, request);

        var now = fixture.Clock.GetUtcNow();
        var replacement = await PostRelease<PrescriptionSafetyRevisionResponse>(client, root + "/safety",
            new RecordPrescriptionSafetyRequest(Guid.CreateVersion7(), 1, "NoKnownAllergies", [], "Synthetic patient",
                new InteractionSourceNote("Test scope", "Fictional release", "DEMO", now.AddDays(-2), now.AddDays(-1)), null, null));

        await RejectRelease(client, path, request);
        await RejectRelease(client, path, request with { SafetyRevisionId = replacement.Id });

        var state = (await client.GetFromJsonAsync<AppResponse<PrescriptionReleaseState>>(path))!.Data!;
        Assert.Equal(0, state.AuthorizedQuantity);
        Assert.Empty(state.Decisions);
    }

    private static async Task<(string Path, PrescriptionRegimenResponse Regimen, Guid Evidence, Guid Safety)> PrepareRelease(
        ProfessionalFixture fixture)
    {
        var now = fixture.Clock.GetUtcNow();
        var (path, product) = await PrepareRegimen(fixture, DateOnly.FromDateTime(now.UtcDateTime.AddDays(7)));
        var client = fixture.Reviewer.Client;
        SetClinicalPermissions(client, ReleasePermissions);
        SetClinicalPermissions(fixture.Tech.Client, ReleasePermissions);
        var draft = await PostRegimen(fixture.Tech.Client, path, RegimenDraft(product));
        var reviewed = await PostRegimen(client, path + "/review",
            new ReviewPrescriptionRegimenRequest(Guid.CreateVersion7(), draft.Id, 4, "DEMO-REGIMEN-CHECK"));

        var intake = path[..^"/regimens".Length];
        var evidence = await UploadEvidence(client, intake + "/evidence", Guid.CreateVersion7(), "%PDF-1.4\n% Release example"u8.ToArray());
        Assert.Equal("Clean", (await ScanEvidence(client, intake + $"/evidence/{evidence.Id:D}/check")).Status);
        var safety = await PostRelease<PrescriptionSafetyRevisionResponse>(client, intake + "/safety",
            new RecordPrescriptionSafetyRequest(Guid.CreateVersion7(), 0, "NoKnownAllergies", [], "Synthetic patient",
                new InteractionSourceNote("Test scope", "Fictional reference", "DEMO", now.AddMinutes(-1), now.AddDays(1)), null, null));

        return (path + $"/{reviewed.Id:D}/release", reviewed, evidence.Id, safety.Id);
    }

    private static async Task<T> PostRelease<T>(HttpClient client, string path, object request)
    {
        using var response = await client.PostAsJsonAsync(path, request);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<AppResponse<T>>())!.Data!;
    }

    private static async Task RejectRelease(HttpClient client, string path, object request,
        HttpStatusCode expected = HttpStatusCode.UnprocessableEntity)
    {
        using var response = await client.PostAsJsonAsync(path, request);
        Assert.Equal(expected, response.StatusCode);
    }
}
