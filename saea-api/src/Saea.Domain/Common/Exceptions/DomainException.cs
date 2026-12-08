namespace Saea.Domain.Common.Exceptions;

public abstract class DomainException : Exception
{
    protected DomainException(string code, string message, params object[] args) : base(message)
    {
        Code = code;
        Args = args;
    }

    public string Code { get; }
    public IReadOnlyList<object> Args { get; }
}
