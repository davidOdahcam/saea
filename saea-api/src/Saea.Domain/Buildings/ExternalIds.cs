using Saea.Domain.Common.Exceptions;

namespace Saea.Domain.Buildings;

/// <summary>Sem o prefixo, correspondem ao atributo <c>data-identification</c> do elemento na planta SVG.</summary>
public static class ExternalIds
{
    public const string RoomPrefix = "ROOM-";
    public const string DeskPrefix = "DESK-";

    public static string Normalize(string? value, string prefix, string label)
    {
        var normalized = value?.Trim().ToUpperInvariant() ?? string.Empty;
        if (normalized.Length <= prefix.Length || !normalized.StartsWith(prefix, StringComparison.Ordinal))
            throw new BusinessRuleException(ErrorCodes.StructureInvalidData, $"O identificador externo da {label} deve começar com {prefix} seguido do código.");
        return normalized;
    }
}
