using Saea.Application.Notifications.Email;
using Saea.Application.Tests.Reservations;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using Saea.Domain.Reservations;
using Saea.Domain.Reservations.Entities;
using static Saea.Application.Tests.Reservations.ReservationScenario;

namespace Saea.Application.Tests.Notifications;

public class ReservationNotifierTests
{
    private readonly ReservationScenario _s = new();

    private Reservation Pending(Guid resourceId, DateTime start, ResourceType type = ResourceType.Desk)
    {
        var period = TimeRange.FromDuration(start, 60);
        var reservation = type == ResourceType.Room ? Reservation.ForRoom(Guid.NewGuid(), resourceId, period) : Reservation.ForDesk(Guid.NewGuid(), resourceId, period);
        _s.Reservations.Add(reservation);
        return reservation;
    }

    private async Task<ReservationDetails> DetailsAsync(Reservation reservation) => (await _s.Reservations.GetDetailsAsync(reservation.Id))!;

    [Fact]
    public async Task Aprovacao_avisa_o_autor_com_recurso_horario_check_in_e_prazo_para_cancelar()
    {
        var reservation = Pending(_s.Desk1.Id, Local(3, 10));
        reservation.Approve(Guid.NewGuid(), _s.Clock.UtcNow);

        _s.Notifier.NotifyDecision(await DetailsAsync(reservation));

        var notification = Assert.Single(_s.Notifications.Items);
        Assert.Equal(NotificationType.ReservationApproved, notification.Type);
        Assert.Equal((reservation.UserId, reservation.Id), (notification.UserId, notification.ReservationId));
        Assert.Equal(("pessoa@saea.ufrrj.br", "Pessoa de Teste"), (notification.RecipientEmail, notification.RecipientName));
        Assert.Equal((_s.Clock.UtcNow, reservation.Period.End), (notification.NextAttemptAt, notification.ExpiresAt));
        Assert.Equal("Reserva aprovada: Mesa RDAF-00005 em 03/11 às 10:00", notification.Subject);
        Assert.Equal("""
            Olá, Pessoa de Teste.

            Sua reserva foi aprovada.

            Recurso: Mesa RDAF-00005
            Local: Acervo/Leitura · Pavimento 1 · Biblioteca Central
            Data: terça-feira, 03/11/2026
            Horário: 10:00 às 11:00

            Ao chegar, faça o check-in pelo QR Code do espaço, das 09:45 às 10:15. Sem check-in, o horário é liberado para outras pessoas e a reserva conta como não comparecimento.

            Se não puder comparecer, cancele a reserva em Minhas reservas até 03/11 às 08:00.

            Acompanhe suas reservas em https://saea.exemplo.br/member/reservations

            Esta é uma mensagem automática do SAEA, o Sistema de Alocação de Espaço Acadêmico; não é preciso respondê-la.
            """.ReplaceLineEndings("\n"), notification.Body);
    }

    [Fact]
    public async Task Sala_aparece_pelo_nome_com_o_codigo_e_o_local_sem_repetir_a_sala()
    {
        var reservation = Pending(_s.Cabin.Id, Local(3, 10), ResourceType.Room);
        reservation.Approve(Guid.NewGuid(), _s.Clock.UtcNow);

        _s.Notifier.NotifyDecision(await DetailsAsync(reservation));

        var notification = Assert.Single(_s.Notifications.Items);
        Assert.Equal("Reserva aprovada: Cabine de estudo em 03/11 às 10:00", notification.Subject);
        Assert.Contains("Recurso: Cabine de estudo (BCP01S035)\nLocal: Pavimento 1 · Biblioteca Central\n", notification.Body);
    }

    [Fact]
    public async Task Aprovacao_depois_do_prazo_de_cancelamento_nao_oferece_cancelar()
    {
        var reservation = Pending(_s.Desk1.Id, Local(2, 10, 30));
        reservation.Approve(Guid.NewGuid(), _s.Clock.UtcNow);

        _s.Notifier.NotifyDecision(await DetailsAsync(reservation));

        var body = Assert.Single(_s.Notifications.Items).Body;
        Assert.Contains("das 10:15 às 10:45", body);
        Assert.DoesNotContain("cancele", body);
    }

