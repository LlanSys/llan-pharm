using LP.Tests.Integration.TestFixtures;
namespace LP.Tests.Integration.ApiTests;

public sealed class PostgreSqlOrganizationSettingTests(PostgreSqlDbFixture fixture) : OrganizationSettingProviderTests<PostgreSqlDbFixture>(fixture);
