namespace Saea.Domain.Reservations;

public sealed record AttendanceStanding(int RecentNoShows, DateTime? SuspendedUntil)
{
    public bool IsSuspendedAt(DateTime utcNow) => SuspendedUntil > utcNow;

    public static AttendanceStanding Evaluate(IEnumerable<DateTime> noShowsAt, DateTime utcNow, AttendancePolicy policy)
    {
        var recent = noShowsAt.Where(at => at <= utcNow && at > utcNow - policy.NoShowWindow).Order().ToList();
        var until = recent.Count >= policy.NoShowLimit ? recent[^1] + policy.Suspension : (DateTime?)null;
        return new AttendanceStanding(recent.Count, until > utcNow ? until : null);
    }
}
