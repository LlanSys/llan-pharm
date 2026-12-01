namespace LP.Application.Features.Operations.ClinicalIntake;

public interface IPrescriptionSafetyProtection
{
    byte[] Protect(Guid tenantId, Guid recordId, string document);
    string? TryUnprotect(Guid tenantId, Guid recordId, byte[] document);
}
