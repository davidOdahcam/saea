using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Saea.Infra.Persistence;

namespace Saea.IoC.Config;

public static class HealthCheckConfig
{
    public const string Path = "/health";

    public static IServiceCollection AddHealthCheckConfig(this IServiceCollection services)
    {
        services.AddHealthChecks().AddDbContextCheck<SaeaDbContext>("database");
        return services;
    }

    public static WebApplication UseHealthCheckConfig(this WebApplication app)
    {
        app.MapHealthChecks(Path);
        return app;
    }
}
