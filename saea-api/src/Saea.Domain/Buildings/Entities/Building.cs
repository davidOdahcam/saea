using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;

namespace Saea.Domain.Buildings.Entities;

public class Building : Entity
{
    public const int DefaultMinAdvanceMinutes = 5;
    public const int DefaultMaxAdvanceDays = 30;
    public const int DefaultSlotMinutes = 30;

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public int MinAdvanceMinutes { get; private set; } = DefaultMinAdvanceMinutes;
    public int MaxAdvanceDays { get; private set; } = DefaultMaxAdvanceDays;
    public int SlotMinutes { get; private set; } = DefaultSlotMinutes;

    private readonly List<Floor> _floors = [];
    public IReadOnlyCollection<Floor> Floors => _floors.AsReadOnly();

    private readonly List<OperatingHours> _operatingHours = [];
    public IReadOnlyCollection<OperatingHours> OperatingHours => _operatingHours.AsReadOnly();

    private Building() { }

    public Building(string code, string name)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new BusinessRuleException(ErrorCodes.StructureInvalidData, "O código do edifício é obrigatório.");
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleException(ErrorCodes.StructureInvalidData, "O nome do edifício é obrigatório.");

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
    }

    public void UpdatePolicy(int minAdvanceMinutes, int maxAdvanceDays, int slotMinutes)
    {
        if (minAdvanceMinutes < 0)
            throw new BusinessRuleException(ErrorCodes.StructureInvalidData, "A antecedência mínima não pode ser negativa.");
        if (maxAdvanceDays <= 0)
            throw new BusinessRuleException(ErrorCodes.StructureInvalidData, "A antecedência máxima deve ser de pelo menos um dia.");
        if (slotMinutes is <= 0 or > 240 || 1440 % slotMinutes != 0)
            throw new BusinessRuleException(ErrorCodes.StructureInvalidData, "O slot deve dividir o dia em partes iguais e ter no máximo 240 minutos.");

        MinAdvanceMinutes = minAdvanceMinutes;
        MaxAdvanceDays = maxAdvanceDays;
        SlotMinutes = slotMinutes;
        Touch();
    }

    public Floor AddFloor(string code, string name, int level, string? svgKey = null)
    {
        var normalized = code?.Trim().ToUpperInvariant();
        if (_floors.Any(f => f.Code == normalized))
            throw new BusinessRuleException(ErrorCodes.StructureInvalidData, $"O edifício já tem um andar com o código {normalized}.");

        var floor = new Floor(Id, code!, name, level, svgKey);
        _floors.Add(floor);
        return floor;
    }

    public OperatingHours SetOperatingHours(DayOfWeek day, TimeOnly opensAt, TimeOnly closesAt)
    {
        var existing = _operatingHours.FirstOrDefault(o => o.DayOfWeek == day);
        if (existing is not null)
        {
            existing.Update(opensAt, closesAt);
            return existing;
        }

        var hours = new OperatingHours(Id, day, opensAt, closesAt);
        _operatingHours.Add(hours);
        return hours;
    }

    public OperatingHours? HoursOn(DayOfWeek day)
        => _operatingHours.FirstOrDefault(o => o.DayOfWeek == day && !o.IsClosed);

    /// <summary>As regras de calendário usam o fuso do negócio, nunca o do servidor.</summary>
    public void EnsureAcceptsReservation(TimeRange period, DateTime utcNow, TimeZoneInfo businessTimeZone)
    {
        var start = TimeZoneInfo.ConvertTimeFromUtc(period.Start, businessTimeZone);
        var end = TimeZoneInfo.ConvertTimeFromUtc(period.End, businessTimeZone);

        if (!IsAlignedToSlot(start) || !IsAlignedToSlot(end))
            throw new BusinessRuleException(ErrorCodes.ReservationSlot,
                $"Os horários de início e de término devem ser múltiplos de {SlotMinutes} minutos.", SlotMinutes);

        if (period.Start < utcNow.AddMinutes(MinAdvanceMinutes))
            throw new BusinessRuleException(ErrorCodes.ReservationAdvance,
                $"A reserva deve começar pelo menos {MinAdvanceMinutes} minutos depois de agora.", MinAdvanceMinutes);
        if (period.Start > utcNow.AddDays(MaxAdvanceDays))
            throw new BusinessRuleException(ErrorCodes.ReservationAdvance,
                $"A reserva deve começar em no máximo {MaxAdvanceDays} dias.", MaxAdvanceDays);

        var hours = HoursOn(start.DayOfWeek)
            ?? throw new BusinessRuleException(ErrorCodes.ReservationOutsideHours, "O edifício não funciona neste dia.");
        if (end.Date != start.Date || TimeOnly.FromDateTime(start) < hours.OpensAt || TimeOnly.FromDateTime(end) > hours.ClosesAt)
            throw new BusinessRuleException(ErrorCodes.ReservationOutsideHours,
                $"A reserva deve ficar dentro do horário de funcionamento do dia, das {hours.OpensAt:HH:mm} às {hours.ClosesAt:HH:mm}.",
                hours.OpensAt.ToString("HH:mm"), hours.ClosesAt.ToString("HH:mm"));
    }

    private bool IsAlignedToSlot(DateTime local)
        => local.Second == 0 && local.Millisecond == 0 && (local.Hour * 60 + local.Minute) % SlotMinutes == 0;
}
