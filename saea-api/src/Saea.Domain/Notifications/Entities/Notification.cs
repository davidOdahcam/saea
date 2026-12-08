using Saea.Domain.Common;
using Saea.Domain.Enums;

namespace Saea.Domain.Notifications.Entities;

/// <summary>
/// Caixa de saída: o e-mail é gravado junto com o fato que o motiva, já pronto, e enviado depois
/// por uma rotina que tenta de novo em caso de falha.
/// </summary>
public class Notification : Entity
{
    public const int MaxEmailLength = 180;
    public const int MaxNameLength = 120;
    public const int MaxSubjectLength = 200;
    public const int MaxBodyLength = 4000;
    public const int MaxHtmlBodyLength = 30_000;
    public const int MaxErrorLength = 1000;
    public const string RedactedBody = "[Texto removido depois do envio, porque continha um link de recuperação de senha.]";

    public NotificationType Type { get; private set; }
    public Guid UserId { get; private set; }
    public Guid? ReservationId { get; private set; }

    /// <summary>E-mail e nome do destinatário no momento do registro.</summary>
    public string RecipientEmail { get; private set; } = default!;
    public string RecipientName { get; private set; } = default!;

    public string Subject { get; private set; } = default!;
    public string Body { get; private set; } = default!;

    /// <summary>Null nos avisos registrados antes do modelo HTML, que saem só em texto.</summary>
    public string? HtmlBody { get; private set; }

    public DateTime ExpiresAt { get; private set; }
    public DateTime NextAttemptAt { get; private set; }
    public int Attempts { get; private set; }
    public DateTime? SentAt { get; private set; }
    public string? LastError { get; private set; }

    private Notification() { }

    private Notification(NotificationType type, Guid userId, Guid? reservationId, string recipientEmail, string recipientName,
        string subject, string body, string? htmlBody, DateTime utcNow, DateTime expiresAt)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("O destinatário do aviso é obrigatório.", nameof(userId));
        if (type == NotificationType.PasswordReset)
        {
            if (reservationId is not null)
                throw new ArgumentException("O e-mail de recuperação de senha não trata de uma reserva.", nameof(reservationId));
        }
        else if (reservationId is null || reservationId == Guid.Empty)
            throw new ArgumentException("A reserva do aviso é obrigatória.", nameof(reservationId));

        Type = type;
        UserId = userId;
        ReservationId = reservationId;
        RecipientEmail = Require(recipientEmail, MaxEmailLength, nameof(recipientEmail));
        RecipientName = Require(recipientName, MaxNameLength, nameof(recipientName));
        Subject = Require(subject, MaxSubjectLength, nameof(subject));
        Body = Require(body, MaxBodyLength, nameof(body));
        HtmlBody = htmlBody is null ? null : Require(htmlBody, MaxHtmlBodyLength, nameof(htmlBody));
        ExpiresAt = expiresAt;
        NextAttemptAt = utcNow;
    }

    public static Notification ForReservation(NotificationType type, Guid userId, Guid reservationId, string recipientEmail,
        string recipientName, string subject, string body, string? htmlBody, DateTime utcNow, DateTime expiresAt)
        => new(type, userId, reservationId, recipientEmail, recipientName, subject, body, htmlBody, utcNow, expiresAt);

    public static Notification ForPasswordReset(Guid userId, string recipientEmail, string recipientName, string subject, string body,
        string? htmlBody, DateTime utcNow, DateTime expiresAt)
        => new(NotificationType.PasswordReset, userId, null, recipientEmail, recipientName, subject, body, htmlBody, utcNow, expiresAt);

    public bool IsDueAt(DateTime utcNow, int maxAttempts)
        => SentAt is null && Attempts < maxAttempts && NextAttemptAt <= utcNow && utcNow < ExpiresAt;

    /// <summary>O texto do e-mail de recuperação de senha é apagado na hora, para que o link não fique guardado no banco.</summary>
    public void MarkSent(DateTime utcNow)
    {
        Attempts++;
        SentAt = utcNow;
        LastError = null;
        if (Type == NotificationType.PasswordReset)
        {
            Body = RedactedBody;
            HtmlBody = null;
        }
        Touch();
    }

    public void MarkFailed(string error, DateTime nextAttemptAt)
    {
        Attempts++;
        var reason = string.IsNullOrWhiteSpace(error) ? "Falha sem descrição." : error.Trim();
        LastError = reason.Length > MaxErrorLength ? reason[..MaxErrorLength] : reason;
        NextAttemptAt = nextAttemptAt;
        Touch();
    }

    private static string Require(string value, int maxLength, string name)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            throw new ArgumentException("O campo é obrigatório.", name);
        if (trimmed.Length > maxLength)
            throw new ArgumentException($"O campo deve ter no máximo {maxLength} caracteres.", name);
        return trimmed;
    }
}
