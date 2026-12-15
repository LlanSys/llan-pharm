using LP.Domain.Features.ControlPlane.Tenants.Contracts.Repositories;
using LP.Domain.Features.ControlPlane.Tenants.Entities;
using LP.Persistence.Common;
using LP.Persistence.Common.Repositories;
using LP.Persistence.Features.ControlPlane.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LP.Persistence.Features.ControlPlane.Tenants.Repositories;

public class TenantRepository(ControlPlaneDBContext context) : Repository<Tenant>(context), ITenantRepository
{
    private readonly ControlPlaneDBContext _context = context;

    public async Task<long> NextCustomerNumberAsync(CancellationToken cancellationToken)
    {
        var numbers = await _context.Database.SqlQueryRaw<long>("SELECT nextval('\"CustomerNumbers\"') AS \"Value\"").ToListAsync(cancellationToken).ConfigureAwait(false);

        return numbers.Single();
    }

    public IQueryable<Tenant> WhereDisplayNameContains(IQueryable<Tenant> query, string text) =>
        query.WhereAnyContains(_context, text, tenant => tenant.DisplayName);
}
