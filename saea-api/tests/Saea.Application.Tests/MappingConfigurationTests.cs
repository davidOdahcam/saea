using Mapster;
using Microsoft.Extensions.DependencyInjection;

namespace Saea.Application.Tests;

public class MappingConfigurationTests
{
    [Fact]
    public void Configuracao_de_mapeamentos_e_valida()
    {
        new ServiceCollection().AddApplication();

        TypeAdapterConfig.GlobalSettings.Compile();
    }
}
