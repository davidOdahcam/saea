using Microsoft.Extensions.Logging;
using Saea.Domain.Enums;

namespace Saea.Application.Common.Logging;

/// <summary>
/// O TraceId vem do escopo do log e é o mesmo devolvido nas respostas de erro. Nomes, e-mails e
/// motivos ficam fora dos registros.
/// </summary>
internal static partial class BusinessLog
{
    [LoggerMessage(EventId = 1001, Level = LogLevel.Information,
        Message = "Reserva {ReservationId} solicitada pelo usuário {UserId}: {ResourceType} {ResourceId}, de {Start:o} a {End:o}")]
    public static partial void ReservationRequested(this ILogger logger, Guid reservationId, Guid userId, ResourceType resourceType, Guid resourceId, DateTime start, DateTime end);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Information, Message = "Reserva {ReservationId} cancelada pelo usuário {UserId}")]
    public static partial void ReservationCancelled(this ILogger logger, Guid reservationId, Guid userId);

    [LoggerMessage(EventId = 1003, Level = LogLevel.Information, Message = "Reserva {ReservationId} passou a {Status} por decisão do gestor {ManagerId}")]
    public static partial void ReservationDecided(this ILogger logger, Guid reservationId, ReservationStatus status, Guid managerId);

    [LoggerMessage(EventId = 1004, Level = LogLevel.Information, Message = "Check-in da reserva {ReservationId} feito pelo usuário {UserId}")]
    public static partial void ReservationCheckedIn(this ILogger logger, Guid reservationId, Guid userId);

    [LoggerMessage(EventId = 1005, Level = LogLevel.Information,
        Message = "Reserva recusada ao usuário {UserId}, suspenso até {SuspendedUntil:o} por {NoShows} não comparecimentos")]
    public static partial void ReservationRefusedBySuspension(this ILogger logger, Guid userId, DateTime suspendedUntil, int noShows);

    [LoggerMessage(EventId = 2001, Level = LogLevel.Information,
        Message = "Bloqueio {BlockId} criado pelo gestor {ManagerId}: {TargetType} {TargetId}, de {Start:o} a {End:o}")]
    public static partial void BlockCreated(this ILogger logger, Guid blockId, Guid managerId, BlockTargetType targetType, Guid targetId, DateTime start, DateTime end);

    [LoggerMessage(EventId = 2002, Level = LogLevel.Information, Message = "Bloqueio {BlockId} encerrado pelo gestor {ManagerId}")]
    public static partial void BlockEnded(this ILogger logger, Guid blockId, Guid managerId);

    [LoggerMessage(EventId = 2003, Level = LogLevel.Information,
        Message = "Reservas afetadas pelo bloqueio {BlockId} resolvidas pelo gestor {ManagerId}: {Revoked} revogadas e {Rejected} rejeitadas")]
    public static partial void BlockAffectedResolved(this ILogger logger, Guid blockId, Guid managerId, int revoked, int rejected);

    [LoggerMessage(EventId = 3001, Level = LogLevel.Information, Message = "Usuário {UserId} criado por autocadastro como {Role}")]
    public static partial void UserRegistered(this ILogger logger, Guid userId, UserRole role);

    [LoggerMessage(EventId = 3002, Level = LogLevel.Information, Message = "Usuário {UserId} cadastrado como {Role} pelo administrador {AdminId}")]
    public static partial void UserCreated(this ILogger logger, Guid userId, UserRole role, Guid adminId);

    [LoggerMessage(EventId = 3003, Level = LogLevel.Information, Message = "Usuário {UserId} atualizado pelo administrador {AdminId}, com o papel {Role}")]
    public static partial void UserUpdated(this ILogger logger, Guid userId, UserRole role, Guid adminId);

    [LoggerMessage(EventId = 3004, Level = LogLevel.Information, Message = "Usuário {UserId} ativado pelo administrador {AdminId}")]
    public static partial void UserActivated(this ILogger logger, Guid userId, Guid adminId);

    [LoggerMessage(EventId = 3005, Level = LogLevel.Information, Message = "Usuário {UserId} inativado pelo administrador {AdminId}")]
    public static partial void UserDeactivated(this ILogger logger, Guid userId, Guid adminId);

    [LoggerMessage(EventId = 3006, Level = LogLevel.Information, Message = "Senha do usuário {UserId} redefinida pelo administrador {AdminId}")]
    public static partial void UserPasswordReset(this ILogger logger, Guid userId, Guid adminId);

    [LoggerMessage(EventId = 3007, Level = LogLevel.Information, Message = "Usuário {UserId} pediu o link de recuperação de senha")]
    public static partial void PasswordResetRequested(this ILogger logger, Guid userId);

    [LoggerMessage(EventId = 3008, Level = LogLevel.Information, Message = "Usuário {UserId} criou uma nova senha pelo link de recuperação")]
    public static partial void PasswordResetCompleted(this ILogger logger, Guid userId);

    [LoggerMessage(EventId = 4001, Level = LogLevel.Information, Message = "Aviso {NotificationId} ({Type}) enviado por e-mail ao usuário {UserId}")]
    public static partial void NotificationSent(this ILogger logger, Guid notificationId, NotificationType type, Guid userId);

    [LoggerMessage(EventId = 4002, Level = LogLevel.Warning,
        Message = "Falha ao enviar o aviso {NotificationId} (tentativa {Attempt} de {MaxAttempts}): {ErrorType}; nova tentativa a partir de {NextAttemptAt:o}")]
    public static partial void NotificationFailed(this ILogger logger, Guid notificationId, int attempt, int maxAttempts, string errorType, DateTime nextAttemptAt);

    [LoggerMessage(EventId = 4003, Level = LogLevel.Error,
        Message = "Aviso {NotificationId} abandonado depois de {Attempts} tentativas de envio; a última falhou com {ErrorType}")]
    public static partial void NotificationAbandoned(this ILogger logger, Guid notificationId, int attempts, string errorType);
}
