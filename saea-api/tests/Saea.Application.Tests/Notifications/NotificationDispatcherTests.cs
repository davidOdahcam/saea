using Microsoft.Extensions.Options;
using Saea.Application.Common.Interfaces;
using Saea.Application.Common.Settings;
using Saea.Application.Notifications;
using Saea.Application.Tests.Reservations;
using Saea.Domain.Enums;
using Saea.Domain.Notifications.Entities;

namespace Saea.Application.Tests.Notifications;

public class NotificationDispatcherTests
{
    private static readonly DateTime Now = new(2026, 11, 2, 12, 0, 0, DateTimeKind.Utc);

    private readonly FixedClock _clock = new(Now);
    private readonly FakeNotificationRepository _notifications = new();
    private readonly FakeEmailSender _sender = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly EmailSettings _settings = new() { Enabled = true, MaxAttempts = 3 };
    private readonly ListLogger<NotificationDispatcher> _log = new();
    private readonly NotificationDispatcher _dispatcher;

    public NotificationDispatcherTests()
        => _dispatcher = new NotificationDispatcher(_notifications, _sender, _unitOfWork, _clock, Options.Create(_settings), _log);

    private Notification Add(string email, DateTime? expiresAt = null, string? htmlBody = null)
    {
        var notification = Notification.ForReservation(NotificationType.ReservationApproved, Guid.NewGuid(), Guid.NewGuid(), email, "Pessoa de Teste",
            "Reserva aprovada", "Sua reserva foi aprovada.", htmlBody, _clock.UtcNow, expiresAt ?? Now.AddDays(1));
        _notifications.Add(notification);
        return notification;
    }

    [Fact]
    public async Task Envia_os_avisos_da_vez_e_grava_cada_resultado()
    {
        var first = Add("ana@saea.ufrrj.br");
        var second = Add("bruno@saea.ufrrj.br");

        var sent = await _dispatcher.DispatchDueAsync();

        Assert.Equal(2, sent);
        Assert.Equal(new EmailMessage("ana@saea.ufrrj.br", "Pessoa de Teste", "Reserva aprovada", "Sua reserva foi aprovada."), _sender.Sent[0]);
        Assert.Equal("bruno@saea.ufrrj.br", _sender.Sent[1].ToAddress);
        Assert.All([first, second], n => Assert.Equal((1, (DateTime?)Now), (n.Attempts, n.SentAt)));
        Assert.Equal(2, _unitOfWork.Saves);
        Assert.Equal(["NotificationSent", "NotificationSent"], _log.Entries.Select(e => e.EventId.Name));
        Assert.Equal(first.Id, _log.Entries[0].Properties["NotificationId"]);
        Assert.Equal(0, await _dispatcher.DispatchDueAsync());
    }

    [Fact]
    public async Task Aviso_com_html_sai_com_o_texto_e_o_html()
    {
        Add("ana@saea.ufrrj.br", htmlBody: "<p>Sua reserva foi aprovada.</p>");

        await _dispatcher.DispatchDueAsync();

        var email = Assert.Single(_sender.Sent);
        Assert.Equal(("Sua reserva foi aprovada.", "<p>Sua reserva foi aprovada.</p>"), (email.Body, email.HtmlBody));
    }

    [Fact]
    public async Task Falha_de_envio_adia_o_aviso_sem_interromper_a_rodada()
    {
        var failing = Add("fora@saea.ufrrj.br");
        Add("ana@saea.ufrrj.br");
        _sender.FailingAddresses.Add("fora@saea.ufrrj.br");

        var sent = await _dispatcher.DispatchDueAsync();

        Assert.Equal(1, sent);
        Assert.Equal(["ana@saea.ufrrj.br"], _sender.Sent.Select(m => m.ToAddress));
        Assert.Equal((1, (DateTime?)null, "Conexão recusada pelo servidor SMTP.", Now.AddMinutes(1)),
            (failing.Attempts, failing.SentAt, failing.LastError, failing.NextAttemptAt));
        var warning = Assert.Single(_log.Entries, e => e.EventId.Name == "NotificationFailed");
        Assert.Equal(("IOException", 1, 3), (warning.Properties["ErrorType"], warning.Properties["Attempt"], warning.Properties["MaxAttempts"]));
        Assert.DoesNotContain(_log.Entries.SelectMany(e => e.Properties.Values), value => value is string text && text.Contains('@'));
    }

    [Fact]
    public async Task Novas_tentativas_esperam_cada_vez_mais_ate_desistir()
    {
        _settings.MaxAttempts = 5;
        var notification = Add("fora@saea.ufrrj.br");
        _sender.FailingAddresses.Add("fora@saea.ufrrj.br");

        var waits = new List<double>();
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            await _dispatcher.DispatchDueAsync();
            waits.Add((notification.NextAttemptAt - _clock.UtcNow).TotalMinutes);
            _clock.UtcNow = notification.NextAttemptAt;
        }

        Assert.Equal([1, 5, 15, 60, 60], waits);
        Assert.Equal(5, notification.Attempts);
        Assert.Equal("NotificationAbandoned", _log.Entries[^1].EventId.Name);
        Assert.Equal(0, await _dispatcher.DispatchDueAsync());
        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public async Task Aviso_vencido_ou_fora_da_vez_nao_sai()
    {
        Add("ana@saea.ufrrj.br", expiresAt: Now);
        Add("bruno@saea.ufrrj.br").MarkFailed("Falha anterior", Now.AddMinutes(1));

        Assert.Equal(0, await _dispatcher.DispatchDueAsync());
        Assert.Empty(_sender.Sent);
        Assert.Equal(0, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Cada_rodada_envia_no_maximo_um_lote()
    {
        for (var i = 0; i < NotificationDispatcher.BatchSize + 5; i++)
            Add($"pessoa{i}@saea.ufrrj.br");

        Assert.Equal(NotificationDispatcher.BatchSize, await _dispatcher.DispatchDueAsync());
        Assert.Equal(5, await _dispatcher.DispatchDueAsync());
    }
}
