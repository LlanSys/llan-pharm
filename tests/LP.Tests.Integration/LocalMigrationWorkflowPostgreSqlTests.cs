using LP.DatabaseTools;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Shared;
using LP.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace LP.Tests.Integration;

public sealed class LocalMigrationWorkflowPostgreSqlTests(PostgreSqlDbFixture fixture) : IClassFixture<PostgreSqlDbFixture>
{
    private static readonly string[] BusinessModules =
        [.. ModuleContext.Discover(DatabaseProviders.PostgreSql).Where(module => !module.IsPlatform).Select(module => module.Name)];

    [Fact]
    public async Task EnsureAppliesPendingModuleMigrationsAndRerunChangesNothing()
    {
        var target = CreateTarget("LocalRefreshPending");

        // Each business module stops one migration short; the platform contexts are current.
        foreach (var module in ModuleContext.Discover(target.Provider))
        {
            await using var context = target.CreateContext(module, TimeProvider.System);
            var migrations = context.Database.GetMigrations().ToArray();
            await context.GetService<IMigrator>().MigrateAsync(module.IsPlatform ? migrations[^1] : migrations[^2]);
        }

        Assert.Contains("Accounting", BusinessModules);
        Assert.Contains("Operations", BusinessModules);

        foreach (var name in BusinessModules)
        {
            Assert.Single(await PendingAsync(target, name));
        }

        Assert.True(await EnsureAsync(target));
        var applied = await AppliedAsync(target);
        Assert.All(applied, module => Assert.Equal(module.Known, module.Applied));

        Assert.True(await EnsureAsync(target));
        Assert.Equal(applied.SelectMany(module => module.Applied), (await AppliedAsync(target)).SelectMany(module => module.Applied));
    }

    [Fact]
    public async Task EnsureCreatesModulesAddedAfterTheDatabase()
    {
        var target = CreateTarget("LocalRefreshNewModule");

        foreach (var module in ModuleContext.Discover(target.Provider).Where(module => module.IsPlatform))
        {
            await using var context = target.CreateContext(module, TimeProvider.System);
            await context.Database.MigrateAsync();
        }

        Assert.True(await EnsureAsync(target));
        Assert.All(await AppliedAsync(target), module => Assert.Equal(module.Known, module.Applied));
    }

    [Fact]
    public async Task EnsureCreatesEveryContextInAMissingDatabase()
    {
        var target = CreateTarget("LocalRefreshFresh");

        Assert.True(await EnsureAsync(target));
        Assert.All(await AppliedAsync(target), module => Assert.Equal(module.Known, module.Applied));
    }

    [Fact]
    public async Task EnsureRefusesADatabaseWithoutThePlatformHistory()
    {
        var target = CreateTarget("LocalRefreshForeign");
        var module = ModuleContext.Discover(target.Provider).First(candidate => !candidate.IsPlatform);
        await using var context = target.CreateContext(module, TimeProvider.System);
        await context.Database.MigrateAsync();

        Assert.False(await EnsureAsync(target));
    }

    [Fact]
    public async Task AFailedModuleMigrationIsNotReportedAsSuccess()
    {
        var target = CreateTarget("LocalRefreshFailure");
        var modules = ModuleContext.Discover(target.Provider);

        foreach (var module in modules.Where(module => module.IsPlatform))
        {
            await using var context = target.CreateContext(module, TimeProvider.System);
            await context.Database.MigrateAsync();
        }

        // An Accounting table without its migration history makes the module's first migration collide.
        var accounting = modules.Single(module => module.Name == "Accounting");
        await using var accountingContext = target.CreateContext(accounting, TimeProvider.System);
        var table = accountingContext.Model.FindEntityType(typeof(Journal))!;
        var createConflict = $"CREATE SCHEMA \"{table.GetSchema()}\"; CREATE TABLE \"{table.GetSchema()}\".\"{table.GetTableName()}\" (\"Id\" uuid)";
        await accountingContext.Database.ExecuteSqlRawAsync(createConflict);

        await Assert.ThrowsAsync<PostgresException>(() => EnsureAsync(target));
        Assert.NotEmpty(await PendingAsync(target, "Accounting"));
    }

    private LocalDatabaseTarget CreateTarget(string database)
    {
        return new(DatabaseProviders.PostgreSql, TestDatabaseProvider.WithDatabase(fixture, database));
    }

    private static Task<bool> EnsureAsync(LocalDatabaseTarget target)
    {
        return LocalMigrationWorkflow.RunAsync(
            target, TimeProvider.System, apply: true, createMissing: true, CancellationToken.None);
    }

    private static async Task<string[]> PendingAsync(LocalDatabaseTarget target, string name)
    {
        var module = ModuleContext.Discover(target.Provider).Single(candidate => candidate.Name == name);
        await using var context = target.CreateContext(module, TimeProvider.System);
        return [.. await context.Database.GetPendingMigrationsAsync()];
    }

    private static async Task<List<(string[] Known, string[] Applied)>> AppliedAsync(LocalDatabaseTarget target)
    {
        var result = new List<(string[], string[])>();

        foreach (var module in ModuleContext.Discover(target.Provider))
        {
            await using var context = target.CreateContext(module, TimeProvider.System);
            result.Add(([.. context.Database.GetMigrations()], [.. await context.Database.GetAppliedMigrationsAsync()]));
        }

        return result;
    }
}
