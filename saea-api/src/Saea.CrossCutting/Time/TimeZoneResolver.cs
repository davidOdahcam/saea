namespace Saea.CrossCutting.Time;

/// <summary>
/// Se o sistema não tiver a base de fusos (como algumas imagens mínimas de contêiner), o horário de
/// Brasília é criado com o deslocamento fixo de −3 h, válido porque o Brasil não adota horário de
/// verão desde 2019.
/// </summary>
public static class TimeZoneResolver
{
    public const string BrasiliaId = "America/Sao_Paulo";

    public static TimeZoneInfo Resolve(string id)
    {
        if (TryFind(id, out var zone))
            return zone;

        if (TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out var windowsId) && TryFind(windowsId, out zone))
            return zone;

        if (id == BrasiliaId)
            return TimeZoneInfo.CreateCustomTimeZone(BrasiliaId, TimeSpan.FromHours(-3), "Horário de Brasília", "BRT");

        throw new TimeZoneNotFoundException($"Fuso horário '{id}' não encontrado no sistema.");
    }

    private static bool TryFind(string id, out TimeZoneInfo zone)
    {
        try
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById(id);
            return true;
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            zone = TimeZoneInfo.Utc;
            return false;
        }
    }
}
