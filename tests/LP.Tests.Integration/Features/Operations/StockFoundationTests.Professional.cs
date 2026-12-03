using System.Net;
using System.Net.Http.Json;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.Domain.Features.IAM.Users.Entities;
using LP.Persistence.Features.IAM.DataContext;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    [Fact]
    public async Task ProfessionalAuthoritySeparatesQualificationsBranchesAndCashierOrAdministratorPermissions()
    {
        using var f = await ProfessionalSetup();
        Assert.True((await ProAssess(f, f.Reviewer.Client, "release")).Allowed);
        Assert.True((await ProAssess(f, f.Tech.Client, "review")).Allowed);
        Assert.False((await ProAssess(f, f.Tech.Client, "release")).Allowed);
        Assert.False((await ProAssess(f, f.Manager.Client)).Allowed);
        var branches = await Read<OwnedBranchResponse>(f.Data.Creator, "branches");
        var other = branches.Items.First(x => x.Id != f.Data.BranchId).Id;
        Assert.False((await ProAssess(f, f.Reviewer.Client, branch: other)).Allowed);
        Assert.False((await ProAssess(f, f.Reviewer.Client, offline: true)).Allowed);
        var decision = await ProAssess(f, f.Reviewer.Client);
        Assert.Equal(f.Reviewer.ActorId, decision.ActorId);
        Assert.Equal(f.Policy, decision.PolicyId);
        Assert.Equal(f.Credential, decision.CredentialId);
        Assert.False(decision.OfflineAllowed);
        Assert.True(decision.ValidUntil <= f.Clock.GetUtcNow().AddMinutes(5));
    }
    [Theory]
    [InlineData("credentials")]
    [InlineData("duties")]
    [InlineData("premises")]
    [InlineData("policies")]
    public async Task ProfessionalAuthorityRevocationBlocksNewChecksWithoutDeletingOriginalEvidence(string resource)
    {
        using var f = await ProfessionalSetup();
        Assert.True((await ProAssess(f, f.Reviewer.Client)).Allowed);
        var id = resource switch
        {
            "credentials" => f.Credential,
            "duties" => f.ReviewerDuty,
            "premises" => f.Permit,
            _ => f.Policy
        };

        var revoke = new ProfessionalReasonRequest(Guid.CreateVersion7(), "Synthetic reviewed revocation");
        Assert.Equal(id, await ProPost(f.Manager.Client, $"{resource}/{id:D}/revoke", revoke));
        Assert.Equal(id, await ProPost(f.Manager.Client, $"{resource}/{id:D}/revoke", revoke));
        Assert.False((await ProAssess(f, f.Reviewer.Client)).Allowed);
        using var altered = await f.Manager.Client.PostAsJsonAsync(ProfessionalRoot + $"{resource}/{id:D}/revoke", revoke with
        {
            Reason = "Changed"
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, altered.StatusCode);
        var audit = await f.Manager.Client.GetFromJsonAsync<AppResponse<PageResponse<ProfessionalAuditResponse>>>(ProfessionalRoot + "audit");
        Assert.Single(audit!.Data!.Items.Where(x => x.Id == revoke.OperationId));
        Assert.Contains(audit.Data.Items, x => x.EntityId == id);
    }
    [Fact]
    public async Task ProfessionalPolicyDraftAndIndependentNamedReviewAreEnforced()
    {
        using var f = await ProfessionalSetup(false);
        Assert.False((await ProAssess(f, f.Reviewer.Client)).Allowed);
        var review = new ProfessionalReviewRequest(Guid.CreateVersion7(), f.Credential, "Reviewed named scope");
        using var wrong = await f.Manager.Client.PostAsJsonAsync(ProfessionalRoot + $"policies/{f.Policy:D}/approve", review);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, wrong.StatusCode);
        using var wrongKey = await f.Reviewer.Client.PostAsJsonAsync(ProfessionalRoot + $"policies/{f.Policy:D}/approve", review with
        {
            CredentialId = f.TechCredential
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, wrongKey.StatusCode);
        await ProPost(f.Reviewer.Client, $"policies/{f.Policy:D}/approve", review);
        Assert.True((await ProAssess(f, f.Reviewer.Client)).Allowed);
        var own = await ProPost(f.Reviewer.Client, "policies", ProPolicy(f, 2, f.Clock.GetUtcNow().AddDays(2)));
        using var self = await f.Reviewer.Client.PostAsJsonAsync(ProfessionalRoot + $"policies/{own:D}/approve", review with
        {
            OperationId = Guid.CreateVersion7()
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, self.StatusCode);
    }
    [Fact]
    public async Task NewProfessionalPolicyExpiryNeverRevivesAnOlderStillValidApproval()
    {
        using var f = await ProfessionalSetup();
        var id = await ProPost(f.Manager.Client, "policies", ProPolicy(f, 2, f.Clock.GetUtcNow().AddDays(2)));
        await ProPost(f.Reviewer.Client, $"policies/{id:D}/approve", new ProfessionalReviewRequest(Guid.CreateVersion7(), f.Credential, "Second policy scope"));
        Assert.Equal(id, (await ProAssess(f, f.Reviewer.Client)).PolicyId);
        f.Clock.Advance(TimeSpan.FromDays(3));
        Assert.False((await ProAssess(f, f.Reviewer.Client)).Allowed);
        var policies = await f.Manager.Client.GetFromJsonAsync<AppResponse<PageResponse<ProfessionalPolicyResponse>>>(ProfessionalRoot + "policies");
        Assert.Equal(2, policies!.Data!.Items.Count);
        Assert.Contains(policies.Data.Items, x => x.Id == f.Policy && x.ValidUntil > f.Clock.GetUtcNow());
    }
    [Fact]
    public async Task NewLicenceRevisionRequiresPolicyReviewAndCannotFallBackAfterRevocation()
    {
        using var f = await ProfessionalSetup();
        var now = f.Clock.GetUtcNow();
        var renewal = await ProPost(f.Manager.Client, "credentials", new RecordProfessionalCredentialRequest(Guid.CreateVersion7(), f.Reviewer.ActorId, "Pharmacist", "P-" + f.Reviewer.ActorId, "NEW-LIC", now.AddHours(-1), now.AddDays(60), "Synthetic renewal review"));
        Assert.False((await ProAssess(f, f.Reviewer.Client)).Allowed);
        var policy = await ProPost(f.Manager.Client, "policies", ProPolicy(f, 2, now.AddDays(10)));
        await ProPost(f.Reviewer.Client, $"policies/{policy:D}/approve", new ProfessionalReviewRequest(Guid.CreateVersion7(), renewal, "Reviewed renewed credential"));
        Assert.True((await ProAssess(f, f.Reviewer.Client)).Allowed);
        await ProPost(f.Manager.Client, $"credentials/{renewal:D}/revoke", new ProfessionalReasonRequest(Guid.CreateVersion7(), "Withdraw renewal"));
        Assert.False((await ProAssess(f, f.Reviewer.Client)).Allowed);
        using var assignment = await f.Manager.Client.PostAsJsonAsync(ProfessionalRoot + "duties", new AssignBranchDutyRequest(Guid.CreateVersion7(), (await Read<OwnedBranchResponse>(f.Data.Creator, "branches")).Items.First(x => x.Id != f.Data.BranchId).Id, f.Reviewer.ActorId, "Professional", now.AddDays(1), "Old licence must not grant duty"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, assignment.StatusCode);
    }
    [Fact]
    public async Task ProfessionalEvidenceRejectsSelfVerificationOwnershipReuseAndChangedOperationReplay()
    {
        using var f = await ProfessionalSetup();
        var now = f.Clock.GetUtcNow();
        var request = new RecordProfessionalCredentialRequest(Guid.CreateVersion7(), f.Manager.ActorId, "Pharmacist", "SELF", "SELF-LIC", now.AddDays(-1), now.AddDays(1), "Self review");
        using var self = await f.Manager.Client.PostAsJsonAsync(ProfessionalRoot + "credentials", request);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, self.StatusCode);
        using var stolen = await f.Manager.Client.PostAsJsonAsync(ProfessionalRoot + "credentials", request with
        {
            ActorId = f.Tech.ActorId,
            Registration = "P-" + f.Reviewer.ActorId
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, stolen.StatusCode);
        var duty = new AssignBranchDutyRequest(Guid.CreateVersion7(), f.Data.BranchId, f.Manager.ActorId, "Cashier", now.AddDays(1), "Cashier only");
        var id = await ProPost(f.Manager.Client, "duties", duty);
        Assert.Equal(id, await ProPost(f.Manager.Client, "duties", duty));
        Assert.False((await ProAssess(f, f.Manager.Client)).Allowed);
        using var changed = await f.Manager.Client.PostAsJsonAsync(ProfessionalRoot + "duties", duty with
        {
            Duty = "Professional"
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, changed.StatusCode);
    }
    [Fact]
    public async Task ProfessionalPolicyApprovalCannotOutliveLicenceDutyOrPremisesEvidence()
    {
        using var f = await ProfessionalSetup(false);
        var id = await ProPost(f.Manager.Client, "policies", ProPolicy(f, 2, f.Clock.GetUtcNow().AddDays(61)));
        using var response = await f.Reviewer.Client.PostAsJsonAsync(ProfessionalRoot + $"policies/{id:D}/approve", new ProfessionalReviewRequest(Guid.CreateVersion7(), f.Credential, "Too long"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.False((await ProAssess(f, f.Reviewer.Client)).Allowed);
    }
    [Fact]
    public async Task ProfessionalRoutesRequireMfaAndExactActionPermissionAndScopeOwnReads()
    {
        using var f = await ProfessionalSetup();
        using var noMfa = Client(f.Data.Tenant, f.Reviewer.ActorId, ProfessionalPermissions, false);
        using var denied = await noMfa.PostAsync(ProfessionalRoot + $"branches/{f.Data.BranchId:D}/assess-review", null);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        using var inventoryOnly = Client(f.Data.Tenant, f.Reviewer.ActorId, "stock.consume,professional.access");
        using var wrongPermission = await inventoryOnly.PostAsync(ProfessionalRoot + $"branches/{f.Data.BranchId:D}/assess-review", null);
        Assert.Equal(HttpStatusCode.Forbidden, wrongPermission.StatusCode);
        using var noView = await inventoryOnly.GetAsync(ProfessionalRoot + "credentials");
        Assert.Equal(HttpStatusCode.Forbidden, noView.StatusCode);
        var mine = await f.Tech.Client.GetFromJsonAsync<AppResponse<PageResponse<ProfessionalCredentialResponse>>>(ProfessionalRoot + "my-credentials?onlyMine=false");
        Assert.All(mine!.Data!.Items, x => Assert.Equal(f.Tech.ActorId, x.ActorId));
        Assert.DoesNotContain(mine.Data.Items, x => x.Id == f.Credential);
    }
    [Fact]
    public async Task ProfessionalCurrentAccountDeactivationDeniesAuthorityWithoutTouchingRetainedPolicy()
    {
        using var f = await ProfessionalSetup();
        Assert.True((await ProAssess(f, f.Reviewer.Client)).Allowed);

        await using (var scope = f.Host.Services.CreateAsyncScope())
        {
            var source = scope.ServiceProvider.GetRequiredService<IamDBContext>();
            await using var db = new IamPostgreSqlDBContext(new DbContextOptionsBuilder<IamPostgreSqlDBContext>().UseNpgsql(source.Database.GetConnectionString()).Options, f.Clock, new JournalTenant(f.Data.Tenant));
            var user = await db.Users.SingleAsync(x => x.Id == f.Reviewer.ActorId);
            user.IsActive = false;
            await db.SaveChangesAsync();
        }
        Assert.False((await ProAssess(f, f.Reviewer.Client)).Allowed);
        var policies = await f.Manager.Client.GetFromJsonAsync<AppResponse<PageResponse<ProfessionalPolicyResponse>>>(ProfessionalRoot + "policies");
        Assert.NotNull(Assert.Single(policies!.Data!.Items).ApprovedAt);
    }
    [Fact]
    public async Task ProfessionalCrossTenantIdsAndCompetingPolicyApprovalsStayScopedAndMonotonic()
    {
        using var f = await ProfessionalSetup();
        using var other = await ProfessionalSetup();
        Assert.False((await ProAssess(other, other.Reviewer.Client, branch: f.Data.BranchId)).Allowed);
        using var cross = await other.Manager.Client.PostAsJsonAsync(ProfessionalRoot + $"policies/{f.Policy:D}/revoke", new ProfessionalReasonRequest(Guid.CreateVersion7(), "Wrong workspace"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, cross.StatusCode);
        var second = await ProPost(f.Manager.Client, "policies", ProPolicy(f, 2, f.Clock.GetUtcNow().AddDays(3)));
        var third = await ProPost(f.Manager.Client, "policies", ProPolicy(f, 3, f.Clock.GetUtcNow().AddDays(3)));
        var responses = await Task.WhenAll(new[] { second, third }.Select(id => f.Reviewer.Client.PostAsJsonAsync(ProfessionalRoot + $"policies/{id:D}/approve", new ProfessionalReviewRequest(Guid.CreateVersion7(), f.Credential, "Concurrent reviewed scope"))));
        Assert.True(responses[1].IsSuccessStatusCode);
        Assert.All(responses, r => Assert.Contains(r.StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.UnprocessableEntity }));
        Assert.Equal(third, (await ProAssess(f, f.Reviewer.Client)).PolicyId);

        foreach (var response in responses)
        {
            response.Dispose();
        }
    }
    [Fact]
    public async Task DesignatedProfessionalPolicyQueueDoesNotExposeChainPersonnelOrAnotherReviewersPolicy()
    {
        using var f = await ProfessionalSetup();
        var other = await ProPost(f.Manager.Client, "policies", ProPolicy(f, 2, f.Clock.GetUtcNow().AddDays(1)) with
        {
            ResponsibleActorId = f.Tech.ActorId
        });

        using var own = Client(f.Data.Tenant, f.Reviewer.ActorId, "professional.access,professional.approve");
        var policies = await own.GetFromJsonAsync<AppResponse<PageResponse<ProfessionalPolicyResponse>>>(ProfessionalRoot + "my-policies?onlyMine=false");
        Assert.Equal(f.Policy, Assert.Single(policies!.Data!.Items).Id);
        Assert.DoesNotContain(policies.Data.Items, x => x.Id == other);
        using var chain = await own.GetAsync(ProfessionalRoot + "policies");
        Assert.Equal(HttpStatusCode.Forbidden, chain.StatusCode);
        using var personnel = await own.GetAsync(ProfessionalRoot + "credentials");
        Assert.Equal(HttpStatusCode.Forbidden, personnel.StatusCode);
    }

    [Fact]
    public async Task ReviewedProfessionalRegistrationCorrectionRetiresOldAuthorityAndPreservesItsHistory()
    {
        using var f = await ProfessionalSetup();
        var original = await f.Manager.Client.GetFromJsonAsync<AppResponse<PageResponse<ProfessionalCredentialResponse>>>(ProfessionalRoot + "credentials");
        var identity = original!.Data!.Items.Single(x => x.Id == f.Credential).IdentityId;
        using var self = await f.Reviewer.Client.PostAsJsonAsync(ProfessionalRoot + $"identities/{identity:D}/retire", new ProfessionalReasonRequest(Guid.CreateVersion7(), "Self retirement"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, self.StatusCode);
        await ProPost(f.Manager.Client, $"identities/{identity:D}/retire", new ProfessionalReasonRequest(Guid.CreateVersion7(), "Reviewed registration correction"));
        Assert.False((await ProAssess(f, f.Reviewer.Client)).Allowed);
        var now = f.Clock.GetUtcNow();
        var corrected = await ProPost(f.Manager.Client, "credentials", new RecordProfessionalCredentialRequest(Guid.CreateVersion7(), f.Reviewer.ActorId, "Pharmacist", "CORRECTED-" + f.Reviewer.ActorId, "CORRECTED-LIC", now.AddDays(-1), now.AddDays(60), "Independent correction evidence"));
        Assert.False((await ProAssess(f, f.Reviewer.Client)).Allowed);
        var policy = await ProPost(f.Manager.Client, "policies", ProPolicy(f, 2, now.AddDays(5)));
        await ProPost(f.Reviewer.Client, $"policies/{policy:D}/approve", new ProfessionalReviewRequest(Guid.CreateVersion7(), corrected, "Review corrected identity"));
        Assert.True((await ProAssess(f, f.Reviewer.Client)).Allowed);
        var history = await f.Manager.Client.GetFromJsonAsync<AppResponse<PageResponse<ProfessionalCredentialResponse>>>(ProfessionalRoot + "credentials");
        Assert.NotNull(history!.Data!.Items.Single(x => x.Id == f.Credential).IdentityRetiredAt);
        Assert.NotEqual(identity, history.Data.Items.Single(x => x.Id == corrected).IdentityId);
    }

}
