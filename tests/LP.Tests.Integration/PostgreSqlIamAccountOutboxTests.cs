using LP.Tests.Integration.TestFixtures;

namespace LP.Tests.Integration;

public sealed class PostgreSqlIamAccountOutboxTests(PostgreSqlDbFixture fixture)
    : IamAccountOutboxProviderTests<PostgreSqlDbFixture>(fixture);
