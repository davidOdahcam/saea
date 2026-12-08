using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;

namespace Saea.Domain.Buildings.Entities;

/// <summary>Ou a sala é reservável (reservada inteira), ou as suas mesas são, nunca os dois.</summary>
public class Room : Entity
{
    public Guid FloorId { get; private set; }
    public string ExternalId { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public bool IsReservable { get; private set; }
    public int? Capacity { get; private set; }
    public string CheckInCode { get; private set; } = CheckInCodes.New();

    private readonly List<Desk> _desks = [];
    public IReadOnlyCollection<Desk> Desks => _desks.AsReadOnly();

    private Room() { }

    internal Room(Guid floorId, string externalId, string name, bool isReservable, int? capacity)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleException(ErrorCodes.StructureInvalidData, "O nome da sala é obrigatório.");

        FloorId = floorId;
        ExternalId = ExternalIds.Normalize(externalId, ExternalIds.RoomPrefix, "sala");
        Name = name.Trim();
        IsReservable = isReservable;
        SetCapacity(capacity);
    }

    public void SetCapacity(int? capacity)
    {
        if (capacity is < 0)
            throw new BusinessRuleException(ErrorCodes.StructureInvalidData, "A capacidade da sala não pode ser negativa.");
        Capacity = capacity;
        Touch();
    }

    public Desk AddDesk(string externalId, string name, bool isReservable)
    {
        EnsureDeskCanBeReservable(isReservable);
        var desk = new Desk(Id, externalId, name, isReservable);
        _desks.Add(desk);
        return desk;
    }

    public void SetReservable(bool isReservable)
    {
        if (isReservable && _desks.Any(d => d.IsReservable))
            throw new BusinessRuleException(ErrorCodes.ReservableDeskInReservableRoom,
                "A sala tem mesas reserváveis; torne as mesas não reserváveis antes de reservar a sala inteira.");
        IsReservable = isReservable;
        Touch();
    }

    public void SetDeskReservable(Guid deskId, bool isReservable)
    {
        var desk = _desks.FirstOrDefault(d => d.Id == deskId)
            ?? throw new BusinessRuleException(ErrorCodes.StructureInvalidData, "A mesa não pertence a esta sala.");
        EnsureDeskCanBeReservable(isReservable);
        desk.SetReservable(isReservable);
    }

    private void EnsureDeskCanBeReservable(bool isReservable)
    {
        if (IsReservable && isReservable)
            throw new BusinessRuleException(ErrorCodes.ReservableDeskInReservableRoom,
                "Mesas de uma sala reservável não podem ser reserváveis: a sala é reservada inteira.");
    }
}
