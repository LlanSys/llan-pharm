using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Operations.ClinicalIntake.Entities;

public sealed class PrescriptionSupplyRule : BaseEntity
{
    private PrescriptionSupplyRule()
    {
    }

    [SetsRequiredMembers]
    public PrescriptionSupplyRule(Guid operationId, Guid branchId, Guid policyId, Guid productId, Guid formulationId,
        string sourceVersion, int catalogVersion, int revision, string classification, bool allowPartial, string evidenceReference,
        string actor, DateTimeOffset now)
    {
        if (revision < 1 || classification is not ("Routine" or "Restricted" or "Excluded")
            || (classification != "Routine" && allowPartial))
        {
            throw new ArgumentException("Supply classification and partial policy must be consistent.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(evidenceReference);
        OperationId = operationId;
        BranchId = branchId;
        PolicyId = policyId;
        ProductId = productId;
        FormulationId = formulationId;
        SourceVersion = sourceVersion;
        CatalogVersion = catalogVersion;
        Revision = revision;
        Classification = classification;
        AllowPartial = allowPartial;
        EvidenceReference = evidenceReference.Trim();
        CreatedBy = actor;
        CreatedAt = now;
    }

    public Guid OperationId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid PolicyId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid FormulationId { get; private set; }
    public string SourceVersion { get; private set; } = "";
    public int CatalogVersion { get; private set; } = 1;
    public int Revision { get; private set; }
    public string Classification { get; private set; } = "";
    public bool AllowPartial { get; private set; }
    public string EvidenceReference { get; private set; } = "";
}
