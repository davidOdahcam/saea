using Saea.Domain.Common;

namespace Saea.Domain.Reservations;

public sealed record AttendancePolicy(
    TimeSpan CheckInOpensBefore,
    TimeSpan CheckInClosesAfter,
    int NoShowLimit,
    TimeSpan NoShowWindow,
    TimeSpan Suspension)
{
    public TimeRange CheckInWindow(TimeRange period)
    {
        var closes = period.Start + CheckInClosesAfter;
        return new TimeRange(period.Start - CheckInOpensBefore, closes < period.End ? closes : period.End);
    }
}
