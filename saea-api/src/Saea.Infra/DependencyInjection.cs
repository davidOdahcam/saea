using System.Net.Mail;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Saea.Application.Common.Interfaces;
using Saea.Application.Common.Settings;
using Saea.Domain.Blocks.Repositories;
using Saea.Domain.Buildings.Repositories;
using Saea.Domain.Common;
using Saea.Domain.Notifications.Repositories;
using Saea.Domain.Repositories;
using Saea.Domain.Reservations.Repositories;
using Saea.Domain.Users.Repositories;
using Saea.Infra.Persistence;
using Saea.Infra.Persistence.Repositories;
using Saea.Infra.Services;
using Saea.Infra.Settings;

namespace Saea.Infra;

public static class DependencyInjection
{
    public const string ConnectionStringName = "SaeaDb";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<SaeaDbContext>((provider, options) =>
            options.UseSqlServer(GetConnectionString(provider.GetRequiredService<IConfiguration>())));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IBuildingRepository, BuildingRepository>();
        services.AddScoped<IFloorRepository, FloorRepository>();
        services.AddScoped<IReservationRepository, ReservationRepository>();
        services.AddScoped<IBlockRepository, BlockRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();

        services.Configure<BusinessSettings>(configuration.GetSection(BusinessSettings.SectionName));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();

        services.AddOptions<JwtSettings>()
            .Bind(configuration.GetSection(JwtSettings.SectionName))
            .Validate(s => Encoding.UTF8.GetByteCount(s.Secret) >= JwtSettings.MinimumSecretBytes,
                $"Jwt:Secret deve ter pelo menos {JwtSettings.MinimumSecretBytes} bytes. Defina-o por user-secrets ou pela variável de ambiente Jwt__Secret.")
            .Validate(s => s.ExpirationMinutes > 0, "Jwt:ExpirationMinutes deve ser positivo.")
            .ValidateOnStart();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();

        services.AddOptions<ReservationPolicySettings>()
            .Bind(configuration.GetSection(ReservationPolicySettings.SectionName))
            .Validate(s => s.MinDurationMinutes > 0 && s.MaxDurationMinutes >= s.MinDurationMinutes,
                "Reservations: a duração mínima deve ser positiva e não pode passar da máxima.")
            .Validate(s => s.MaxActivePerUser > 0, "Reservations:MaxActivePerUser deve ser positivo.")
            .Validate(s => s.CancellationCutoffMinutes >= 0, "Reservations:CancellationCutoffMinutes não pode ser negativo.")
            .Validate(s => s.CheckInOpensBeforeMinutes >= 0 && s.CheckInClosesAfterMinutes > 0,
                "Reservations: a abertura do check-in não pode ser negativa e a tolerância deve ser positiva.")
            .Validate(s => s.NoShowLimit > 0 && s.NoShowWindowDays > 0 && s.SuspensionDays > 0,
                "Reservations: o limite de não comparecimentos, a janela e a suspensão devem ser positivos.")
            .ValidateOnStart();

        services.AddOptions<EmailSettings>()
            .Bind(configuration.GetSection(EmailSettings.SectionName))
            .Validate(s => !s.Enabled || IsSiteUrl(s.SiteUrl), "Email:SiteUrl deve ser o endereço completo do site, como http://localhost:8080.")
            .Validate(s => !s.Enabled || (!string.IsNullOrWhiteSpace(s.Host) && s.Port is > 0 and <= 65535),
                "Email: informe o servidor SMTP (Email:Host) e uma porta entre 1 e 65535 (Email:Port).")
            .Validate(s => !s.Enabled || MailAddress.TryCreate(s.FromAddress, out _), "Email:FromAddress deve ser um endereço de e-mail válido.")
            .Validate(s => s.DispatchIntervalSeconds > 0 && s.MaxAttempts > 0, "Email: o intervalo entre os envios e o máximo de tentativas devem ser positivos.")
            .Validate(s => s.ReminderMinutesBefore >= 0, "Email:ReminderMinutesBefore não pode ser negativo (0 desliga o lembrete).")
            .ValidateOnStart();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddHostedService<NotificationWorker>();

        return services;
    }

    private static bool IsSiteUrl(string? value)
        => Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static string GetConnectionString(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                $"A connection string '{ConnectionStringName}' não foi configurada. " +
                $"Defina-a por user-secrets (ConnectionStrings:{ConnectionStringName}) ou pela variável de ambiente ConnectionStrings__{ConnectionStringName}.");

        return connectionString;
    }
}
