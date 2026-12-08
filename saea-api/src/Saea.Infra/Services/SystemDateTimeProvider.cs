using Microsoft.Extensions.Options;
using Saea.CrossCutting.Time;
using Saea.Domain.Common;
using Saea.Infra.Settings;

namespace Saea.Infra.Services;

public sealed class SystemDateTimeProvider(TimeProvider timeProvider, IOptions<BusinessSettings> settings) : IDateTimeProvider
{
    public DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public TimeZoneInfo BusinessTimeZone { get; } = TimeZoneResolver.Resolve(settings.Value.TimeZoneId);
}
