using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;

namespace Saea.Domain.Buildings.Entities;

public class Floor : Entity
{
    public Guid BuildingId { get; private set; }
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public int Level { get; private set; }

    /// <summary>Nome do arquivo da planta, sem extensão (ex.: "bcp01" → /floors/bcp01.svg).</summary>
    public string? SvgKey { get; private set; }

    private readonly List<Room> _rooms = [];
    public IReadOnlyCollection<Room> Rooms => _rooms.AsReadOnly();

    private Floor() { }

    internal Floor(Guid buildingId, string code, string name, int level, string? svgKey)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new BusinessRuleException(ErrorCodes.StructureInvalidData, "O código do andar é obrigatório.");
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleException(ErrorCodes.StructureInvalidData, "O nome do andar é obrigatório.");

        BuildingId = buildingId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Level = level;
        SvgKey = string.IsNullOrWhiteSpace(svgKey) ? null : svgKey.Trim();
    }

    public Room AddRoom(string externalId, string name, bool isReservable, int? capacity = null)
    {
        var room = new Room(Id, externalId, name, isReservable, capacity);
        _rooms.Add(room);
        return room;
    }
}
