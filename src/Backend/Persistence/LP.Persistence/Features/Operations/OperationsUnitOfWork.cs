using LP.Domain.Features.Operations.ClinicalIntake.Entities;
using LP.Domain.Features.Operations.ProfessionalAccess.Entities;
using LP.Domain.Features.Operations.StockJournal.Entities;
using LP.Domain.Features.Operations.StockAuthority.Entities;
using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Features.Operations.StockFoundation.Contracts;
using LP.Persistence.Features.Operations.StockFoundation.Repositories;
using LP.Domain.Features.Operations.Branches.Entities;
using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Features.Operations.Enrollment.Entities;
using LP.Domain.Shared.Contracts.Repositories;
using LP.Persistence.Common;
using LP.Persistence.Common.Repositories;
using LP.Persistence.Features.Operations.DataContext;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
namespace LP.Persistence.Features.Operations;

public sealed class OperationsUnitOfWork(OperationsDBContext db, IPublisher publisher,
    ILogger<OperationsUnitOfWork> logger, TimeProvider clock)
    : BaseUnitOfWork<OperationsDBContext>(db, publisher, logger, clock), IOperationsUnitOfWork
{
    public IRepository<PharmacyBranch> Branches { get; } = new Repository<PharmacyBranch>(db);
    public IRepository<TillRegistration> Tills { get; } = new Repository<TillRegistration>(db);
    public IRepository<EnrollmentAudit> Audit { get; } = new Repository<EnrollmentAudit>(db);

    public IStockLedgerReader StockLedger { get; } = new StockLedgerReader(db);
    public IRepository<LegalOwner> LegalOwners { get; } = new Repository<LegalOwner>(db);
    public IRepository<CatalogIngredient> CatalogIngredients { get; } = new Repository<CatalogIngredient>(db);
    public IRepository<CatalogFormulation> CatalogFormulations { get; } = new Repository<CatalogFormulation>(db);
    public IRepository<CatalogProduct> CatalogProducts { get; } = new Repository<CatalogProduct>(db);
    public IRepository<CatalogProductChange> CatalogProductChanges { get; } = new Repository<CatalogProductChange>(db);
    public IRepository<ProductPack> ProductPacks { get; } = new Repository<ProductPack>(db);

    public IRepository<ProductPackChange> ProductPackChanges { get; } = new Repository<ProductPackChange>(db);
    public IRepository<StockLocation> StockLocations { get; } = new Repository<StockLocation>(db);
    public IRepository<StockBatch> StockBatches { get; } = new Repository<StockBatch>(db);
    public IRepository<StockBalance> StockBalances { get; } = new Repository<StockBalance>(db);
    public IRepository<StockDocument> StockDocuments { get; } = new Repository<StockDocument>(db);
    public IRepository<StockTransfer> StockTransfers { get; } = new Repository<StockTransfer>(db);
    public IRepository<Stocktake> Stocktakes { get; } = new Repository<Stocktake>(db);
    public IRepository<TransferDiscrepancy> TransferDiscrepancies { get; } = new Repository<TransferDiscrepancy>(db);
    public IRepository<InventoryEvent> InventoryEvents { get; } = new Repository<InventoryEvent>(db);
    public IRepository<StockMovement> StockMovements { get; } = new Repository<StockMovement>(db);

    public IRepository<StockAuthorityWindow> AuthorityWindows { get; } = new Repository<StockAuthorityWindow>(db);
    public IRepository<StockAllocation> StockAllocations { get; } = new Repository<StockAllocation>(db);

    public IRepository<StockBudgetReturn> StockBudgetReturns { get; } = new Repository<StockBudgetReturn>(db);

    public IRepository<OfflineStaffAssignment> OfflineStaffAssignments { get; } = new Repository<OfflineStaffAssignment>(db);
    public IRepository<OfflineStaffAuthority> OfflineStaffAuthorities { get; } = new Repository<OfflineStaffAuthority>(db);
    public IRepository<StockConsumptionEntry> StockConsumptionEntries { get; } = new Repository<StockConsumptionEntry>(db);
    public IRepository<StockWindowSettlement> StockWindowSettlements { get; } = new Repository<StockWindowSettlement>(db);

    public IRepository<ProfessionalIdentity> ProfessionalIdentityRecords { get; } = new Repository<ProfessionalIdentity>(db);
    public IRepository<ProfessionalCredential> ProfessionalCredentialRecords { get; } = new Repository<ProfessionalCredential>(db);
    public IRepository<BranchDutyAssignment> BranchDutyAssignmentRecords { get; } = new Repository<BranchDutyAssignment>(db);
    public IRepository<BranchPracticePermit> BranchPracticePermitRecords { get; } = new Repository<BranchPracticePermit>(db);
    public IRepository<ProfessionalPolicy> ProfessionalPolicyRecords { get; } = new Repository<ProfessionalPolicy>(db);
    public IRepository<ProfessionalAccessAudit> ProfessionalAccessAuditRecords { get; } = new Repository<ProfessionalAccessAudit>(db);

    public IRepository<PatientRecord> PatientRecords { get; } = new Repository<PatientRecord>(db);
    public IRepository<PatientMerge> PatientMerges { get; } = new Repository<PatientMerge>(db);
    public IRepository<PrescriptionIntake> PrescriptionIntakes { get; } = new Repository<PrescriptionIntake>(db);

    public IRepository<PrescriptionEvidence> PrescriptionEvidenceRecords { get; } = new Repository<PrescriptionEvidence>(db);

    public IRepository<PrescriptionSafetyRevision> PrescriptionSafetyRevisions { get; } = new Repository<PrescriptionSafetyRevision>(db);

    public IRepository<PrescriptionRegimenRevision> PrescriptionRegimenRevisions { get; } = new Repository<PrescriptionRegimenRevision>(db);

    public IRepository<PrescriptionSupplyRule> PrescriptionSupplyRules { get; } = new Repository<PrescriptionSupplyRule>(db);

    public IRepository<PrescriptionReleaseDecision> PrescriptionReleaseDecisions { get; } = new Repository<PrescriptionReleaseDecision>(db);

    public async Task LockTenantAsync(CancellationToken cancellationToken)
    {
        // One consistently ordered transaction-owned lock serializes this low-volume setup workflow.
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"LP:Operations:{db.CurrentTenantId:D}"));
        var key = BinaryPrimitives.ReadInt64LittleEndian(bytes);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({key})", cancellationToken).ConfigureAwait(false);
    }
}
