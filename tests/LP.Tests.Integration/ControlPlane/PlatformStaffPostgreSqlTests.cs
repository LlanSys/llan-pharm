using LP.Tests.Integration.TestFixtures;

namespace LP.Tests.Integration.ControlPlane;

public sealed class PlatformStaffPostgreSqlTests(PostgreSqlDbFixture fixture) : PlatformStaffMigrationTests<PostgreSqlDbFixture>(fixture);
