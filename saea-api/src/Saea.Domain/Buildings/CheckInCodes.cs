namespace Saea.Domain.Buildings;

/// <summary>
/// Valor aleatório, e não derivado do identificador do recurso, para que o código impresso no QR
/// Code não seja adivinhável.
/// </summary>
public static class CheckInCodes
{
    public const int Length = 32;

    public static string New() => Guid.NewGuid().ToString("N");
}