    [Fact]
    public async Task Rejeicao_avisa_com_o_motivo_e_o_caminho_para_reservar_de_novo()
    {
        var reservation = Pending(_s.Desk1.Id, Local(3, 10));
        reservation.Reject(Guid.NewGuid(), "Mesa reservada para a banca", _s.Clock.UtcNow);

        _s.Notifier.NotifyDecision(await DetailsAsync(reservation));

        var notification = Assert.Single(_s.Notifications.Items);
        Assert.Equal(NotificationType.ReservationRejected, notification.Type);
        Assert.Equal("Reserva rejeitada: Mesa RDAF-00005 em 03/11 às 10:00", notification.Subject);
        Assert.Contains("Seu pedido de reserva foi rejeitado.\nMotivo: Mesa reservada para a banca\n\nRecurso: Mesa RDAF-00005", notification.Body);
        Assert.Contains("Se precisar, escolha outro horário ou outro recurso em https://saea.exemplo.br/member/reserve", notification.Body);
        Assert.DoesNotContain("check-in", notification.Body);
    }

    [Fact]
    public async Task Revogacao_avisa_com_o_motivo()
    {
        var reservation = _s.AddApproved(Guid.NewGuid(), _s.Desk2.Id, TimeRange.FromDuration(Local(4, 14), 90));
        reservation.Revoke(Guid.NewGuid(), "Manutenção elétrica", _s.Clock.UtcNow);

        _s.Notifier.NotifyDecision(await DetailsAsync(reservation));

        var notification = Assert.Single(_s.Notifications.Items);
        Assert.Equal(NotificationType.ReservationRevoked, notification.Type);
        Assert.Equal("Reserva revogada: Mesa RDAF-00006 em 04/11 às 14:00", notification.Subject);
        Assert.Contains("Sua reserva foi revogada, e o horário não está mais reservado para você.\nMotivo: Manutenção elétrica", notification.Body);
        Assert.Contains("Data: quarta-feira, 04/11/2026\nHorário: 14:00 às 15:30", notification.Body);
        Assert.Contains("Se precisar, faça uma nova reserva em https://saea.exemplo.br/member/reserve", notification.Body);
    }

    [Fact]
    public async Task Com_o_envio_desligado_nenhum_aviso_e_registrado()
    {
        _s.Email.Enabled = false;
        var reservation = Pending(_s.Desk1.Id, Local(3, 10));
        reservation.Approve(Guid.NewGuid(), _s.Clock.UtcNow);

        _s.Notifier.NotifyDecision(await DetailsAsync(reservation));

        Assert.Empty(_s.Notifications.Items);
    }

    [Fact]
    public async Task Reserva_sem_decisao_do_gestor_nao_tem_aviso()
    {
        var details = await DetailsAsync(Pending(_s.Desk1.Id, Local(3, 10)));

        Assert.Throws<InvalidOperationException>(() => _s.Notifier.NotifyDecision(details));
        Assert.Throws<InvalidOperationException>(() => _s.Notifier.NotifyReminder(details));
    }

    [Fact]
    public async Task Lembrete_avisa_o_inicio_com_a_regra_do_check_in_e_vale_ate_o_inicio()
    {
        var reservation = _s.AddApproved(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(2, 10), 60));

        _s.Notifier.NotifyReminder(await DetailsAsync(reservation));

