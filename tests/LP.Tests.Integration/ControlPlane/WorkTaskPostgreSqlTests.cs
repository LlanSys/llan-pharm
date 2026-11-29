using LP.Tests.Integration.TestFixtures;

namespace LP.Tests.Integration.ControlPlane;

public sealed class WorkTaskPostgreSqlTests(PostgreSqlDbFixture fixture) : WorkTaskProviderTests<PostgreSqlDbFixture>(fixture);
