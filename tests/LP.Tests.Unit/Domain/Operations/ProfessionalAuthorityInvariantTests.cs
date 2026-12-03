using LP.Domain.Features.Operations.ProfessionalAccess.Entities;
using LP.Domain.Features.Operations.ProfessionalAccess.Enums;
using LP.Application.Features.Operations.ProfessionalAccess;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
namespace LP.Tests.Unit.Domain.Operations;

public sealed class ProfessionalAuthorityInvariantTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    [Fact]
    public void QualificationIdentityNormalizesRegistrationAndRejectsUnknownKinds()
    {
        var identity = new ProfessionalIdentity(Guid.CreateVersion7(), "person", ProfessionalKind.PharmaceuticalTechnologist, " pt/123 ", "reviewer");
        Assert.Equal("PT/123", identity.Registration);
        Assert.Equal("person", identity.ActorId);
        Assert.Throws<ArgumentException>(() => new ProfessionalIdentity(Guid.CreateVersion7(), "person", (ProfessionalKind)99, "123", "reviewer"));
    }
    [Fact]
    public void LicenceDutyAndPremisesExpireExclusivelyAndKeepRevocationEvidence()
    {
        var end = Now.AddDays(1);
        var credential = new ProfessionalCredential(Guid.CreateVersion7(), Guid.CreateVersion7(), 1, "licence", Now, end, "reviewed", "verifier", Now);
        var duty = new BranchDutyAssignment(Guid.CreateVersion7(), Guid.CreateVersion7(), "person", BranchDuty.Professional, end, "assigned", "manager", Now);
        var permit = new BranchPracticePermit(Guid.CreateVersion7(), Guid.CreateVersion7(), 1, "premises", "licence", "reviewed category", Now, end, "reviewed", "verifier", Now);
        Assert.True(credential.IsCurrentAt(Now));
        Assert.True(duty.IsCurrentAt(Now));
        Assert.True(permit.IsCurrentAt(Now));
        Assert.False(credential.IsCurrentAt(end));
        Assert.False(duty.IsCurrentAt(end));
        Assert.False(permit.IsCurrentAt(end));
        credential.Revoke("verifier", "Original reason", Now.AddHours(1));
        credential.Revoke("other", "Changed", Now.AddHours(2));
        Assert.False(credential.IsCurrentAt(Now.AddHours(1)));
        Assert.Equal("Original reason", credential.RevocationReason);
        Assert.Equal("verifier", credential.RevokedBy);
    }
    [Fact]
    public void ProfessionalPolicyRequiresIndependentNamedReviewAndRetainsScope()
    {
        var policy = Policy("reviewer", "preparer");
        Assert.False(policy.IsCurrentAt(Now));
        Assert.Throws<InvalidOperationException>(() => policy.Approve("preparer", Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "review", Now));
        Assert.Null(policy.ApprovedAt);
        policy.Approve("reviewer", Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "Named evidence", Now);
        Assert.True(policy.IsCurrentAt(Now));
        Assert.Equal("KE", policy.Jurisdiction);
        Assert.True(policy.Allows(ProfessionalKind.Pharmacist, ProfessionalAction.ReleaseSupply));
        Assert.False(policy.Allows(ProfessionalKind.PharmaceuticalTechnologist, ProfessionalAction.ReleaseSupply));
        Assert.True(policy.Allows(ProfessionalKind.PharmaceuticalTechnologist, ProfessionalAction.ReviewPrescription));
        Assert.False(policy.Allows((ProfessionalKind)99, ProfessionalAction.ReviewPrescription));
        Assert.False(policy.Allows(ProfessionalKind.Pharmacist, ProfessionalAction.ReviewPrescription | ProfessionalAction.ReleaseSupply));
        Assert.Throws<InvalidOperationException>(() => policy.Approve("reviewer", Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "Changed", Now));
        policy.Revoke("manager", "Withdrawn", Now);
        Assert.False(policy.IsCurrentAt(Now));
        Assert.Equal("Named evidence", policy.ReviewEvidence);
    }
    [Fact]
    public void SelfPreparedPolicyAndUnboundedActionMasksCannotBecomeAuthority()
    {
        var own = Policy("same", "same");
        Assert.Throws<InvalidOperationException>(() => own.Approve("same", Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "review", Now));
        Assert.Throws<ArgumentException>(() => new ProfessionalPolicy(Guid.CreateVersion7(), Guid.CreateVersion7(), 1, "reviewer", (ProfessionalAction)16, 0, Now, Now.AddHours(1), "rules", "source", "preparer", Now));
    }
    [Fact]
    public void ProfessionalRequestsRejectMalformedScopeAndUnboundedEvidence()
    {
        var validator = new RecordProfessionalCredentialValidator();
        var request = new RecordProfessionalCredentialRequest(Guid.CreateVersion7(), "person", "Pharmacist", "P123", "L123", Now, Now.AddDays(1), "Checked");
        Assert.True(validator.Validate(new RecordProfessionalCredentialCommand(request)).IsValid);
        Assert.False(validator.Validate(new RecordProfessionalCredentialCommand(request with
        {
            Kind = "Cashier"
        })).IsValid);

        Assert.False(validator.Validate(new RecordProfessionalCredentialCommand(request with
        {
            ValidUntil = Now
        })).IsValid);

        Assert.False(validator.Validate(new RecordProfessionalCredentialCommand(request with
        {
            Evidence = new string('x', 1001)
        })).IsValid);

        Assert.False(new AssessProfessionalAccessValidator().Validate(new AssessProfessionalAccessQuery(Guid.CreateVersion7(), (ProfessionalAction)99)).IsValid);
    }
    private static ProfessionalPolicy Policy(string reviewer, string preparer)
    {
        return new(Guid.CreateVersion7(), Guid.CreateVersion7(), 1, reviewer, ProfessionalAction.ReviewPrescription | ProfessionalAction.ReleaseSupply, ProfessionalAction.ReviewPrescription, Now, Now.AddDays(1), "Reviewed scope", "Authoritative source", preparer, Now);
    }
}
