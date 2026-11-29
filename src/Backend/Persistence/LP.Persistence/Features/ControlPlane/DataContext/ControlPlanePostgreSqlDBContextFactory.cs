using LP.Persistence.Common.DesignTime;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;
using LP.Persistence.Features.Shared.Migrations.Generators;

namespace LP.Persistence.Features.ControlPlane.DataContext;

public class ControlPlanePostgreSqlDBContextFactory : IDesignTimeDbContextFactory<ControlPlanePostgreSqlDBContext>
{
    public ControlPlanePostgreSqlDBContext CreateDbContext(string[] args)
    {
        var configuration = DesignTimeConfigurationFactory.Create();
        var optionsBuilder = new DbContextOptionsBuilder<ControlPlanePostgreSqlDBContext>();
        var connectionString = DesignTimeConfigurationFactory.GetConnectionString(configuration, "ControlPlaneConnection", "DefaultPostgreSqlConnection");

        optionsBuilder.UseNpgsql(
            connectionString,
            pgOptions => DesignTimeConfigurationFactory.ConfigurePostgreSql(pgOptions, "__EFMigrationsHistory_ControlPlane")).ReplaceService<IMigrationsSqlGenerator, IdempotentNpgsqlMigrationsSqlGenerator>();
        return new ControlPlanePostgreSqlDBContext(optionsBuilder.Options, TimeProvider.System);
    }
}
