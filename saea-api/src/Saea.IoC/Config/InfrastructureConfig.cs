using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Saea.Infra;

namespace Saea.IoC.Config;

public static class InfrastructureConfig
{
    public static IServiceCollection AddInfrastructureConfig(this IServiceCollection services, IConfiguration configuration)
        => services.AddInfrastructure(configuration);
}
