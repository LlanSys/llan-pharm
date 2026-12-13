using LP.Domain.Features.Operations.Contracts;
using LP.Persistence.Common.Interceptors;
using LP.Persistence.Features.Operations.DataContext;
using LP.Persistence.Features.Operations.Directory;
using LP.Persistence.Features.Shared.Migrations.Generators;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace LP.Persistence.Features.Operations.Extensions;

public static class OperationsPersistenceDI
{
    public static IServiceCollection AddOperationsPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("OperationsConnection")
            ?? configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("OperationsConnection (or DefaultConnection) is required.");

        services.AddDbContext<OperationsDBContext, OperationsPostgreSqlDBContext>((provider, options) =>
            options.UseNpgsql(connection, postgres =>
            {
                postgres.EnableRetryOnFailure();
                postgres.MigrationsHistoryTable("__EFMigrationsHistory_Operations");
            }).ReplaceService<IMigrationsSqlGenerator, IdempotentNpgsqlMigrationsSqlGenerator>()
            .AddInterceptors(provider.GetRequiredService<TenantConnectionInterceptor>()));

        services.AddScoped<IOperationsUnitOfWork, OperationsUnitOfWork>();
        services.AddScoped<IOperationsDirectory, OperationsDirectory>();
        services.AddScoped<IStockLedgerFeed, StockLedgerFeed>();
        return services;
    }
}
