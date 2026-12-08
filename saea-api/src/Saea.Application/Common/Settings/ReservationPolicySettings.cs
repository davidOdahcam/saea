using Saea.Domain.Reservations;

namespace Saea.Application.Common.Settings;

/// <summary>A antecedência e o slot são definidos por edifício; aqui fica o que é comum a todos.</summary>
public sealed class ReservationPolicySettings
{
    public const string SectionName = "Reservations";

    public int MinDurationMinutes { get; set; } = 30;
    public int MaxDurationMinutes { get; set; } = 120;
    public int MaxActivePerUser { get; set; } = 2;
    public int CancellationCutoffMinutes { get; set; } = 120;
    public int CheckInOpensBeforeMinutes { get; set; } = 15;
    public int CheckInClosesAfterMinutes { get; set; } = 15;
    public int NoShowLimit { get; set; } = 3;
    public int NoShowWindowDays { get; set; } = 30;
    public int SuspensionDays { get; set; } = 7;

    public TimeSpan CancellationCutoff => TimeSpan.FromMinutes(CancellationCutoffMinutes);

    public AttendancePolicy Attendance => new(
        TimeSpan.FromMinutes(CheckInOpensBeforeMinutes),
        TimeSpan.FromMinutes(CheckInClosesAfterMinutes),
        NoShowLimit,
        TimeSpan.FromDays(NoShowWindowDays),
        TimeSpan.FromDays(SuspensionDays));
}
