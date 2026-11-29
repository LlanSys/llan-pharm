using LP.Domain.Features.ControlPlane.Tenants.Contracts.Repositories;
using LP.Domain.Features.ControlPlane.Tenants.Entities;
using LP.Persistence.Common;
using LP.Persistence.Common.Repositories;
using LP.Persistence.Features.ControlPlane.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LP.Persistence.Features.ControlPlane.Tenants.Repositories;

public class DeploymentStampRepository : Repository<DeploymentStamp>, IDeploymentStampRepository
{
    public DeploymentStampRepository(ControlPlaneDBContext context) : base(context)
    {
    }
}
