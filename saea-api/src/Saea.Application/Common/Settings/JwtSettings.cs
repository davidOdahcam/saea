namespace Saea.Application.Common.Settings;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    /// <summary>O HS256 exige uma chave de pelo menos 256 bits.</summary>
    public const int MinimumSecretBytes = 32;

    public string Issuer { get; set; } = "SAEA";
    public string Audience { get; set; } = "SAEA";

    /// <summary>Vem de user-secrets ou da variável Jwt__Secret, nunca do repositório.</summary>
    public string Secret { get; set; } = string.Empty;

    public int ExpirationMinutes { get; set; } = 480;
}
