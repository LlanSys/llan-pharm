using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Common.DesignTime;
using LP.Persistence.Features.Shared.Migrations.Generators;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;

namespace LP.Persistence.Features.Accounting.DataContext;

public sealed class AccountingPostgreSqlDBContextFactory : IDesignTimeDbContextFactory<AccountingPostgreSqlDBContext>
{
    public AccountingPostgreSqlDBContext CreateDbContext(string[] args)
    {
        var configuration = DesignTimeConfigurationFactory.Create();
        var connection = DesignTimeConfigurationFactory.GetConnectionString(configuration, "AccountingConnection", "DefaultPostgreSqlConnection");
        var options = new DbContextOptionsBuilder<AccountingPostgreSqlDBContext>()
            .UseNpgsql(connection, postgres => DesignTimeConfigurationFactory.ConfigurePostgreSql(postgres, "__EFMigrationsHistory_Accounting"))
            .ReplaceService<IMigrationsSqlGenerator, IdempotentNpgsqlMigrationsSqlGenerator>();

        return new AccountingPostgreSqlDBContext(options.Options, TimeProvider.System, new DesignTenant(), new DesignActor());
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
