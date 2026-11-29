using LP.Domain.Features.ControlPlane.Auditing.Contracts.Repositories;
using LP.Domain.Features.ControlPlane.Auditing.Entities;
using LP.Persistence.Common;
using LP.Persistence.Common.Repositories;
using LP.Persistence.Features.ControlPlane.DataContext;

namespace LP.Persistence.Features.ControlPlane.Auditing.Repositories;

internal sealed class ImpersonationRecordRepository : Repository<ImpersonationRecord>, IImpersonationRecordRepository
{
    public ImpersonationRecordRepository(ControlPlaneDBContext context) : base(context)
    {
    }
}
