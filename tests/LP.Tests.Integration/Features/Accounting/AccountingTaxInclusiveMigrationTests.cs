using LP.Persistence.Features.Accounting.DataContext;
using LP.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace LP.Tests.Integration.Features.Accounting;

/// <summary>Ledger lines posted before tax-inclusive prices keep their content, although the database refuses to update them.</summary>
public sealed class AccountingTaxInclusiveMigrationTests(PostgreSqlDbFixture fixture) : IClassFixture<PostgreSqlDbFixture>
{
    private const string Before = "_AccountingFixedAssets";
    private readonly string _connection = new NpgsqlConnectionStringBuilder(fixture.GetConnectionString())
    {
        Database = $"tax_basis_{Guid.CreateVersion7():N}"
    }.ConnectionString;

    [Fact]
    public async Task UpgradeKeepsPostedLinesAndDowngradeRefusesToLoseTheBasis()
    {
        await using var db = CreateContext();
        await MigrateToAsync(db, Before);
        await ExecuteAsync(PostedJournal("60.34", "9.65", ""));

        await db.Database.MigrateAsync();

        Assert.Equal("60.34|9.65|false", await ScalarAsync("""
            SELECT "TaxableAmount" || '|' || "TaxAmount" || '|' || "TaxInclusive" FROM accounting."JournalLine" WHERE "TaxCodeId" IS NOT NULL
            """));
        var change = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync("""UPDATE accounting."JournalLine" SET "TaxInclusive" = true"""));
        Assert.Contains("cannot change", change.MessageText, StringComparison.Ordinal);

        // Nothing uses the new basis yet, so going back and forth is safe.
        await MigrateToAsync(db, Before);
        await db.Database.MigrateAsync();

        await ExecuteAsync(PostedJournal("60.34", "9.66", "true"));
        var refused = await Assert.ThrowsAsync<PostgresException>(() => MigrateToAsync(db, Before));
        Assert.Contains("Tax-inclusive journal lines require this schema", refused.MessageText, StringComparison.Ordinal);
    }

    private AccountingPostgreSqlDBContext CreateContext()
    {
        return new AccountingPostgreSqlDBContext(new DbContextOptionsBuilder<AccountingPostgreSqlDBContext>().UseNpgsql(_connection).Options,
            TimeProvider.System, null!, null!);
    }

    private static Task MigrateToAsync(AccountingPostgreSqlDBContext db, string suffix)
    {
        return db.GetService<IMigrator>().MigrateAsync(db.Database.GetMigrations().Single(name => name.EndsWith(suffix, StringComparison.Ordinal)));
    }

    /// <summary>One posted journal without its book, period and accounts: replica mode skips foreign keys for this insert only.</summary>
    private static string PostedJournal(string net, string tax, string taxInclusive)
    {
        var column = taxInclusive.Length == 0 ? "" : ", \"TaxInclusive\"";
        var value = taxInclusive.Length == 0 ? "" : ", " + taxInclusive;
        var untaxed = taxInclusive.Length == 0 ? "" : ", false";

        return $"""
            BEGIN;
            SET LOCAL session_replication_role = replica;
            WITH journal AS (
                INSERT INTO accounting."Journal" ("Id", "BookId", "SourceKind", "SourceKey", "TransactionDate", "IsAdjustment", "IsLate", "Status",
                    "Narration", "TenantId", "CreatedAt", "CreatedBy", "Number", "PeriodId", "PostingDate", "PostedAt", "PostedBy")
                VALUES (gen_random_uuid(), gen_random_uuid(), 'Sale', gen_random_uuid()::text, DATE '2026-12-01', false, false, 'Posted',
                    'Synthetic sale', gen_random_uuid(), now(), 'fixture', 1, gen_random_uuid(), DATE '2026-12-01', now(), 'fixture')
                RETURNING "Id", "TenantId")
            INSERT INTO accounting."JournalLine" ("Id", "JournalId", "TenantId", "LineNumber", "AccountId", "Debit", "Credit", "CreatedAt", "CreatedBy",
                "TaxCodeId", "TaxCode", "TaxDirection", "TaxRatePercent", "TaxRounding", "TaxableAmount", "TaxAmount", "TaxRecoverable"{column})
            SELECT gen_random_uuid(), "Id", "TenantId", 1, gen_random_uuid(), 0, {net}, now(), 'fixture',
                gen_random_uuid(), 'VAT16', 'Output', 16, 'HalfUp', {net}, {tax}, false{value} FROM journal
            UNION ALL
            SELECT gen_random_uuid(), "Id", "TenantId", 2, gen_random_uuid(), {net}, 0, now(), 'fixture',
                NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL{untaxed} FROM journal;
            COMMIT;
            """;
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var source = NpgsqlDataSource.Create(_connection);
        await using var command = source.CreateCommand(sql);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<string?> ScalarAsync(string sql)
    {
        await using var source = NpgsqlDataSource.Create(_connection);
        await using var command = source.CreateCommand(sql);
        return (string?)await command.ExecuteScalarAsync();
    }
}
