using System.Net;
using System.Net.Http.Json;
using System.Text;
using LP.Infrastructure.Configuration;
using LP.Persistence.Features.Operations.DataContext;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    [Fact]
    public async Task PrescriptionSafetyKeepsHistoryAndNeverTreatsManualReviewAsAnInteractionClearance()
    {
        var ten = new DiagnosisCatalogEntry("DEMO-10", "ICD-10", "Fictional 10 release", "DEMO-10",
            "Fictional code ten", "Synthetic source ten", "DEMO-APPROVAL-10");

        var eleven = new DiagnosisCatalogEntry("DEMO-11", "ICD-11", "Fictional 11 release", "DEMO-11",
            "Fictional code eleven", "Synthetic source eleven", "DEMO-APPROVAL-11");

        using var fixture = await ProfessionalSetup(configure: services =>
            services.AddSingleton<IOptions<ClinicalDiagnosisCatalogSettings>>(Options.Create(
                new ClinicalDiagnosisCatalogSettings { Entries = [ten, eleven] })));

        var client = fixture.Reviewer.Client;
        SetClinicalPermissions(client, "clinical.view,clinical.register,clinical.intake,clinical.safety");
        var path = await PrepareSafetyDraft(fixture);

        using (var response = await client.GetAsync(path))
        {
            response.EnsureSuccessStatusCode();
            Assert.True(response.Headers.CacheControl?.NoStore);
            var history = await response.Content.ReadFromJsonAsync<AppResponse<PageResponse<PrescriptionSafetyRevisionResponse>>>();
            Assert.Empty(history!.Data!.Items);
        }

        foreach (var code in new[] { ten, eleven })
        {
            using var search = await client.PostAsJsonAsync(path + "/diagnosis/search",
                new SearchDiagnosisCatalogRequest(code.System, "Fictional"));

            search.EnsureSuccessStatusCode();
            var matches = await search.Content.ReadFromJsonAsync<AppResponse<IReadOnlyList<DiagnosisCatalogEntry>>>();
            Assert.Equal(code, Assert.Single(matches!.Data!));
        }

        var first = new RecordPrescriptionSafetyRequest(Guid.CreateVersion7(), 0, "Unknown", [], null, null, null, null);
        var initial = await SaveSafety(client, path, first);
        Assert.Equal(1, initial.Revision);
        Assert.Equal("Unknown", initial.Details.AllergyStatus);
        Assert.Equal("NotChecked", initial.InteractionStatus);

        var second = first with
        {
            OperationId = Guid.CreateVersion7(),
            ExpectedRevision = 1,
            AllergyStatus = "NoKnownAllergies",
            AllergySource = "Fictional patient interview",
            Interaction = new InteractionSourceNote("Two synthetic entries", "Fictional manual reference",
                "Demo edition", fixture.Clock.GetUtcNow().AddMinutes(-1), null),
            Diagnosis = new DiagnosisCodeSelection(eleven.Key, "Suspected", "DEMO-PRESCRIBER-DOC"),
            PatientConcern = "Synthetic reported concern"
        };

        var saved = await SaveSafety(client, path, second);
        Assert.Equal(2, saved.Revision);
        Assert.Equal("ManualFreshnessUnknown", saved.InteractionStatus);
        Assert.Equal(eleven, saved.Diagnosis);
        Assert.Equal("Suspected", saved.Details.Diagnosis!.Certainty);
        Assert.Equal(saved.Id, (await SaveSafety(client, path, second)).Id);

        using (var changed = await client.PostAsJsonAsync(path, second with { PatientConcern = "Different" }))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, changed.StatusCode);
        }

        var third = second with
        {
            OperationId = Guid.CreateVersion7(),
            ExpectedRevision = 2,
            AllergyStatus = "Reported",
            Allergies = [new ReportedAllergy("Synthetic substance", "Synthetic reaction")],
            Interaction = second.Interaction with { SourceValidUntil = fixture.Clock.GetUtcNow().AddSeconds(10) }
        };

        var current = await SaveSafety(client, path, third);
        Assert.Equal("ManualWithinReportedValidity", current.InteractionStatus);
        fixture.Clock.Advance(TimeSpan.FromSeconds(11));
        var results = await client.GetFromJsonAsync<AppResponse<PageResponse<PrescriptionSafetyRevisionResponse>>>(path);
        Assert.Equal(new[] { 3, 2, 1 }, results!.Data!.Items.Select(x => x.Revision).ToArray());
        Assert.Equal("ManualStale", results.Data.Items[0].InteractionStatus);
        Assert.Equal("NoKnownAllergies", results.Data.Items[1].Details.AllergyStatus);
        Assert.Equal(fixture.Reviewer.ActorId, current.ActorId);

        await using var scope = fixture.Host.Services.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<DbContextOptions<OperationsPostgreSqlDBContext>>();
        await using var db = new OperationsPostgreSqlDBContext(options, fixture.Clock,
            new JournalTenant(fixture.Data.Tenant), new EvidenceTestActor(fixture.Reviewer.ActorId));

        var row = await db.PrescriptionSafetyRevisions.SingleAsync(x => x.Id == saved.Id);
        Assert.DoesNotContain("Synthetic reported concern", Encoding.UTF8.GetString(row.ProtectedPayload),
            StringComparison.Ordinal);

        db.Entry(row).Property(x => x.ProtectedPayload).CurrentValue = [1, 2, 3, 4];
        await db.SaveChangesAsync();
        using var unreadable = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, unreadable.StatusCode);
    }

    [Fact]
    public async Task PrescriptionSafetyFencesConcurrentRevisionsAndRejectsUnapprovedCodesOrForeignAccess()
    {
        using var fixture = await ProfessionalSetup();
        var client = fixture.Reviewer.Client;
        SetClinicalPermissions(client, "clinical.view,clinical.register,clinical.intake,clinical.safety");
        var path = await PrepareSafetyDraft(fixture);
        var first = new RecordPrescriptionSafetyRequest(Guid.CreateVersion7(), 0, "NoKnownAllergies", [], null,
            null, null, null);

        using (var missingSource = await client.PostAsJsonAsync(path, first))
        {
            Assert.Equal(HttpStatusCode.BadRequest, missingSource.StatusCode);
        }
        first = first with { AllergySource = "Fictional interview" };

        using (var unapproved = await client.PostAsJsonAsync(path,
            first with { Diagnosis = new DiagnosisCodeSelection("UNAPPROVED", "Confirmed", "Synthetic") }))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, unapproved.StatusCode);
        }

        using (var future = await client.PostAsJsonAsync(path, first with
        {
            Interaction = new InteractionSourceNote("Fictional scope", "Synthetic", "Demo release",
                fixture.Clock.GetUtcNow().AddMinutes(1), null)
        }))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, future.StatusCode);
        }

        using var payloadA = JsonContent.Create(first);
        using var payloadB = JsonContent.Create(first with
        {
            OperationId = Guid.CreateVersion7(), PatientConcern = "Other"
        });

        using var operationA = new HttpRequestMessage(HttpMethod.Post, path) { Content = payloadA };
        using var operationB = new HttpRequestMessage(HttpMethod.Post, path) { Content = payloadB };
        var pending = await Task.WhenAll(client.SendAsync(operationA), client.SendAsync(operationB));
        using var responseA = pending[0];
        using var responseB = pending[1];
        Assert.Single(pending, response => response.IsSuccessStatusCode);
        Assert.Single(pending, response => response.StatusCode == HttpStatusCode.UnprocessableEntity);

        var branches = await Read<OwnedBranchResponse>(fixture.Data.Creator, "branches");
        var otherBranch = branches.Items.First(x => x.Id != fixture.Data.BranchId).Id;

        using (var other = await client.GetAsync(path.Replace(fixture.Data.BranchId.ToString("D"),
            otherBranch.ToString("D"), StringComparison.Ordinal)))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, other.StatusCode);
        }

        using (var foreignTenant = await ProfessionalSetup())
        {
            SetClinicalPermissions(foreignTenant.Reviewer.Client, "clinical.view,clinical.intake,clinical.safety");
            using var foreign = await foreignTenant.Reviewer.Client.GetAsync(path);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, foreign.StatusCode);
        }

        SetClinicalPermissions(client, "clinical.view,clinical.intake");

        using (var forbidden = await client.GetAsync(path))
        {
            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        }

        SetClinicalPermissions(client, "clinical.view,clinical.intake,clinical.safety");
        client.DefaultRequestHeaders.Remove("X-Test-Mfa");
        using var noMfa = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Forbidden, noMfa.StatusCode);
    }

    private static async Task<string> PrepareSafetyDraft(ProfessionalFixture fixture)
    {
        var path = await PrepareEvidenceDraft(fixture);
        return path[..^"evidence".Length] + "safety";
    }

    private static async Task<PrescriptionSafetyRevisionResponse> SaveSafety(HttpClient client, string endpoint,
        RecordPrescriptionSafetyRequest request)
    {
        using var response = await client.PostAsJsonAsync(endpoint, request);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<AppResponse<PrescriptionSafetyRevisionResponse>>())!.Data!;
    }
}
