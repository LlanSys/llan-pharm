namespace LP.Application.Features.Operations.ClinicalIntake;

public interface IPrescriptionEvidenceProtector
{
    byte[] Protect(Guid tenantId, Guid evidenceId, byte[] content);
    byte[]? TryUnprotect(Guid tenantId, Guid evidenceId, byte[] content);
}
