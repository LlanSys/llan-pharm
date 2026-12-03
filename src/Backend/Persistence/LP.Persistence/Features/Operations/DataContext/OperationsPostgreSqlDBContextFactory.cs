using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Common.DesignTime;
using LP.Persistence.Features.Shared.Migrations.Generators;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;
namespace LP.Persistence.Features.Operations.DataContext;

public sealed class OperationsPostgreSqlDBContextFactory : IDesignTimeDbContextFactory<OperationsPostgreSqlDBContext>
{
    public OperationsPostgreSqlDBContext CreateDbContext(string[] args)
    {
        var configuration = DesignTimeConfigurationFactory.Create();
        var connection = DesignTimeConfigurationFactory.GetConnectionString(configuration, "OperationsConnection", "DefaultPostgreSqlConnection");
        var options = new DbContextOptionsBuilder<OperationsPostgreSqlDBContext>()
            .UseNpgsql(connection, postgres => DesignTimeConfigurationFactory.ConfigurePostgreSql(postgres, "__EFMigrationsHistory_Operations"))
            .ReplaceService<IMigrationsSqlGenerator, IdempotentNpgsqlMigrationsSqlGenerator>();

        return new OperationsPostgreSqlDBContext(options.Options, TimeProvider.System, new DesignTenant(), new DesignActor());
    }
    private sealed class DesignTenant : ICurrentTenantProvider
    {
        public Guid TenantId => Guid.Empty;
    }
    private sealed class DesignActor : ICurrentActorProvider
    {
        public string ActorId => ICurrentActorProvider.SystemActor;
    }
}
