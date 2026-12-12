using LP.Tests.Integration.TestFixtures;

namespace LP.Tests.Integration.ControlPlane;

public sealed class CustomerNumberPostgreSqlTests(PostgreSqlDbFixture fixture) : CustomerNumberTests<PostgreSqlDbFixture>(fixture);
