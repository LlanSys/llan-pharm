using LP.Domain.Features.Operations.ClinicalIntake.Entities;
using LP.Domain.Features.Operations.ProfessionalAccess.Entities;
using LP.Domain.Features.Operations.StockJournal.Entities;
using LP.Domain.Features.Operations.StockAuthority.Entities;
using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using LP.Domain.Features.Operations.Enrollment.Entities;
using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Common;
using Microsoft.EntityFrameworkCore;
namespace LP.Persistence.Features.Operations.DataContext;

public class OperationsDBContext(DbContextOptions options, TimeProvider clock,
    ICurrentTenantProvider tenant, ICurrentActorProvider actor) : DbContext(options), ITenantFilteredDBContext
{
    public Guid CurrentTenantId => tenant.TenantId;
    public DbSet<PharmacyBranch> Branches => Set<PharmacyBranch>();
    public DbSet<TillRegistration> Tills => Set<TillRegistration>();
    public DbSet<EnrollmentAudit> EnrollmentAudits => Set<EnrollmentAudit>();

    public DbSet<LegalOwner> LegalOwners => Set<LegalOwner>();
    public DbSet<CatalogIngredient> CatalogIngredients => Set<CatalogIngredient>();
    public DbSet<CatalogFormulation> CatalogFormulations => Set<CatalogFormulation>();
    public DbSet<CatalogProduct> CatalogProducts => Set<CatalogProduct>();
    public DbSet<CatalogProductChange> CatalogProductChanges => Set<CatalogProductChange>();
    public DbSet<ProductPack> ProductPacks => Set<ProductPack>();

    public DbSet<ProductPackChange> ProductPackChanges => Set<ProductPackChange>();
    public DbSet<StockLocation> StockLocations => Set<StockLocation>();
    public DbSet<StockBatch> StockBatches => Set<StockBatch>();
    public DbSet<StockBalance> StockBalances => Set<StockBalance>();
    public DbSet<StockDocument> StockDocuments => Set<StockDocument>();
    public DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();
    public DbSet<Stocktake> Stocktakes => Set<Stocktake>();
    public DbSet<StocktakeLine> StocktakeLines => Set<StocktakeLine>();
    public DbSet<TransferDiscrepancy> TransferDiscrepancies => Set<TransferDiscrepancy>();
    public DbSet<InventoryEvent> InventoryEvents => Set<InventoryEvent>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    public DbSet<StockAuthorityWindow> AuthorityWindows => Set<StockAuthorityWindow>();
    public DbSet<StockAllocation> StockAllocations => Set<StockAllocation>();

    public DbSet<StockBudgetReturn> StockBudgetReturns => Set<StockBudgetReturn>();

    public DbSet<OfflineStaffAssignment> OfflineStaffAssignments => Set<OfflineStaffAssignment>();
    public DbSet<OfflineStaffAuthority> OfflineStaffAuthorities => Set<OfflineStaffAuthority>();
    public DbSet<StockConsumptionEntry> StockConsumptionEntries => Set<StockConsumptionEntry>();
    public DbSet<StockWindowSettlement> StockWindowSettlements => Set<StockWindowSettlement>();

    public DbSet<PatientRecord> PatientRecords => Set<PatientRecord>();
    public DbSet<PatientMerge> PatientMerges => Set<PatientMerge>();
    public DbSet<PrescriptionIntake> PrescriptionIntakes => Set<PrescriptionIntake>();

    public DbSet<PrescriptionRegimenRevision> PrescriptionRegimenRevisions => Set<PrescriptionRegimenRevision>();

    public DbSet<PrescriptionSupplyRule> PrescriptionSupplyRules => Set<PrescriptionSupplyRule>();

    public DbSet<PrescriptionReleaseDecision> PrescriptionReleaseDecisions => Set<PrescriptionReleaseDecision>();

    public DbSet<PrescriptionSafetyRevision> PrescriptionSafetyRevisions => Set<PrescriptionSafetyRevision>();

    public DbSet<PrescriptionEvidence> PrescriptionEvidenceRecords => Set<PrescriptionEvidence>();

    public DbSet<ProfessionalIdentity> ProfessionalIdentityRecords => Set<ProfessionalIdentity>();
    public DbSet<ProfessionalCredential> ProfessionalCredentialRecords => Set<ProfessionalCredential>();
    public DbSet<BranchDutyAssignment> BranchDutyAssignmentRecords => Set<BranchDutyAssignment>();
    public DbSet<BranchPracticePermit> BranchPracticePermitRecords => Set<BranchPracticePermit>();
    public DbSet<ProfessionalPolicy> ProfessionalPolicyRecords => Set<ProfessionalPolicy>();
    public DbSet<ProfessionalAccessAudit> ProfessionalAccessAuditRecords => Set<ProfessionalAccessAudit>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OperationsDBContext).Assembly,
            type => type.Namespace == "LP.Persistence.Features.Operations.EntityConfigurations");

        DBContextHelper.ApplyStandardModelConventions(modelBuilder, this);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        throw new NotSupportedException("Use asynchronous tenant-scoped persistence.");
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        DBContextHelper.EnforceTenantOwnership(ChangeTracker, CurrentTenantId);
        DBContextHelper.StampPostgreSqlConcurrency(this);
        DBContextHelper.UpdateAuditAndSoftDelete(ChangeTracker, actor.ActorId, CurrentTenantId, clock.GetUtcNow());
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
}
