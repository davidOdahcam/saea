using Saea.CrossCutting.Time;

namespace Saea.Infra.Settings;

public sealed class BusinessSettings
{
    public const string SectionName = "Business";

    public string TimeZoneId { get; set; } = TimeZoneResolver.BrasiliaId;
}
