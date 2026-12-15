using LP.Tests.Integration.TestFixtures;

namespace LP.Tests.Integration;

public sealed class TenantKeyCaseTests_PostgreSql(PostgreSqlDbFixture fixture) : TenantKeyCaseTests<PostgreSqlDbFixture>(fixture);
