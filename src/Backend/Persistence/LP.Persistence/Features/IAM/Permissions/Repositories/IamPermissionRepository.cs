using Microsoft.EntityFrameworkCore;
using LP.Domain.Features.IAM.Permissions.Contracts.Repositories;
using LP.Domain.Features.IAM.Permissions.Entities;
using LP.Persistence.Common.Repositories;
using LP.Persistence.Features.IAM.DataContext;

namespace LP.Persistence.Features.IAM.Permissions.Repositories;

public sealed class IamPermissionRepository(IamDBContext context)
    : Repository<Permission>(context), IPermissionRepository
{
    public Task<bool> HasUsedKeyAsync(string key, CancellationToken cancellationToken)
    {
        var tenantId = context.CurrentTenantId;
        return context.Permissions.IgnoreQueryFilters().AnyAsync(permission =>
            permission.TenantId == tenantId && permission.Key == key, cancellationToken);
    }
}
