namespace Saea.Api.IntegrationTests.Infrastructure;

[CollectionDefinition(nameof(ApiCollection))]
public sealed class ApiCollection : ICollectionFixture<SaeaApiFactory>;
