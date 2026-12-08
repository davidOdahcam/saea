using System.Diagnostics;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Saea.Domain.Common.Exceptions;

namespace Saea.IoC.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (ValidationException ex)
        {
            var errors = ex.Errors
                .GroupBy(e => string.IsNullOrWhiteSpace(e.PropertyName) ? "_" : JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName))
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
            var detail = ex.Errors.FirstOrDefault()?.ErrorMessage ?? "Os dados enviados são inválidos.";
            await WriteAsync(context, StatusCodes.Status400BadRequest, detail, ErrorCodes.ValidationError, [], errors);
        }
        catch (DomainException ex)
        {
            var status = StatusFor(ex);
            logger.LogInformation("Requisição recusada ({Status}, {Code}): {Detail}", status, ex.Code, ex.Message);
            await WriteAsync(context, status, ex.Message, ex.Code, ex.Args);
        }
        catch (Exception ex) when (!context.RequestAborted.IsCancellationRequested)
        {
            logger.LogError(ex, "Erro não tratado ao processar {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteAsync(context, StatusCodes.Status500InternalServerError,
                "Ocorreu um erro inesperado. Tente novamente em instantes.", ErrorCodes.Unknown, []);
        }
    }

    private static int StatusFor(DomainException ex) => ex switch
    {
        NotFoundException => StatusCodes.Status404NotFound,
        ConflictException => StatusCodes.Status409Conflict,
        ForbiddenException => StatusCodes.Status403Forbidden,
        UnauthorizedException => StatusCodes.Status401Unauthorized,
        BusinessRuleException => StatusCodes.Status422UnprocessableEntity,
        _ => StatusCodes.Status400BadRequest
    };

    internal static string TitleFor(int status) => status switch
    {
        StatusCodes.Status400BadRequest => "Requisição inválida",
        StatusCodes.Status401Unauthorized => "Não autenticado",
        StatusCodes.Status403Forbidden => "Acesso negado",
        StatusCodes.Status404NotFound => "Não encontrado",
        StatusCodes.Status409Conflict => "Conflito",
        StatusCodes.Status422UnprocessableEntity => "Regra de negócio violada",
        _ => "Erro interno"
    };

    internal static Task WriteAsync(
        HttpContext context,
        int status,
        string detail,
        string code,
        IReadOnlyList<object> args,
        IReadOnlyDictionary<string, string[]>? errors = null)
    {
        if (context.Response.HasStarted)
            return Task.CompletedTask;

        context.Response.Clear();
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";

        var traceId = Activity.Current?.TraceId.ToHexString() ?? context.TraceIdentifier;
        var body = new ErrorResponse(TitleFor(status), status, detail, code, args, errors, traceId);
        return context.Response.WriteAsync(JsonSerializer.Serialize(body, JsonOptions));
    }
}
