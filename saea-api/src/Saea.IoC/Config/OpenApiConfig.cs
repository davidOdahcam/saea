using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Saea.IoC.OpenApi;
using Scalar.AspNetCore;

namespace Saea.IoC.Config;

public static class OpenApiConfig
{
    public static IServiceCollection AddOpenApiConfig(this IServiceCollection services)
        => services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info.Title = "SAEA API";
                document.Info.Version = "v1";
                document.Info.Description = "API do Sistema de Alocação de Espaço Acadêmico: reservas de salas e mesas.";
                return Task.CompletedTask;
            });
            options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
        });

    public static WebApplication UseOpenApiConfig(this WebApplication app)
    {
        app.MapOpenApi();
        app.MapScalarApiReference(options => options.WithTitle("SAEA API"));
        return app;
    }
}
