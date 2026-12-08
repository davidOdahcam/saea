using System.Globalization;
using FluentValidation;
using Mapster;
using Microsoft.Extensions.DependencyInjection;
using Saea.Application.Auth;
using Saea.Application.Blocks;
using Saea.Application.Buildings;
using Saea.Application.Common.Security;
using Saea.Application.Notifications;
using Saea.Application.Reservations;
using Saea.Application.Users;

namespace Saea.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("pt-BR");
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        TypeAdapterConfig.GlobalSettings.Scan(typeof(DependencyInjection).Assembly);

        services.AddScoped<IManagementScopeProvider, ManagementScopeProvider>();
        services.AddScoped<IAuthAppService, AuthAppService>();
        services.AddScoped<IPasswordResetAppService, PasswordResetAppService>();
        services.AddScoped<IReservationNotifier, ReservationNotifier>();
        services.AddScoped<INotificationDispatcher, NotificationDispatcher>();
        services.AddScoped<IReservationReminderScheduler, ReservationReminderScheduler>();
        services.AddScoped<IBuildingAppService, BuildingAppService>();
        services.AddScoped<ReservationPeriodRules>();
        services.AddScoped<IAvailabilityAppService, AvailabilityAppService>();
        services.AddScoped<IReservationAppService, ReservationAppService>();
        services.AddScoped<IReservationModerationAppService, ReservationModerationAppService>();
        services.AddScoped<IBlockAppService, BlockAppService>();
        services.AddScoped<IUserAppService, UserAppService>();

        return services;
    }
}
