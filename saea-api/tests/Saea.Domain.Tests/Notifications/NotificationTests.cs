using Saea.Domain.Enums;
using Saea.Domain.Notifications.Entities;

namespace Saea.Domain.Tests.Notifications;

public class NotificationTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid ReservationId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 11, 2, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ReservationEnd = new(2026, 11, 3, 14, 0, 0, DateTimeKind.Utc);

    private static Notification NewNotification(
        string email = "maria@saea.ufrrj.br", string name = "Maria Silva", string subject = "Reserva aprovada", string body = "Sua reserva foi aprovada.",
        string? htmlBody = null)
        => Notification.ForReservation(NotificationType.ReservationApproved, UserId, ReservationId, email, name, subject, body, htmlBody, Now, ReservationEnd);

    [Fact]
    public void Aviso_novo_fica_pronto_para_sair_agora()
    {
        var notification = NewNotification(email: " maria@saea.ufrrj.br ", name: " Maria Silva ");

        Assert.Equal((NotificationType.ReservationApproved, UserId, ReservationId), (notification.Type, notification.UserId, notification.ReservationId));
        Assert.Equal(("maria@saea.ufrrj.br", "Maria Silva"), (notification.RecipientEmail, notification.RecipientName));
        Assert.Equal(("Reserva aprovada", "Sua reserva foi aprovada."), (notification.Subject, notification.Body));
        Assert.Equal((Now, ReservationEnd), (notification.NextAttemptAt, notification.ExpiresAt));
        Assert.Equal((0, (DateTime?)null, (string?)null), (notification.Attempts, notification.SentAt, notification.LastError));
        Assert.Null(notification.HtmlBody);
    }

    [Fact]
    public void Email_de_recuperacao_de_senha_nao_tem_reserva()
    {
        var notification = Notification.ForPasswordReset(UserId, "maria@saea.ufrrj.br", "Maria Silva", "Recuperação de senha do SAEA", "Texto com o link", "<p>HTML com o link</p>", Now, Now.AddMinutes(30));

        Assert.Equal((NotificationType.PasswordReset, UserId, (Guid?)null), (notification.Type, notification.UserId, notification.ReservationId));
        Assert.Equal(Now.AddMinutes(30), notification.ExpiresAt);
        Assert.Throws<ArgumentException>(() => Notification.ForReservation(NotificationType.PasswordReset, UserId, ReservationId, "maria@saea.ufrrj.br", "Maria", "S", "B", null, Now, ReservationEnd));
    }

    [Fact]
    public void Texto_do_email_de_recuperacao_de_senha_e_apagado_depois_do_envio()
    {
        var reset = Notification.ForPasswordReset(UserId, "maria@saea.ufrrj.br", "Maria Silva", "Recuperação de senha do SAEA", "Texto com o link", "<p>HTML com o link</p>", Now, Now.AddMinutes(30));
        var approval = NewNotification(htmlBody: "<p>Sua reserva foi aprovada.</p>");

        reset.MarkSent(Now);
        approval.MarkSent(Now);

        Assert.Equal((Notification.RedactedBody, (string?)null), (reset.Body, reset.HtmlBody));
        Assert.Equal(("Sua reserva foi aprovada.", "<p>Sua reserva foi aprovada.</p>"), (approval.Body, approval.HtmlBody));
    }

    [Fact]
    public void Aviso_pode_levar_tambem_o_html()
    {
        Assert.Equal("<p>Sua reserva foi aprovada.</p>", NewNotification(htmlBody: " <p>Sua reserva foi aprovada.</p>\n").HtmlBody);
        Assert.Throws<ArgumentException>(() => NewNotification(htmlBody: "  "));
        Assert.Throws<ArgumentException>(() => NewNotification(htmlBody: new string('a', Notification.MaxHtmlBodyLength + 1)));
        Assert.Equal(Notification.MaxHtmlBodyLength, NewNotification(htmlBody: new string('a', Notification.MaxHtmlBodyLength)).HtmlBody!.Length);
    }

    [Fact]
    public void Aviso_exige_destinatario_e_reserva()
    {
        Assert.Throws<ArgumentException>(() => Notification.ForReservation(NotificationType.ReservationApproved, Guid.Empty, ReservationId, "a@saea.ufrrj.br", "A", "S", "B", null, Now, ReservationEnd));
        Assert.Throws<ArgumentException>(() => Notification.ForReservation(NotificationType.ReservationApproved, UserId, Guid.Empty, "a@saea.ufrrj.br", "A", "S", "B", null, Now, ReservationEnd));
    }

    [Theory]
    [InlineData("", "Maria", "Assunto", "Texto")]
    [InlineData("maria@saea.ufrrj.br", "  ", "Assunto", "Texto")]
    [InlineData("maria@saea.ufrrj.br", "Maria", "", "Texto")]
    [InlineData("maria@saea.ufrrj.br", "Maria", "Assunto", " ")]
    public void Aviso_exige_e_mail_nome_assunto_e_texto(string email, string name, string subject, string body)
        => Assert.Throws<ArgumentException>(() => NewNotification(email, name, subject, body));

    [Fact]
    public void Textos_acima_do_limite_sao_recusados()
    {
        Assert.Throws<ArgumentException>(() => NewNotification(email: new string('a', Notification.MaxEmailLength + 1)));
        Assert.Throws<ArgumentException>(() => NewNotification(name: new string('a', Notification.MaxNameLength + 1)));
        Assert.Throws<ArgumentException>(() => NewNotification(subject: new string('a', Notification.MaxSubjectLength + 1)));
        Assert.Throws<ArgumentException>(() => NewNotification(body: new string('a', Notification.MaxBodyLength + 1)));
        Assert.Equal(Notification.MaxBodyLength, NewNotification(body: new string('a', Notification.MaxBodyLength)).Body.Length);
    }

    [Fact]
    public void Aviso_novo_esta_na_vez_ate_perder_o_sentido()
    {
        var notification = NewNotification();

        Assert.True(notification.IsDueAt(Now, maxAttempts: 5));
        Assert.False(notification.IsDueAt(Now.AddSeconds(-1), maxAttempts: 5));
        Assert.True(notification.IsDueAt(ReservationEnd.AddTicks(-1), maxAttempts: 5));
        Assert.False(notification.IsDueAt(ReservationEnd, maxAttempts: 5));
    }

    [Fact]
    public void Aviso_enviado_sai_da_fila_e_registra_quando()
    {
        var notification = NewNotification();
        notification.MarkFailed("Servidor fora do ar", Now.AddMinutes(1));

        notification.MarkSent(Now.AddMinutes(2));

        Assert.Equal((2, Now.AddMinutes(2), (string?)null), (notification.Attempts, notification.SentAt, notification.LastError));
        Assert.False(notification.IsDueAt(Now.AddMinutes(3), maxAttempts: 5));
    }

    [Fact]
    public void Falha_registra_o_motivo_e_adia_a_proxima_tentativa()
    {
        var notification = NewNotification();

        notification.MarkFailed("  Conexão recusada  ", Now.AddMinutes(5));

        Assert.Equal((1, "Conexão recusada", Now.AddMinutes(5)), (notification.Attempts, notification.LastError, notification.NextAttemptAt));
        Assert.False(notification.IsDueAt(Now.AddMinutes(4), maxAttempts: 5));
        Assert.True(notification.IsDueAt(Now.AddMinutes(5), maxAttempts: 5));
        Assert.False(notification.IsDueAt(Now.AddMinutes(5), maxAttempts: 1));
    }

    [Fact]
    public void Motivo_da_falha_e_limitado_e_nunca_fica_vazio()
    {
        var notification = NewNotification();

        notification.MarkFailed(new string('x', Notification.MaxErrorLength + 50), Now);
        Assert.Equal(Notification.MaxErrorLength, notification.LastError!.Length);

        notification.MarkFailed("   ", Now);
        Assert.Equal("Falha sem descrição.", notification.LastError);
    }
}
