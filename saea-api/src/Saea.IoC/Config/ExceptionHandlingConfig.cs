using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Saea.Domain.Common.Exceptions;
using Saea.IoC.Middleware;

namespace Saea.IoC.Config;

public static class ExceptionHandlingConfig
{
    /// <summary>Deve ser o primeiro middleware, para capturar erros de todo o pipeline.</summary>
    public static IApplicationBuilder UseExceptionHandlingConfig(this IApplicationBuilder app)
        => app.UseMiddleware<ExceptionHandlingMiddleware>();

    /// <summary>
    /// Corpo ilegível (JSON malformado, enum ou data inválidos) responde no mesmo formato dos demais
    /// erros, em vez do formato padrão do ASP.NET.
    /// </summary>
    public static IMvcBuilder AddInvalidModelStateConfig(this IMvcBuilder builder)
        => builder.ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .Select(entry => entry.Key.StartsWith('$') ? entry.Key.TrimStart('$', '.') : string.Empty)
                .Select(field => string.IsNullOrEmpty(field) ? "_" : field)
                .Distinct()
                .ToDictionary(field => field, _ => new[] { "Valor inválido." });

            var traceId = Activity.Current?.TraceId.ToHexString() ?? context.HttpContext.TraceIdentifier;
            var body = new ErrorResponse(ExceptionHandlingMiddleware.TitleFor(StatusCodes.Status400BadRequest), StatusCodes.Status400BadRequest,
                "Os dados enviados são inválidos. Verifique os campos e tente novamente.", ErrorCodes.ValidationError, [], errors, traceId);
            return new BadRequestObjectResult(body) { ContentTypes = { "application/problem+json" } };
        });
}
