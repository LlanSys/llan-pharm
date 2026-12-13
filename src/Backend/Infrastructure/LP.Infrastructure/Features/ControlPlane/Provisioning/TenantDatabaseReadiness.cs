using System.Data.Common;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging;
using Npgsql;
using LP.Application.Features.ControlPlane.Tenants.Contracts;
using LP.Domain.Features.ControlPlane.Tenants.Entities;
using LP.Domain.Shared;
using LP.Persistence.Features.IAM.DataContext;
using LP.Persistence.Features.Shared.DataContext;
using LP.Persistence.Features.Operations.DataContext;
using LP.Persistence.Features.Accounting.DataContext;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Dtos.Common;

namespace LP.Infrastructure.Features.ControlPlane.Provisioning;

internal sealed partial class TenantDatabaseReadiness(
    TimeProvider clock,
    ILogger<TenantDatabaseReadiness> logger) : ITenantDatabaseReadiness
{
    public async Task<AppResponse<bool>> VerifyAsync(
        Guid tenantId,
        string connectionString,
        string provider,
        CancellationToken cancellationToken,
        bool requireIsolated = true)
    {
        try
        {
            await using var iam = CreateIam(connectionString, provider);
            await using var shared = CreateShared(connectionString, provider);
            await using var operations = CreateOperations(connectionString, tenantId);
            await using var accounting = CreateAccounting(connectionString, tenantId);
            foreach (var context in new DbContext[] { iam, shared, operations, accounting })
            {
                if ((await context.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).Any())
                {
                    return AppResponses.Failure<bool>("Apply all destination workspace migrations before completing this operation.");
                }

                if (requireIsolated && await ContainsForeignWorkspaceAsync(context, tenantId, cancellationToken).ConfigureAwait(false))
                {
                    return AppResponses.Failure<bool>("The destination contains data owned by another workspace.");
                }
            }

            return AppResponses.Success(true);
        }
        catch (Exception exception) when (exception is DbException or ArgumentException or InvalidOperationException)
        {
            LogDestinationUnavailable(logger, exception);
            return AppResponses.Failure<bool>("The destination workspace database could not be verified.");
        }
    }

    private IamDBContext CreateIam(string connection, string provider)
    {

        if (DatabaseProviders.Is(provider, DatabaseProviders.PostgreSql))
        {
            var settings = new NpgsqlConnectionStringBuilder(connection);
            ValidateDatabase(settings.Database, settings.Host);
            return new IamPostgreSqlDBContext(
                new DbContextOptionsBuilder<IamPostgreSqlDBContext>()
                    .UseNpgsql(connection, postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory_IAM")).Options, clock);
        }

        throw new ArgumentException("Unsupported destination database provider.");
    }

    private SharedDBContext CreateShared(string connection, string provider)
    {

        if (DatabaseProviders.Is(provider, DatabaseProviders.PostgreSql))
        {
            return new SharedPostgreSqlDBContext(
                new DbContextOptionsBuilder<SharedPostgreSqlDBContext>()
                    .UseNpgsql(connection, postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory_Shared")).Options,
                clock, null!, null!);
        }

        throw new ArgumentException("Unsupported destination database provider.");
    }

    private OperationsPostgreSqlDBContext CreateOperations(string connection, Guid tenantId)
    {
        return new OperationsPostgreSqlDBContext(new DbContextOptionsBuilder<OperationsPostgreSqlDBContext>()
            .UseNpgsql(connection, postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory_Operations")).Options,
            clock, new VerificationTenant(tenantId), new VerificationActor());
    }

    private AccountingPostgreSqlDBContext CreateAccounting(string connection, Guid tenantId)
    {
        return new AccountingPostgreSqlDBContext(new DbContextOptionsBuilder<AccountingPostgreSqlDBContext>()
            .UseNpgsql(connection, postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory_Accounting")).Options,
            clock, new VerificationTenant(tenantId), new VerificationActor());
    }

    private sealed class VerificationTenant(Guid id) : ICurrentTenantProvider
    {
        public Guid TenantId => id;
    }

    private sealed class VerificationActor : ICurrentActorProvider
    {
        public string ActorId => ICurrentActorProvider.SystemActor;
    }

    private static void ValidateDatabase(string? database, string? server)
    {
        string[] reserved =
        [
            "postgres", "template0", "template1",
        ];
        if (string.IsNullOrWhiteSpace(database) || string.IsNullOrWhiteSpace(server)
            || reserved.Contains(database, StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Choose an explicit workspace database.");
        }
    }

    private static async Task<bool> ContainsForeignWorkspaceAsync(
        DbContext context,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        string Quote(string identifier)
        {
            if (context.Database.IsNpgsql())
            {
                return "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
            }
            throw new InvalidOperationException("Unsupported destination database provider.");
        }

        await context.Database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = context.Database.GetDbConnection().CreateCommand();
        command.CommandTimeout = 30;
        var tenantParameter = command.CreateParameter();
        tenantParameter.ParameterName = "@tenant";
        tenantParameter.Value = tenantId;
        command.Parameters.Add(tenantParameter);
        var platformParameter = command.CreateParameter();
        platformParameter.ParameterName = "@platform";
        platformParameter.Value = Tenant.PlatformTenantId;
        command.Parameters.Add(platformParameter);

        var queries = new List<string>();
        foreach (var entity in context.Model.GetEntityTypes())
        {
            var property = entity.FindProperty("TenantId");
            var table = entity.GetTableName();
            if (property?.ClrType != typeof(Guid) || table is null || entity.BaseType is not null)
            {
                continue;
            }

            var schema = entity.GetSchema();
            var column = property.GetColumnName(StoreObjectIdentifier.Table(table, schema))!;
            var qualified = schema is null ? Quote(table) : Quote(schema) + "." + Quote(table);
            // These shipped metadata tables contain platform defaults in a freshly migrated database.
            var platformDefaults = table is "MenuItems" or "MenuIcons" or "MenuPlacements" or "MenuRoutes"
                or "Permissions" or "PermissionActions" or "PermissionContexts" or "PermissionResources" or "EmailTemplates";
            queries.Add("SELECT 1 FROM " + qualified + " WHERE " + Quote(column) + " <> @tenant"
                + (platformDefaults ? " AND " + Quote(column) + " <> @platform" : string.Empty));
        }

        if (queries.Count == 0)
        {
            return false;
        }

        command.CommandText = "SELECT CASE WHEN EXISTS (" + string.Join(" UNION ALL ", queries) + ") THEN 1 ELSE 0 END";
        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt32(result, CultureInfo.InvariantCulture) == 1;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Destination workspace database verification failed.")]
    private static partial void LogDestinationUnavailable(ILogger logger, Exception exception);
}
