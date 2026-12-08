using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Saea.Application.Common.Settings;
using Saea.Application.Notifications;

namespace Saea.Infra.Services;

/// <summary>Começa depois das migrations, junto com a API.</summary>
public sealed class NotificationWorker(IServiceScopeFactory scopes, IOptions<EmailSettings> settings, ILogger<NotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!settings.Value.Enabled)
            return;

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.Value.DispatchIntervalSeconds));
        try
        {
            do
            {
                await RunStepAsync("o registro dos lembretes", services => services.GetRequiredService<IReservationReminderScheduler>().ScheduleDueAsync(stoppingToken), stoppingToken);
                await RunStepAsync("o envio dos avisos", services => services.GetRequiredService<INotificationDispatcher>().DispatchDueAsync(stoppingToken), stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // A API está parando; o que não saiu fica para a próxima vez.
        }
    }

    private async Task RunStepAsync(string step, Func<IServiceProvider, Task> run, CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await run(scope.ServiceProvider);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Falhou {Passo} por e-mail; a próxima rodada tenta de novo.", step);
        }
    }
}
