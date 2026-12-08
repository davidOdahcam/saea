namespace Saea.Domain.Common;

/// <summary>
/// As datas são gravadas em UTC, mas as regras de calendário (como o horário de funcionamento) valem
/// no fuso do negócio, independentemente do fuso do servidor.
/// </summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }

    TimeZoneInfo BusinessTimeZone { get; }

    DateTime ToBusinessTime(DateTime utc)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), BusinessTimeZone);
}
