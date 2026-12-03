using LP.Domain.Features.Operations.ClinicalIntake.Entities;
using LP.Domain.Features.Operations.ProfessionalAccess.Entities;
using LP.Domain.Features.Operations.StockJournal.Entities;
using LP.Domain.Features.Operations.StockAuthority.Entities;
using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Features.Operations.StockFoundation.Contracts;
using LP.Domain.Shared.Contracts;
using LP.Domain.Shared.Contracts.Repositories;
using LP.Domain.Features.Operations.Branches.Entities;
using LP.Domain.Features.Operations.Enrollment.Entities;
namespace LP.Domain.Features.Operations.Contracts;

public interface IOperationsUnitOfWork : ITransactionalUnitOfWork
{
    IRepository<PharmacyBranch> Branches
    {
        get;
    }
    IRepository<TillRegistration> Tills
    {
        get;
    }
    IRepository<EnrollmentAudit> Audit
    {
        get;
    }
    IStockLedgerReader StockLedger
    {
        get;
    }
    IRepository<LegalOwner> LegalOwners
    {
        get;
    }
    IRepository<CatalogIngredient> CatalogIngredients
    {
        get;
    }
    IRepository<CatalogFormulation> CatalogFormulations
    {
        get;
    }
    IRepository<CatalogProduct> CatalogProducts
    {
        get;
    }
    IRepository<CatalogProductChange> CatalogProductChanges
    {
        get;
    }
    IRepository<ProductPack> ProductPacks
    {
        get;
    }

    IRepository<ProductPackChange> ProductPackChanges
    {
        get;
    }
    IRepository<StockLocation> StockLocations
    {
        get;
    }
    IRepository<StockBatch> StockBatches
    {
        get;
    }
    IRepository<StockBalance> StockBalances
    {
        get;
    }
    IRepository<StockDocument> StockDocuments
    {
        get;
    }
    IRepository<StockTransfer> StockTransfers
    {
        get;
    }
    IRepository<Stocktake> Stocktakes
    {
        get;
    }
    IRepository<TransferDiscrepancy> TransferDiscrepancies
    {
        get;
    }

    IRepository<InventoryEvent> InventoryEvents
    {
        get;
    }
    IRepository<StockMovement> StockMovements
    {
        get;
    }
    IRepository<StockAuthorityWindow> AuthorityWindows
    {
        get;
    }
    IRepository<StockAllocation> StockAllocations
    {
        get;
    }
    IRepository<StockBudgetReturn> StockBudgetReturns
    {
        get;
    }
    IRepository<OfflineStaffAssignment> OfflineStaffAssignments
    {
        get;
    }
    IRepository<OfflineStaffAuthority> OfflineStaffAuthorities
    {
        get;
    }
    IRepository<StockConsumptionEntry> StockConsumptionEntries
    {
        get;
    }
    IRepository<StockWindowSettlement> StockWindowSettlements
    {
        get;
    }

    IRepository<ProfessionalIdentity> ProfessionalIdentityRecords
    {
        get;
    }
    IRepository<ProfessionalCredential> ProfessionalCredentialRecords
    {
        get;
    }
    IRepository<BranchDutyAssignment> BranchDutyAssignmentRecords
    {
        get;
    }
    IRepository<BranchPracticePermit> BranchPracticePermitRecords
    {
        get;
    }
    IRepository<ProfessionalPolicy> ProfessionalPolicyRecords
    {
        get;
    }
    IRepository<ProfessionalAccessAudit> ProfessionalAccessAuditRecords
    {
        get;
    }

    IRepository<PatientRecord> PatientRecords
    {
        get;
    }
    IRepository<PatientMerge> PatientMerges
    {
        get;
    }
    IRepository<PrescriptionIntake> PrescriptionIntakes
    {
        get;
    }

    IRepository<PrescriptionEvidence> PrescriptionEvidenceRecords
    {
        get;
    }

    IRepository<PrescriptionSafetyRevision> PrescriptionSafetyRevisions
    {
        get;
    }

    IRepository<PrescriptionRegimenRevision> PrescriptionRegimenRevisions
    {
        get;
    }

    IRepository<PrescriptionSupplyRule> PrescriptionSupplyRules
    {
        get;
    }

    IRepository<PrescriptionReleaseDecision> PrescriptionReleaseDecisions
    {
        get;
    }

    Task LockTenantAsync(CancellationToken cancellationToken);
}
