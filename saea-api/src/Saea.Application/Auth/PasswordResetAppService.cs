using FluentValidation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Saea.Application.Common.Interfaces;
using Saea.Application.Common.Logging;
using Saea.Application.Common.Settings;
using Saea.Application.Notifications.Email;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Notifications.Entities;
using Saea.Domain.Notifications.Repositories;
using Saea.Domain.Repositories;
using Saea.Domain.Users.Entities;
using Saea.Domain.Users.Repositories;

namespace Saea.Application.Auth;

public interface IPasswordResetAppService
{
    /// <summary>Termina do mesmo jeito com ou sem conta para o e-mail, para não revelar quais estão cadastrados.</summary>
    Task RequestAsync(ForgotPasswordRequest request, CancellationToken ct = default);

    Task ResetAsync(NewPasswordRequest request, CancellationToken ct = default);
}

public sealed class PasswordResetAppService(
    IUserRepository users,
    IPasswordResetTokenRepository resetTokens,
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    IPasswordHasher hasher,
    IDateTimeProvider clock,
    IOptions<EmailSettings> email,
    IValidator<ForgotPasswordRequest> requestValidator,
    IValidator<NewPasswordRequest> resetValidator,
    ILogger<PasswordResetAppService> logger) : IPasswordResetAppService
{
    /// <summary>Evita que cliques repetidos encham a caixa de e-mail.</summary>
    public static readonly TimeSpan MinIntervalBetweenRequests = TimeSpan.FromMinutes(1);

    public async Task RequestAsync(ForgotPasswordRequest request, CancellationToken ct = default)
    {
        await requestValidator.ValidateAndThrowAsync(request, ct);
        var settings = email.Value;
        if (!settings.Enabled)
            throw new BusinessRuleException(ErrorCodes.PasswordResetUnavailable,
                "A recuperação de senha por e-mail não está disponível. Procure a administração da biblioteca.");

        var user = await users.GetByEmailAsync(User.NormalizeEmail(request.Email), ct);
        if (user is null || !user.IsActive)
            return;

        var now = clock.UtcNow;
        if (await resetTokens.LastRequestedAtAsync(user.Id, ct) is { } last && now - last < MinIntervalBetweenRequests)
            return;

        foreach (var previous in await resetTokens.ListValidAsync(user.Id, now, ct))
            previous.Revoke(now);
        var reset = PasswordResetToken.Issue(user.Id, now, out var token);
        resetTokens.Add(reset);

        var content = PasswordResetEmail.Compose(user.FullName, user.Email, PasswordResetEmail.Link(settings.SiteUrl, token), reset.ExpiresAt, clock.BusinessTimeZone);
        notifications.Add(Notification.ForPasswordReset(user.Id, user.Email, user.FullName, content.Subject,
            EmailTemplate.RenderText(content), EmailTemplate.RenderHtml(content), now, reset.ExpiresAt));
        await unitOfWork.SaveChangesAsync(ct);
        logger.PasswordResetRequested(user.Id);
    }

    public async Task ResetAsync(NewPasswordRequest request, CancellationToken ct = default)
    {
        await resetValidator.ValidateAndThrowAsync(request, ct);

        var now = clock.UtcNow;
        var reset = await resetTokens.GetByHashAsync(PasswordResetToken.HashOf(request.Token.Trim()), ct);
        var user = reset is null ? null : await users.GetByIdAsync(reset.UserId, ct);
        if (reset is null || !reset.IsValidAt(now) || user is null || !user.IsActive)
            throw new BusinessRuleException(ErrorCodes.PasswordResetInvalidLink,
                "Este link de recuperação não vale mais: ele expirou, já foi usado ou foi trocado por um mais novo. Peça um novo link.");

        user.ChangePassword(hasher.Hash(request.Password));
        reset.Use(now);
        foreach (var other in await resetTokens.ListValidAsync(user.Id, now, ct))
            other.Revoke(now);
        await unitOfWork.SaveChangesAsync(ct);
        logger.PasswordResetCompleted(user.Id);
    }
}
