using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;

namespace Saea.Domain.Buildings.Entities;

public class Desk : Entity
{
    public Guid RoomId { get; private set; }
    public string ExternalId { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public bool IsReservable { get; private set; }
    public string CheckInCode { get; private set; } = CheckInCodes.New();

    private Desk() { }

    internal Desk(Guid roomId, string externalId, string name, bool isReservable)
    {
        RoomId = roomId;
        ExternalId = ExternalIds.Normalize(externalId, ExternalIds.DeskPrefix, "mesa");
        Name = string.IsNullOrWhiteSpace(name) ? ExternalId : name.Trim();
        IsReservable = isReservable;
    }

    /// <summary>Alterado pela sala, que garante a regra da unidade reservável.</summary>
    internal void SetReservable(bool isReservable)
    {
        IsReservable = isReservable;
        Touch();
    }
}
