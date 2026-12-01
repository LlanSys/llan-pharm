using System.Net;
using System.Net.Http.Json;
using System.Text;
using LP.Application.Features.Operations.ClinicalIntake;
using LP.Domain.Features.Operations.ClinicalIntake.Enums;
using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Features.Operations.DataContext;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    [Fact]
    public async Task PrescriptionEvidenceQuarantineRetryAndIntegrityAreBoundToTheDraft()
    {
        var scanner = new EvidenceScannerStub();
        using var fixture = await ProfessionalSetup(configure: services =>
            services.AddSingleton<IPrescriptionEvidenceScanner>(scanner));

        var client = fixture.Reviewer.Client;
        SetClinicalPermissions(client, "clinical.view,clinical.register,clinical.intake,clinical.evidence");
        var path = await PrepareEvidenceDraft(fixture);
        var payload = "%PDF-1.4\n% Synthetic evidence document"u8.ToArray();
        var operation = Guid.CreateVersion7();
        var upload = await UploadEvidence(client, path, operation, payload);
        Assert.Equal("Pending", upload.Status);
        Assert.Equal(upload.Id, (await UploadEvidence(client, path, operation, payload)).Id);

        using (var altered = await PostEvidence(client, path, operation, "%PDF-1.4\n% different"u8.ToArray()))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, altered.StatusCode);
        }

        using (var unsupported = await PostEvidence(client, path, Guid.CreateVersion7(), "fictional text"u8.ToArray()))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, unsupported.StatusCode);
        }

        var filePath = path + $"/{upload.Id:D}/content";
        var checkPath = path + $"/{upload.Id:D}/check";

        using (var held = await client.GetAsync(filePath))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, held.StatusCode);
        }

        Assert.Equal("RetryRequired", (await ScanEvidence(client, checkPath)).Status);
        Assert.Equal("RetryRequired", (await ScanEvidence(client, checkPath)).Status);
        Assert.Equal(1, scanner.Calls);
        fixture.Clock.Advance(TimeSpan.FromSeconds(31));
        scanner.Status = PrescriptionEvidenceStatus.Clean;
        Assert.Equal("Clean", (await ScanEvidence(client, checkPath)).Status);
        Assert.Equal(2, scanner.Calls);
        Assert.Equal(payload, scanner.Received);
        var list = await client.GetFromJsonAsync<AppResponse<IReadOnlyList<PrescriptionEvidenceResponse>>>(path);
        Assert.Equal(upload.Id, Assert.Single(list!.Data!).Id);

        using (var download = await client.GetAsync(filePath))
        {
            download.EnsureSuccessStatusCode();
            Assert.True(download.Headers.CacheControl?.NoStore);
            Assert.Equal("nosniff", Assert.Single(download.Headers.GetValues("X-Content-Type-Options")));
            Assert.Equal("attachment", download.Content.Headers.ContentDisposition?.DispositionType);
            Assert.Equal(payload, await download.Content.ReadAsByteArrayAsync());
        }

        var otherDraft = await PrepareEvidenceDraft(fixture);

        using (var mismatchedDraft = await client.GetAsync(otherDraft + $"/{upload.Id:D}/content"))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, mismatchedDraft.StatusCode);
        }


        await using var scope = fixture.Host.Services.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<DbContextOptions<OperationsPostgreSqlDBContext>>();
        await using var db = new OperationsPostgreSqlDBContext(options, fixture.Clock,
            new JournalTenant(fixture.Data.Tenant), new EvidenceTestActor(fixture.Reviewer.ActorId));

        var stored = await db.PrescriptionEvidenceRecords.SingleAsync(x => x.Id == upload.Id);
        Assert.DoesNotContain("Synthetic evidence document", Encoding.UTF8.GetString(stored.ProtectedContent),
            StringComparison.Ordinal);

        db.Entry(stored).Property(x => x.ProtectedContent).CurrentValue = [1, 2, 3, 4];
        await db.SaveChangesAsync();
        using var tampered = await client.GetAsync(filePath);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, tampered.StatusCode);
    }

    [Fact]
    public async Task PrescriptionEvidenceBlocksUnsafeFilesAndRequiresCurrentScopedAccess()
    {
        var scanner = new EvidenceScannerStub { Status = PrescriptionEvidenceStatus.Blocked };
        using var fixture = await ProfessionalSetup(configure: services =>
            services.AddSingleton<IPrescriptionEvidenceScanner>(scanner));

        var client = fixture.Reviewer.Client;
        SetClinicalPermissions(client, "clinical.view,clinical.register,clinical.intake,clinical.evidence");
        var path = await PrepareEvidenceDraft(fixture);
        var upload = await UploadEvidence(client, path, Guid.CreateVersion7(), "%PDF-1.4\n% Synthetic"u8.ToArray());
        var filePath = path + $"/{upload.Id:D}/content";
        Assert.Equal("Blocked", (await ScanEvidence(client, path + $"/{upload.Id:D}/check")).Status);

        var otherBranches = await Read<OwnedBranchResponse>(fixture.Data.Creator, "branches");
        var wrongBranch = otherBranches.Items.First(x => x.Id != fixture.Data.BranchId).Id;

        using (var foreignBranch = await client.GetAsync(path.Replace(fixture.Data.BranchId.ToString("D"),
                   wrongBranch.ToString("D"), StringComparison.Ordinal)))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, foreignBranch.StatusCode);
        }

        using (var foreignTenant = await ProfessionalSetup())
        {
            SetClinicalPermissions(foreignTenant.Reviewer.Client, "clinical.view,clinical.intake,clinical.evidence");
            using var unrelated = await foreignTenant.Reviewer.Client.GetAsync(path);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, unrelated.StatusCode);
        }

        using (var blocked = await client.GetAsync(filePath))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, blocked.StatusCode);
        }

        SetClinicalPermissions(client, "clinical.view,clinical.intake");

        using (var forbidden = await client.GetAsync(path))
        {
            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        }

        SetClinicalPermissions(client, "clinical.view,clinical.intake,clinical.evidence");
        client.DefaultRequestHeaders.Remove("X-Test-Mfa");
        using var noMfa = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Forbidden, noMfa.StatusCode);
    }

    private static async Task<string> PrepareEvidenceDraft(ProfessionalFixture fixture, DateOnly? validThrough = null)
    {
        var client = fixture.Reviewer.Client;
        var patient = await ClinicalPost(client, "patients",
            new RegisterPatientRequest(Guid.CreateVersion7(), "Fictional evidence patient", null));

        var branchPath = $"branches/{fixture.Data.BranchId:D}/prescriptions";
        var intake = await ClinicalPost(client, branchPath, new RecordPrescriptionIntakeRequest(Guid.CreateVersion7(),
            patient, "Paper", "Fictional prescriber", "DEMO-PRESCRIBER", DateOnly.FromDateTime(
                fixture.Clock.GetUtcNow().UtcDateTime.AddDays(-1)), validThrough));

        return ClinicalRoot + $"{branchPath}/{intake:D}/evidence";
    }

    private static async Task<PrescriptionEvidenceResponse> UploadEvidence(HttpClient client, string path,
        Guid operation, byte[] payload)
    {
        using var response = await PostEvidence(client, path, operation, payload);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<AppResponse<PrescriptionEvidenceResponse>>())!.Data!;
    }

    private static async Task<HttpResponseMessage> PostEvidence(HttpClient client, string path, Guid operation,
        byte[] payload)
    {
        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent(payload);
        using var operationField = new StringContent(operation.ToString("D"));
        form.Add(file, "File", "synthetic-input.pdf");
        form.Add(operationField, "OperationId");
        return await client.PostAsync(path, form);
    }

    private static async Task<PrescriptionEvidenceResponse> ScanEvidence(HttpClient client, string path)
    {
        using var response = await client.PostAsJsonAsync(path, new { });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<AppResponse<PrescriptionEvidenceResponse>>())!.Data!;
    }

    private sealed class EvidenceTestActor(string actor) : ICurrentActorProvider
    {
        public string ActorId { get; } = actor;
    }

    private sealed class EvidenceScannerStub : IPrescriptionEvidenceScanner
    {
        public int Calls { get; private set; }
        public byte[] Received { get; private set; } = [];
        public PrescriptionEvidenceStatus Status { get; set; } = PrescriptionEvidenceStatus.RetryRequired;

        public async Task<PrescriptionScanResult> ScanAsync(Stream content, CancellationToken cancellationToken)
        {
            using var buffer = new MemoryStream();
            await content.CopyToAsync(buffer, cancellationToken);
            Received = buffer.ToArray();
            Calls++;
            return new PrescriptionScanResult(Status, "Synthetic test scanner", "TEST");
        }
    }
}
