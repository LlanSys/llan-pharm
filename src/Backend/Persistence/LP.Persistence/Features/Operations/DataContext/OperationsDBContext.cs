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
