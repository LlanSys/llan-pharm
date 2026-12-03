namespace LP.Application.Features.Operations.ClinicalIntake;

public interface IPrescriptionRegimenProtection
{
    byte[] Protect(Guid tenantId, Guid recordId, string document, bool review = false);
    string? TryUnprotect(Guid tenantId, Guid recordId, byte[] document, bool review = false);
}
