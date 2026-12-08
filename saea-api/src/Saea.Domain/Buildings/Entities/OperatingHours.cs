using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;

namespace Saea.Domain.Buildings.Entities;

/// <summary>Horários no fuso do negócio. Um dia sem registro, ou marcado como fechado, não aceita reservas.</summary>
public class OperatingHours : Entity
{
    public Guid BuildingId { get; private set; }
    public DayOfWeek DayOfWeek { get; private set; }
    public TimeOnly OpensAt { get; private set; }
    public TimeOnly ClosesAt { get; private set; }
    public bool IsClosed { get; private set; }

    private OperatingHours() { }

    internal OperatingHours(Guid buildingId, DayOfWeek dayOfWeek, TimeOnly opensAt, TimeOnly closesAt)
    {
        BuildingId = buildingId;
        DayOfWeek = dayOfWeek;
        SetHours(opensAt, closesAt);
    }

    public void Update(TimeOnly opensAt, TimeOnly closesAt)
    {
        SetHours(opensAt, closesAt);
        IsClosed = false;
        Touch();
    }

    public void MarkClosed()
    {
        IsClosed = true;
        Touch();
    }

    private void SetHours(TimeOnly opensAt, TimeOnly closesAt)
    {
        if (closesAt <= opensAt)
            throw new BusinessRuleException(ErrorCodes.StructureInvalidData, "O horário de fechamento deve ser posterior ao de abertura.");
        OpensAt = opensAt;
        ClosesAt = closesAt;
    }
}
