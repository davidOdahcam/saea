namespace Saea.Domain.Common.Exceptions;

public sealed class ConflictException(string code, string message, params object[] args)
    : DomainException(code, message, args);
