using LP.Domain.Features.ControlPlane.Auditing.Entities;
using LP.Domain.Shared.Contracts.Repositories;

namespace LP.Domain.Features.ControlPlane.Auditing.Contracts.Repositories;

public interface IImpersonationRecordRepository : IRepository<ImpersonationRecord>
{
}
