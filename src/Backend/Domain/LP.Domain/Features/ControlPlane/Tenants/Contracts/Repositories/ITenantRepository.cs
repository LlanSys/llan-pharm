using LP.Domain.Features.ControlPlane.Tenants.Entities;
using LP.Domain.Shared.Contracts.Repositories;

namespace LP.Domain.Features.ControlPlane.Tenants.Contracts.Repositories;

public interface ITenantRepository : IRepository<Tenant>
{
}
