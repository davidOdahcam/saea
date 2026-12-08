namespace Saea.IoC.Middleware;

/// <summary>Formato do RFC 7807, com extensões.</summary>
public sealed record ErrorResponse(
    string Title,
    int Status,
    string Detail,
    string Code,
    IReadOnlyList<object> Args,
    IReadOnlyDictionary<string, string[]>? Errors,
    string TraceId);
