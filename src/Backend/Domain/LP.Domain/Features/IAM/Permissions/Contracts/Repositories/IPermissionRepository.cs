using LP.Domain.Features.IAM.Permissions.Entities;
using LP.Domain.Shared.Contracts.Repositories;

namespace LP.Domain.Features.IAM.Permissions.Contracts.Repositories;

public interface IPermissionRepository : IRepository<Permission>
{
    Task<bool> HasUsedKeyAsync(string key, CancellationToken cancellationToken);
}
