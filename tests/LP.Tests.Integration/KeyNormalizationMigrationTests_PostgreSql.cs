using LP.Domain.Features.ControlPlane.Modules.Entities;
using LP.Domain.Features.ControlPlane.Tenants.Entities;
using LP.Persistence.Features.ControlPlane.DataContext;
using LP.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace LP.Tests.Integration;

/// <summary>Module keys, tenant identifiers and host names written before they had one stored form are normalized by the upgrade.</summary>
public sealed class KeyNormalizationMigrationTests_PostgreSql(PostgreSqlDbFixture fixture) : IClassFixture<PostgreSqlDbFixture>
{
    private const string Before = "_AccountingPayablesCatalogue";
    private readonly string _connection = new NpgsqlConnectionStringBuilder(fixture.GetConnectionString())
    {
        Database = $"key_case_{Guid.CreateVersion7():N}"
    }.ConnectionString;

    [Fact]
    public async Task Upgrade_normalizes_keys_and_keeps_the_active_row_of_a_duplicated_module()
    {
        await using var db = CreateContext();
        await MigrateToAsync(db, Before);
        var tenantId = await InsertTenantAsync(db, " Jamii-Demo", "Jamii.Example.COM.");
        await InsertModuleAsync(db, tenantId, "stock", active: false);
        await InsertModuleAsync(db, tenantId, "Stock", active: true);
        await InsertModuleAsync(db, tenantId, " Payroll ", active: false);
        await InsertFlagAsync(db, tenantId, "Stock");
        await InsertFlagAsync(db, tenantId, "stock");

        await db.Database.MigrateAsync();

        // Read the stored text itself: the entity setters would hide a row the migration missed.
        Assert.Equal(["jamii-demo|jamii.example.com"], await StoredAsync(db,
            "SELECT \"Identifier\" || '|' || \"HostName\" AS \"Value\" FROM \"Tenants\" WHERE \"Id\" = {0}", tenantId));
        Assert.Equal(["payroll|false", "stock|true"], await StoredAsync(db,
            "SELECT \"ModuleKey\" || '|' || \"IsActive\" AS \"Value\" FROM \"TenantModules\" WHERE \"TenantId\" = {0}", tenantId));
        Assert.Equal(["stock|transfers"], await StoredAsync(db,
            "SELECT \"ModuleKey\" || '|' || \"Key\" AS \"Value\" FROM \"ModuleFeatureFlags\" WHERE \"ScopeTenantId\" = {0}", tenantId));
        Assert.Equal(["core|true", "iam|true", "payments|true", "shared|true", "showcase|true"], await StoredAsync(db,
            "SELECT \"ModuleKey\" || '|' || \"IsActive\" AS \"Value\" FROM \"TenantModules\" WHERE \"TenantId\" = {0}", Tenant.PlatformTenantId));
    }

    [Theory]
    [InlineData("umoja", "one.example.com", "Umoja", "two.example.com", "identifiers")]
    [InlineData("first", "umoja.example.com", "second", "Umoja.example.com.", "host names")]
    public async Task Upgrade_stops_when_two_workspaces_would_share_a_key(
        string firstIdentifier, string firstHost, string secondIdentifier, string secondHost, string expected)
    {
        await using var db = CreateContext();
        await MigrateToAsync(db, Before);
        await InsertTenantAsync(db, firstIdentifier, firstHost);
        await InsertTenantAsync(db, secondIdentifier, secondHost);

        var error = await Assert.ThrowsAsync<PostgresException>(() => db.Database.MigrateAsync());

        Assert.Contains(expected, error.MessageText, StringComparison.Ordinal);
    }

    private ControlPlanePostgreSqlDBContext CreateContext()
        => new(new DbContextOptionsBuilder<ControlPlanePostgreSqlDBContext>().UseNpgsql(_connection).Options, TimeProvider.System);

    private static Task MigrateToAsync(ControlPlanePostgreSqlDBContext db, string suffix)
        => db.GetService<IMigrator>().MigrateAsync(db.Database.GetMigrations().Single(name => name.EndsWith(suffix, StringComparison.Ordinal)));

    // Keys are set with SQL, because the entities no longer let an unnormalized key through.
    private static async Task<Guid> InsertTenantAsync(ControlPlanePostgreSqlDBContext db, string identifier, string hostName)
    {
        var key = $"t{Guid.CreateVersion7():N}";
        var tenant = new Tenant
        {
            Identifier = key,
            DisplayName = "Demo pharmacy",
            HostName = key + ".invalid",
            DeploymentStampId = Tenant.PlatformTenantId,
            CreatedBy = "fixture"
        };
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlAsync($"""UPDATE "Tenants" SET "Identifier" = {identifier}, "HostName" = {hostName} WHERE "Id" = {tenant.Id}""");

        return tenant.Id;
    }

    private static async Task InsertModuleAsync(ControlPlanePostgreSqlDBContext db, Guid tenantId, string key, bool active)
    {
        var module = new TenantModule { TenantId = tenantId, ModuleKey = $"m{Guid.CreateVersion7():N}", IsActive = active, CreatedBy = "fixture" };
        db.Add(module);
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlAsync($"""UPDATE "TenantModules" SET "ModuleKey" = {key} WHERE "Id" = {module.Id}""");
    }

    private static async Task InsertFlagAsync(ControlPlanePostgreSqlDBContext db, Guid tenantId, string moduleKey)
    {
        var flag = new ModuleFeatureFlag { ScopeTenantId = tenantId, ModuleKey = $"m{Guid.CreateVersion7():N}", Key = "transfers", Name = "Transfers", CreatedBy = "fixture" };
        db.Add(flag);
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlAsync($"""UPDATE "ModuleFeatureFlags" SET "ModuleKey" = {moduleKey} WHERE "Id" = {flag.Id}""");
    }

    private static async Task<string[]> StoredAsync(ControlPlanePostgreSqlDBContext db, string sql, Guid id)
        => [.. (await db.Database.SqlQueryRaw<string>(sql, id).ToListAsync()).Order(StringComparer.Ordinal)];
}