        var notification = Assert.Single(_s.Notifications.Items);
        Assert.Equal(NotificationType.ReservationReminder, notification.Type);
        Assert.Equal(reservation.Period.Start, notification.ExpiresAt);
        Assert.Equal("Lembrete de reserva: Mesa RDAF-00005 em 02/11 às 10:00", notification.Subject);
        Assert.Equal("""
            Olá, Pessoa de Teste.

            Sua reserva começa às 10:00.

            Recurso: Mesa RDAF-00005
            Local: Acervo/Leitura · Pavimento 1 · Biblioteca Central
            Data: segunda-feira, 02/11/2026
            Horário: 10:00 às 11:00

            Ao chegar, faça o check-in pelo QR Code do espaço, das 09:45 às 10:15. Sem check-in, o horário é liberado para outras pessoas e a reserva conta como não comparecimento.

            Acompanhe suas reservas em https://saea.exemplo.br/member/reservations

            Esta é uma mensagem automática do SAEA, o Sistema de Alocação de Espaço Acadêmico; não é preciso respondê-la.
            """.ReplaceLineEndings("\n"), notification.Body);
    }

    [Fact]
    public async Task Aviso_sai_tambem_em_html_no_modelo_do_saea_com_o_mesmo_conteudo()
    {
        var reservation = Pending(_s.Desk1.Id, Local(3, 10));
        reservation.Approve(Guid.NewGuid(), _s.Clock.UtcNow);

        _s.Notifier.NotifyDecision(await DetailsAsync(reservation));

        var html = Assert.Single(_s.Notifications.Items).HtmlBody!;
        Assert.StartsWith("<!DOCTYPE html>", html);
        Assert.Contains("<html lang=\"pt-BR\"", html);
        Assert.Contains("<title>Reserva aprovada: Mesa RDAF-00005 em 03/11 às 10:00</title>", html);
        Assert.Contains("Faça o check-in das 09:45 às 10:15.", html);
        Assert.Contains($"<img src=\"cid:{EmailLogo.ContentId}\"", html);
        Assert.Contains(">SAEA</td>", html);
        Assert.Contains(">Reserva aprovada</h1>", html);
        Assert.Contains(">Olá, Pessoa de Teste.</p>", html);
        Assert.Contains(">Sua reserva foi aprovada.</p>", html);
        Assert.Contains(">Mesa RDAF-00005</td>", html);
        Assert.Contains(">Acervo/Leitura · Pavimento 1 · Biblioteca Central</td>", html);
        Assert.Contains(">terça-feira, 03/11/2026</td>", html);
        Assert.Contains(">10:00 às 11:00</td>", html);
        Assert.Contains("faça o check-in pelo QR Code do espaço, das 09:45 às 10:15.", html);
        Assert.Contains("cancele a reserva em Minhas reservas até 03/11 às 08:00.", html);
        Assert.Contains("<a href=\"https://saea.exemplo.br/member/reservations\"", html);
        Assert.Contains(">Ver minhas reservas</a>", html);
        Assert.Contains("border-left:4px solid #15803d", html);
        Assert.Contains(">Esta é uma mensagem automática do SAEA, o Sistema de Alocação de Espaço Acadêmico; não é preciso respondê-la.</p>", html);
    }

    [Fact]
    public async Task Html_escapa_o_motivo_escrito_pelo_gestor()
    {
        var reservation = Pending(_s.Desk1.Id, Local(3, 10));
        reservation.Reject(Guid.NewGuid(), "Use a sala <b>2</b> & \"traga\" o crachá", _s.Clock.UtcNow);

        _s.Notifier.NotifyDecision(await DetailsAsync(reservation));

        var notification = Assert.Single(_s.Notifications.Items);
        Assert.Contains("Motivo: Use a sala <b>2</b> & \"traga\" o crachá", notification.Body);
        Assert.Contains(">Use a sala &lt;b&gt;2&lt;/b&gt; &amp; &quot;traga&quot; o crachá</p>", notification.HtmlBody);
        Assert.DoesNotContain("<b>2</b>", notification.HtmlBody);
        Assert.Contains("border-left:4px solid #b91c1c", notification.HtmlBody);
        Assert.Contains(">Escolher outro horário</a>", notification.HtmlBody);
    }
}
