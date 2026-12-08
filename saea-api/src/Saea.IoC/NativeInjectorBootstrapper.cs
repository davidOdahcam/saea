using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Saea.IoC.Config;

namespace Saea.IoC;

/// <summary>Todo novo serviço, repositório ou configuração transversal deve ser registrado a partir daqui.</summary>
public static class NativeInjectorBootstrapper
{
    public static IServiceCollection RegisterServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddApplicationConfig();
        services.AddInfrastructureConfig(configuration);
        services.AddAuthConfig();
        services.AddControllers().AddJsonConfig().AddInvalidModelStateConfig();
        services.AddOpenApiConfig();
        services.AddCorsConfig(configuration);
        services.AddHealthCheckConfig();

        return services;
    }
}
