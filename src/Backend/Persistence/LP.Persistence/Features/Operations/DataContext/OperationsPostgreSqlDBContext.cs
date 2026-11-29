using LP.Domain.Shared.Contracts.Common;
using Microsoft.EntityFrameworkCore;
namespace LP.Persistence.Features.Operations.DataContext;

public sealed class OperationsPostgreSqlDBContext(DbContextOptions<OperationsPostgreSqlDBContext> options,
    TimeProvider clock, ICurrentTenantProvider tenant, ICurrentActorProvider actor)
    : OperationsDBContext(options, clock, tenant, actor);
