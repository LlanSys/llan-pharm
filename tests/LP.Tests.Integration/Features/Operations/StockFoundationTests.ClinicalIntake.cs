using System.Net;
using System.Net.Http.Json;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    private const string ClinicalRoot = "/api/v1/operations/clinical-intake/";

    [Fact]
    public async Task ClinicalIntakeMergePreservesBothHistoriesAndNewDraftsUseTheSurvivingPatient()
    {
        using var fixture = await ProfessionalSetup();
        var client = fixture.Reviewer.Client;
        SetClinicalPermissions(client, "clinical.view,clinical.register,clinical.intake,clinical.merge");
        var branch = fixture.Data.BranchId;
        var date = DateOnly.FromDateTime(fixture.Clock.GetUtcNow().UtcDateTime.AddDays(-1));
        var original = new RegisterPatientRequest(Guid.CreateVersion7(), "Fictional Irene", date.AddYears(-25));
        var source = await ClinicalPost(client, "patients", original);
        Assert.Equal(source, await ClinicalPost(client, "patients", original));
        using var modified = await client.PostAsJsonAsync(ClinicalRoot + "patients", original with { Name = "Altered" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, modified.StatusCode);
        var target = await ClinicalPost(client, "patients",
            new RegisterPatientRequest(Guid.CreateVersion7(), "Fictional Irene Corrected", original.DateOfBirth));

        var draftRoute = $"branches/{branch:D}/prescriptions";
        var first = new RecordPrescriptionIntakeRequest(Guid.CreateVersion7(), source, "Paper", "Fictional Prescriber",
            "DEMO-PRESCRIBER-1", date, null);

        var firstId = await ClinicalPost(client, draftRoute, first);
        Assert.Equal(firstId, await ClinicalPost(client, draftRoute, first));
        var secondId = await ClinicalPost(client, draftRoute, first with
        {
            OperationId = Guid.CreateVersion7(),
            PatientId = target
        });

        var merge = new MergePatientsRequest(Guid.CreateVersion7(), source, target, "Synthetic duplicate confirmed");
        var confirmations = await Task.WhenAll(
            ClinicalPost(client, "patients/merge", merge),
            ClinicalPost(client, "patients/merge", merge));

        Assert.All(confirmations, id => Assert.Equal(target, id));
        using var reverse = await client.PostAsJsonAsync(ClinicalRoot + "patients/merge", merge with
        {
            OperationId = Guid.CreateVersion7(),
            SourceId = target,
            TargetId = source
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, reverse.StatusCode);

        using var newDraftAgainstAlias = await client.PostAsJsonAsync(ClinicalRoot + draftRoute, first with
        {
            OperationId = Guid.CreateVersion7()
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, newDraftAgainstAlias.StatusCode);
        Assert.Equal(firstId, await ClinicalPost(client, draftRoute, first));

        using var search = await client.PostAsJsonAsync(ClinicalRoot + "patients/search",
            new SearchPatientsRequest("fictional irene"));

        search.EnsureSuccessStatusCode();
        Assert.True(search.Headers.CacheControl?.NoStore);
        var matches = (await search.Content.ReadFromJsonAsync<AppResponse<PageResponse<PatientRecordResponse>>>())!.Data!;
        Assert.Equal(2, matches.Items.Count);
        Assert.Equal(target, Assert.Single(matches.Items, item => item.Id == source).MergedIntoId);

        var path = ClinicalRoot + $"branches/{branch:D}/patients/{target:D}/prescriptions";
        var history = (await client.GetFromJsonAsync<AppResponse<PageResponse<PrescriptionIntakeResponse>>>(path))!.Data!;
        Assert.Equal(2, history.Items.Count);
        Assert.Equal(source, Assert.Single(history.Items, item => item.Id == firstId).OriginalPatientId);
        Assert.Equal(target, Assert.Single(history.Items, item => item.Id == secondId).OriginalPatientId);
        Assert.Null(Assert.Single(history.Items, item => item.Id == firstId).ValidThrough);
    }

    [Fact]
    public async Task ClinicalIntakeChecksTenantMfaPermissionAndCurrentBranchDuty()
    {
        using var fixture = await ProfessionalSetup();
        var otherBranches = await Read<OwnedBranchResponse>(fixture.Data.Creator, "branches");
        var wrongBranch = otherBranches.Items.First(x => x.Id != fixture.Data.BranchId).Id;
        var professional = fixture.Reviewer.Client;
        SetClinicalPermissions(professional, "clinical.view,clinical.register,clinical.intake");
        var patient = await ClinicalPost(professional, "patients",
            new RegisterPatientRequest(Guid.CreateVersion7(), "Fictional Njoroge", null));

        var issued = DateOnly.FromDateTime(fixture.Clock.GetUtcNow().UtcDateTime.AddDays(-1));
        var draft = new RecordPrescriptionIntakeRequest(Guid.CreateVersion7(), patient, "Paper", "Fictional Prescriber",
            "DEMO-PRESCRIBER-2", issued, null);

        var ownPath = $"branches/{fixture.Data.BranchId:D}/prescriptions";
        using var wrongDuty = await professional.PostAsJsonAsync(ClinicalRoot + $"branches/{wrongBranch:D}/prescriptions", draft);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, wrongDuty.StatusCode);

        using var cashier = await NewJournalStaff(fixture.Data, fixture.Host);
        SetClinicalPermissions(cashier.Client, "clinical.view");
        using var forbidden = await cashier.Client.PostAsJsonAsync(ClinicalRoot + ownPath, draft);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        SetClinicalPermissions(cashier.Client, "clinical.intake");
        using var missingBasePermission = await cashier.Client.PostAsJsonAsync(ClinicalRoot + ownPath, draft);
        Assert.Equal(HttpStatusCode.Forbidden, missingBasePermission.StatusCode);
        SetClinicalPermissions(cashier.Client, "clinical.view,clinical.intake");
        using var unassigned = await cashier.Client.PostAsJsonAsync(ClinicalRoot + ownPath, draft);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, unassigned.StatusCode);
        cashier.Client.DefaultRequestHeaders.Remove("X-Test-Mfa");
        using var noMfa = await cashier.Client.PostAsJsonAsync(ClinicalRoot + "patients/search",
            new SearchPatientsRequest("Fictional"));

        Assert.Equal(HttpStatusCode.Forbidden, noMfa.StatusCode);

        using var other = await ProfessionalSetup();
        SetClinicalPermissions(other.Reviewer.Client, "clinical.view,clinical.intake,clinical.merge");
        using var search = await other.Reviewer.Client.PostAsJsonAsync(ClinicalRoot + "patients/search",
            new SearchPatientsRequest(patient.ToString("D")));

        search.EnsureSuccessStatusCode();
        var result = await search.Content.ReadFromJsonAsync<AppResponse<PageResponse<PatientRecordResponse>>>();
        Assert.Empty(result!.Data!.Items);
        using var foreignPatient = await other.Reviewer.Client.PostAsJsonAsync(
            ClinicalRoot + $"branches/{other.Data.BranchId:D}/prescriptions", draft);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, foreignPatient.StatusCode);

        await ProPost(fixture.Manager.Client, $"duties/{fixture.ReviewerDuty:D}/revoke",
            new ProfessionalReasonRequest(Guid.CreateVersion7(), "Synthetic duty withdrawal"));

        using var revoked = await professional.PostAsJsonAsync(ClinicalRoot + ownPath, draft);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, revoked.StatusCode);
    }

    private static void SetClinicalPermissions(HttpClient client, string permissions)
    {
        client.DefaultRequestHeaders.Remove("X-Test-Permissions");
        client.DefaultRequestHeaders.Add("X-Test-Permissions", permissions);
    }

    private static async Task<Guid> ClinicalPost(HttpClient client, string path, object request)
    {
        using var response = await client.PostAsJsonAsync(ClinicalRoot + path, request);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        var result = await response.Content.ReadFromJsonAsync<AppResponse<Guid>>();
        Assert.True(result!.IsSuccess);
        return result.Data;
    }
}
