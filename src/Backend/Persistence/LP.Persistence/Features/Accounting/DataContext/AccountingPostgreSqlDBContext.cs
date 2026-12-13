using LP.Domain.Shared.Contracts.Common;
using Microsoft.EntityFrameworkCore;

namespace LP.Persistence.Features.Accounting.DataContext;

public sealed class AccountingPostgreSqlDBContext(DbContextOptions<AccountingPostgreSqlDBContext> options,
    TimeProvider clock, ICurrentTenantProvider tenant, ICurrentActorProvider actor)
    : AccountingDBContext(options, clock, tenant, actor);
