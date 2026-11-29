using LP.Tests.Integration.TestFixtures;
namespace LP.Tests.Integration.Features.IAM;
public sealed class TenantAccountAdmissionPostgreSqlTests(PostgreSqlDbFixture fixture) : TenantAccountAdmissionProviderTests<PostgreSqlDbFixture>(fixture);
