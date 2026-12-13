using LP.Domain.Features.Accounting.Contracts;
using LP.Persistence.Common.Interceptors;
using LP.Persistence.Features.Accounting.DataContext;
using LP.Persistence.Features.Shared.Migrations.Generators;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LP.Persistence.Features.Accounting.Extensions;

public static class AccountingPersistenceDI
{
    public static IServiceCollection AddAccountingPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("AccountingConnection")
            ?? configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("AccountingConnection (or DefaultConnection) is required.");

        services.AddDbContext<AccountingDBContext, AccountingPostgreSqlDBContext>((provider, options) =>
            options.UseNpgsql(connection, postgres =>
            {
                postgres.EnableRetryOnFailure();
                postgres.MigrationsHistoryTable("__EFMigrationsHistory_Accounting");
            }).ReplaceService<IMigrationsSqlGenerator, IdempotentNpgsqlMigrationsSqlGenerator>()
            .AddInterceptors(provider.GetRequiredService<TenantConnectionInterceptor>()));

        services.AddScoped<IAccountingUnitOfWork, AccountingUnitOfWork>();
        return services;
    }
}
