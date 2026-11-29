using LP.Domain.Shared.Contracts;
using LP.Domain.Shared.Contracts.Repositories;
using LP.Domain.Features.Operations.Branches.Entities;
using LP.Domain.Features.Operations.Enrollment.Entities;
namespace LP.Domain.Features.Operations.Contracts;

public interface IOperationsUnitOfWork : ITransactionalUnitOfWork
{
    IRepository<PharmacyBranch> Branches { get; }
    IRepository<TillRegistration> Tills { get; }
    IRepository<EnrollmentAudit> Audit { get; }
    Task LockTenantAsync(CancellationToken cancellationToken);
}
