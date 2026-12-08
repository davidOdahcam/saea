using Microsoft.Extensions.Options;
using Saea.Application.Notifications;
using Saea.Application.Tests.Reservations;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using Saea.Domain.Reservations.Entities;
using static Saea.Application.Tests.Reservations.ReservationScenario;

namespace Saea.Application.Tests.Notifications;

/// <summary>Lembrete padrão: 60 minutos antes do início da reserva aprovada.</summary>
public class ReservationReminderSchedulerTests
{
    private readonly ReservationScenario _s = new();
    private readonly ReservationReminderScheduler _scheduler;

    public ReservationReminderSchedulerTests()
        => _scheduler = new ReservationReminderScheduler(_s.Reservations, _s.Notifier, _s.UnitOfWork, _s.Clock, Options.Create(_s.Email));

    private Reservation ApprovedAt(DateTime decidedAt, DateTime start, Guid? deskId = null)
    {
        var reservation = Reservation.ForDesk(Guid.NewGuid(), deskId ?? _s.Desk1.Id, TimeRange.FromDuration(start, 60));
        reservation.Approve(Guid.NewGuid(), decidedAt);
        _s.Reservations.Add(reservation);
        return reservation;
    }

    [Fact]
    public async Task Lembra_uma_vez_a_aprovada_que_comeca_dentro_da_antecedencia()
    {
        var reservation = ApprovedAt(Local(2, 8), Local(2, 10));
        _s.Clock.UtcNow = Local(2, 9, 15);

        Assert.Equal(1, await _scheduler.ScheduleDueAsync());
        Assert.Equal(0, await _scheduler.ScheduleDueAsync());

        var reminder = Assert.Single(_s.Notifications.Items);
        Assert.Equal((reservation.Id, NotificationType.ReservationReminder), (reminder.ReservationId, reminder.Type));
        Assert.Equal(1, _s.UnitOfWork.Saves);
    }

    [Fact]
    public async Task Reserva_que_ainda_esta_longe_ou_ja_comecou_nao_e_lembrada()
    {
        ApprovedAt(Local(2, 7), Local(2, 10, 30));
        ApprovedAt(Local(2, 7), Local(2, 9), _s.Desk2.Id);
        _s.Clock.UtcNow = Local(2, 9, 15);

        Assert.Equal(0, await _scheduler.ScheduleDueAsync());
        Assert.Empty(_s.Notifications.Items);
        Assert.Equal(0, _s.UnitOfWork.Saves);
    }

    [Fact]
    public async Task Aprovada_dentro_da_antecedencia_nao_recebe_lembrete()
    {
        ApprovedAt(Local(2, 9, 30), Local(2, 10));
        _s.Clock.UtcNow = Local(2, 9, 40);

        Assert.Equal(0, await _scheduler.ScheduleDueAsync());
    }

    [Fact]
    public async Task Pendente_ou_com_check_in_feito_nao_e_lembrada()
    {
        _s.Reservations.Add(Reservation.ForDesk(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(2, 10), 60)));
        var checkedIn = ApprovedAt(Local(2, 8), Local(2, 10), _s.Desk2.Id);
        checkedIn.CheckIn(checkedIn.UserId, Local(2, 9, 50), _s.Policy.Attendance, _s.Clock.BusinessTimeZone);
        _s.Clock.UtcNow = Local(2, 9, 55);

        Assert.Equal(0, await _scheduler.ScheduleDueAsync());
    }

    [Fact]
    public async Task Com_o_lembrete_ou_o_envio_desligado_nada_e_registrado()
    {
        ApprovedAt(Local(2, 8), Local(2, 10));
        _s.Clock.UtcNow = Local(2, 9, 15);

        _s.Email.ReminderMinutesBefore = 0;
        Assert.Equal(0, await _scheduler.ScheduleDueAsync());

        _s.Email.ReminderMinutesBefore = 60;
        _s.Email.Enabled = false;
        Assert.Equal(0, await _scheduler.ScheduleDueAsync());
        Assert.Empty(_s.Notifications.Items);
    }
}
