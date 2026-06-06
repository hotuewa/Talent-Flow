namespace TalentFlow.IntegrationTests.Common;

/// <summary>Jedna instancja kontenera SQL współdzielona przez wszystkie testy w kolekcji „Integration”.</summary>
[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<TalentFlowApiFactory>
{
}
