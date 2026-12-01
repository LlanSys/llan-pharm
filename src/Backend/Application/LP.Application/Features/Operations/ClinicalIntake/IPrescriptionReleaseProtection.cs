namespace LP.Application.Features.Operations.ClinicalIntake;

public interface IPrescriptionReleaseProtection
{
    byte[] Protect(Guid tenantId, Guid recordId, string document);
    string? TryUnprotect(Guid tenantId, Guid recordId, byte[] document);
}
