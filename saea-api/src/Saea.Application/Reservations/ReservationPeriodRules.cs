using Microsoft.Extensions.Options;
using Saea.Application.Common.Settings;
using Saea.Domain.Buildings.Entities;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;

namespace Saea.Application.Reservations;

/// <summary>Comum à consulta de disponibilidade e à criação de reserva, para que as duas recusem os mesmos períodos.</summary>
public sealed class ReservationPeriodRules(IOptions<ReservationPolicySettings> settings, IDateTimeProvider clock)
{
    public TimeRange Validate(Building building, DateTime start, int durationMinutes)
    {
        var policy = settings.Value;
        if (durationMinutes < policy.MinDurationMinutes || durationMinutes > policy.MaxDurationMinutes)
            throw new BusinessRuleException(ErrorCodes.ReservationInvalidDuration,
                $"A duração deve ser de {policy.MinDurationMinutes} a {policy.MaxDurationMinutes} minutos.",
                policy.MinDurationMinutes, policy.MaxDurationMinutes);

        var period = TimeRange.FromDuration(start, durationMinutes);
        building.EnsureAcceptsReservation(period, clock.UtcNow, clock.BusinessTimeZone);
        return period;
    }
}
