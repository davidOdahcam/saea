namespace Saea.Domain.Enums;

/// <summary>O efeito é hierárquico: o edifício atinge tudo o que há nele; a sala, ela e suas mesas.</summary>
public enum BlockTargetType
{
    Building = 1,
    Room = 2,
    Desk = 3
}
