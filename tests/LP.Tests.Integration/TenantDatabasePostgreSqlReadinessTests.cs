using LP.Tests.Integration.TestFixtures;

namespace LP.Tests.Integration;

public sealed class TenantDatabasePostgreSqlReadinessTests(PostgreSqlDbFixture fixture)
    : TenantDatabaseReadinessTests<PostgreSqlDbFixture>(fixture);
