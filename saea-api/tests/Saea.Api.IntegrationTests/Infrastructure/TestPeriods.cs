using Saea.CrossCutting.Time;
using Saea.Domain.Common;

namespace Saea.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Calculados a partir do relógio real, já que a API usa a hora atual, para as estruturas de teste
/// (segunda a sábado, 8h às 20h, slot de 30 minutos).
/// </summary>
public static class TestPeriods
{
    private static readonly TimeZoneInfo Brasilia = TimeZoneResolver.Resolve(TimeZoneResolver.BrasiliaId);

    /// <summary>
    /// Instante UTC às <paramref name="hour"/>:<paramref name="minute"/> (Brasília) do primeiro dia
    /// útil a pelo menos <paramref name="daysAhead"/> dias de hoje: longe o bastante da
    /// antecedência mínima e do prazo de cancelamento, e dentro da antecedência máxima.
    /// </summary>
    public static DateTime Weekday(int hour, int minute = 0, int daysAhead = 2)
    {
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Brasilia)).AddDays(daysAhead);
        while (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            day = day.AddDays(1);

        return TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(new TimeOnly(hour, minute)), Brasilia);
    }

    public static TimeRange WeekdayRange(int hour, int minute = 0, int durationMinutes = 60, int daysAhead = 2)
        => TimeRange.FromDuration(Weekday(hour, minute, daysAhead), durationMinutes);
}
