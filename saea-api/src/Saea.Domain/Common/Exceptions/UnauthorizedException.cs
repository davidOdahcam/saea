namespace Saea.Domain.Common.Exceptions;

public sealed class UnauthorizedException(string code, string message, params object[] args)
    : DomainException(code, message, args);
