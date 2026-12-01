using LP.Domain.Features.Operations.ClinicalIntake.Entities;
using LP.Domain.Features.Operations.ClinicalIntake.Enums;

namespace LP.Tests.Unit.Domain.Operations;

public sealed class PrescriptionEvidenceLifecycleTests
{
    [Fact]
    public void ExpiredScannerCannotPublishAResultAfterAnotherAttemptTakesTheLease()
    {
        var start = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var evidence = new PrescriptionEvidence(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
            "application/pdf", 8, "synthetic-checksum", [1, 2], "uploader", start);

        var abandoned = Guid.CreateVersion7();
        var nextLease = Guid.CreateVersion7();

        Assert.True(evidence.TryBeginCheck(abandoned, "reviewer", start));
        Assert.False(evidence.TryBeginCheck(nextLease, "reviewer", start.AddMinutes(1)));
        Assert.True(evidence.TryBeginCheck(nextLease, "reviewer", start.AddMinutes(2)));
        Assert.False(evidence.TryFinishCheck(abandoned, PrescriptionEvidenceStatus.Clean, "scanner", "version",
            "reviewer", start.AddMinutes(2)));

        Assert.True(evidence.TryFinishCheck(nextLease, PrescriptionEvidenceStatus.Blocked, "scanner", "version",
            "reviewer", start.AddMinutes(2)));

        Assert.False(evidence.TryBeginCheck(Guid.CreateVersion7(), "reviewer", start.AddMinutes(3)));
        Assert.Equal(PrescriptionEvidenceStatus.Blocked, evidence.Status);
    }
}
