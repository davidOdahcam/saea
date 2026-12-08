using Microsoft.Extensions.DependencyInjection;
using Saea.Application;

namespace Saea.IoC.Config;

public static class ApplicationConfig
{
    public static IServiceCollection AddApplicationConfig(this IServiceCollection services)
        => services.AddApplication();
}
