using LP.Tests.Integration.TestFixtures;
namespace LP.Tests.Integration;

public sealed class FreshStarterPostgreSqlMigrationTests(PostgreSqlDbFixture fixture) : FreshStarterMigrationTests<PostgreSqlDbFixture>(fixture);
