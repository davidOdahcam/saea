using Saea.Domain.Common.Exceptions;

namespace Saea.Domain.Common;

/// <summary>
/// Semiaberto, [<see cref="Start"/>, <see cref="End"/>): um período que termina às 10:00 não se
/// sobrepõe a outro que começa às 10:00.
/// </summary>
public sealed record TimeRange
{
    public DateTime Start { get; private set; }
    public DateTime End { get; private set; }

    private TimeRange() { }

    public TimeRange(DateTime start, DateTime end)
    {
        if (start.Kind != DateTimeKind.Utc || end.Kind != DateTimeKind.Utc)
            throw new BusinessRuleException(ErrorCodes.InvalidPeriod, "As datas do período devem estar em UTC.");
        if (end <= start)
            throw new BusinessRuleException(ErrorCodes.InvalidPeriod, "O término deve ser posterior ao início.");

        Start = start;
        End = end;
    }

    public static TimeRange FromDuration(DateTime start, int minutes) => new(start, start.AddMinutes(minutes));

    public TimeSpan Duration => End - Start;

    public bool Overlaps(TimeRange other) => Start < other.End && other.Start < End;

    public bool Contains(DateTime instant) => Start <= instant && instant < End;
}
