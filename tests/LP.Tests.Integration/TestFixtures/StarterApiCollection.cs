using Xunit;
namespace LP.Tests.Integration.TestFixtures;

[CollectionDefinition("Starter API")]
public sealed class StarterApiCollection : ICollectionFixture<LlanPharmWebApplicationFactory>;
