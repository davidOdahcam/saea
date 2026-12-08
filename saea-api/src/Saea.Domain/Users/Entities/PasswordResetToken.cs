using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Saea.Domain.Common;

namespace Saea.Domain.Users.Entities;

/// <summary>
/// Vale por <see cref="Lifetime"/> e uma vez só. O token sai apenas no e-mail; o banco guarda o
/// hash SHA-256 dele, para que uma cópia do banco não dê acesso às contas.
/// </summary>
public class PasswordResetToken : Entity
{
    public const int HashLength = 64;

    /// <summary>O token emitido tem 43 caracteres.</summary>
    public const int MaxTokenLength = 100;

    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = default!;
    public DateTime ExpiresAt { get; private set; }
    public DateTime? UsedAt { get; private set; }

    private PasswordResetToken() { }

    public static PasswordResetToken Issue(Guid userId, DateTime utcNow, out string token)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("O usuário do link é obrigatório.", nameof(userId));

        token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        return new PasswordResetToken
        {
            UserId = userId,
            TokenHash = HashOf(token),
            CreatedAt = utcNow,
            ExpiresAt = utcNow + Lifetime
        };
    }

    public static string HashOf(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public bool IsValidAt(DateTime utcNow) => UsedAt is null && utcNow < ExpiresAt;

    public void Use(DateTime utcNow)
    {
        if (!IsValidAt(utcNow))
            throw new InvalidOperationException("O link de recuperação já foi usado ou expirou.");
        UsedAt = utcNow;
        Touch();
    }

    public void Revoke(DateTime utcNow)
    {
        if (!IsValidAt(utcNow))
            return;
        ExpiresAt = utcNow;
        Touch();
    }
}
