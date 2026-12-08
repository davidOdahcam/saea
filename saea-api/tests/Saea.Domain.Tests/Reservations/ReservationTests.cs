using Saea.CrossCutting.Time;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Reservations;
using Saea.Domain.Reservations.Entities;

namespace Saea.Domain.Tests.Reservations;

public class ReservationTests
{
    private static readonly Guid Author = Guid.NewGuid();
    private static readonly Guid Manager = Guid.NewGuid();
    private static readonly TimeSpan Cutoff = TimeSpan.FromHours(2);

    /// <summary>Check-in de 15 minutos antes até 15 minutos depois do início; 3 faltas em 30 dias suspendem por 7 dias.</summary>
    private static readonly AttendancePolicy Attendance = new(TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(15), 3, TimeSpan.FromDays(30), TimeSpan.FromDays(7));

    /// <summary>Reserva de 13:00 a 14:00 UTC (10:00 a 11:00 em Brasília).</summary>
    private static readonly DateTime Start = new(2026, 11, 3, 13, 0, 0, DateTimeKind.Utc);

    private static Reservation NewDeskReservation(string? notes = null)
        => Reservation.ForDesk(Author, Guid.NewGuid(), TimeRange.FromDuration(Start, 60), notes);

    private static Reservation Approved()
    {
        var reservation = NewDeskReservation();
        reservation.Approve(Manager, Start.AddDays(-1));
        return reservation;
    }

    [Fact]
    public void Nova_reserva_nasce_pendente_e_aponta_para_o_recurso()
    {
        var roomId = Guid.NewGuid();
        var room = Reservation.ForRoom(Author, roomId, TimeRange.FromDuration(Start, 60));
        var desk = NewDeskReservation();

        Assert.Equal(ReservationStatus.Pending, room.Status);
        Assert.Equal(ResourceType.Room, room.ResourceType);
        Assert.Equal(roomId, room.RoomId);
        Assert.Null(room.DeskId);
        Assert.Equal(roomId, room.ResourceId);
        Assert.Equal(ResourceType.Desk, desk.ResourceType);
        Assert.Null(desk.RoomId);
        Assert.NotNull(desk.DeskId);
    }

    [Fact]
    public void Observacoes_sao_aparadas_e_vazias_viram_nulas()
    {
        Assert.Equal("Grupo de estudo", NewDeskReservation("  Grupo de estudo  ").Notes);
        Assert.Null(NewDeskReservation("   ").Notes);

        var ex = Assert.Throws<BusinessRuleException>(() => NewDeskReservation(new string('a', Reservation.MaxNotesLength + 1)));
        Assert.Equal(ErrorCodes.ReservationInvalidData, ex.Code);
    }

    [Fact]
    public void Pendente_cujo_inicio_passou_e_tratada_como_expirada()
    {
        var reservation = NewDeskReservation();

        Assert.Equal(ReservationStatus.Pending, reservation.StatusAt(Start.AddMinutes(-1), Attendance));
        Assert.Equal(ReservationStatus.Expired, reservation.StatusAt(Start, Attendance));
        Assert.Equal(ReservationStatus.Pending, reservation.Status);
        Assert.Equal(ReservationStatus.Approved, Approved().StatusAt(Start.AddMinutes(10), Attendance));
    }

    [Fact]
    public void Ativa_e_a_pendente_que_nao_comecou_ou_a_aprovada_com_check_in_que_nao_terminou()
    {
        var pending = NewDeskReservation();
        Assert.True(pending.IsActiveAt(Start.AddMinutes(-1), Attendance));
        Assert.False(pending.IsActiveAt(Start, Attendance));

        var attended = Approved();
        attended.CheckIn(Author, Start.AddMinutes(-5), Attendance, Brasilia);
        Assert.True(attended.IsActiveAt(Start.AddMinutes(59), Attendance));
        Assert.False(attended.IsActiveAt(Start.AddMinutes(60), Attendance));

        var cancelled = NewDeskReservation();
        cancelled.Cancel(Author, Start.AddDays(-1), Cutoff);
        Assert.False(cancelled.IsActiveAt(Start.AddDays(-1), Attendance));
    }

    [Fact]
    public void Aprovacao_registra_quem_decidiu_e_quando()
    {
        var reservation = NewDeskReservation();
        var now = Start.AddHours(-5);

        reservation.Approve(Manager, now);

        Assert.Equal(ReservationStatus.Approved, reservation.Status);
        Assert.Equal(Manager, reservation.DecidedById);
        Assert.Equal(now, reservation.DecidedAt);
        Assert.Null(reservation.DecisionReason);
    }

    [Fact]
    public void Nao_se_aprova_nem_rejeita_pendente_expirada()
    {
        var ex = Assert.Throws<BusinessRuleException>(() => NewDeskReservation().Approve(Manager, Start));
        Assert.Equal(ErrorCodes.ReservationExpired, ex.Code);

        ex = Assert.Throws<BusinessRuleException>(() => NewDeskReservation().Reject(Manager, "Fora do prazo", Start.AddMinutes(10)));
        Assert.Equal(ErrorCodes.ReservationExpired, ex.Code);
    }

    [Fact]
    public void So_se_aprova_ou_rejeita_reserva_pendente()
    {
        var approved = Approved();

        var ex = Assert.Throws<BusinessRuleException>(() => approved.Approve(Manager, Start.AddHours(-3)));
        Assert.Equal(ErrorCodes.ReservationInvalidStatus, ex.Code);
        Assert.Throws<BusinessRuleException>(() => approved.Reject(Manager, "Motivo", Start.AddHours(-3)));
    }

    [Fact]
    public void Rejeicao_exige_motivo_de_ate_500_caracteres()
    {
        var reservation = NewDeskReservation();
        var now = Start.AddHours(-5);

        Assert.Throws<BusinessRuleException>(() => reservation.Reject(Manager, "  ", now));
        Assert.Throws<BusinessRuleException>(() => reservation.Reject(Manager, new string('a', Reservation.MaxReasonLength + 1), now));

        reservation.Reject(Manager, "  Sala em manutenção  ", now);
        Assert.Equal(ReservationStatus.Rejected, reservation.Status);
        Assert.Equal("Sala em manutenção", reservation.DecisionReason);
        Assert.Equal(Manager, reservation.DecidedById);
    }

    [Fact]
    public void Revogacao_vale_para_aprovada_que_nao_terminou_e_exige_motivo()
    {
        var approved = Approved();
        Assert.Throws<BusinessRuleException>(() => approved.Revoke(Manager, "", Start));

        approved.Revoke(Manager, "Evento da biblioteca", Start.AddMinutes(30));
        Assert.Equal(ReservationStatus.Revoked, approved.Status);
        Assert.Equal("Evento da biblioteca", approved.DecisionReason);

        var ex = Assert.Throws<BusinessRuleException>(() => NewDeskReservation().Revoke(Manager, "Motivo", Start.AddHours(-1)));
        Assert.Equal(ErrorCodes.ReservationInvalidStatus, ex.Code);
        Assert.Throws<BusinessRuleException>(() => Approved().Revoke(Manager, "Motivo", Start.AddMinutes(60)));
    }

    [Fact]
    public void So_o_autor_cancela_a_reserva()
    {
        var ex = Assert.Throws<ForbiddenException>(() => NewDeskReservation().Cancel(Guid.NewGuid(), Start.AddDays(-1), Cutoff));
        Assert.Equal(ErrorCodes.ReservationNotOwner, ex.Code);
    }

    [Fact]
    public void Pendente_pode_ser_cancelada_ate_o_inicio()
    {
        var reservation = NewDeskReservation();
        var now = Start.AddMinutes(-1);

        Assert.True(reservation.CanBeCancelledAt(now, Cutoff));
        reservation.Cancel(Author, now, Cutoff);

        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
        Assert.Equal(now, reservation.CancelledAt);
        Assert.False(reservation.CanBeCancelledAt(now, Cutoff));
    }

    [Fact]
    public void Aprovada_so_pode_ser_cancelada_ate_o_prazo_antes_do_inicio()
    {
        var onTime = Approved();
        Assert.True(onTime.CanBeCancelledAt(Start - Cutoff, Cutoff));
        onTime.Cancel(Author, Start - Cutoff, Cutoff);
        Assert.Equal(ReservationStatus.Cancelled, onTime.Status);

        var late = Approved();
        var now = Start - Cutoff + TimeSpan.FromMinutes(1);
        Assert.False(late.CanBeCancelledAt(now, Cutoff));
        var ex = Assert.Throws<BusinessRuleException>(() => late.Cancel(Author, now, Cutoff));
        Assert.Equal(ErrorCodes.ReservationCancelDeadline, ex.Code);
        Assert.Equal("Reservas aprovadas só podem ser canceladas até 2 horas antes do início.", ex.Message);
    }

    [Fact]
    public void Expirada_ou_ja_decidida_nao_pode_ser_cancelada()
    {
        var ex = Assert.Throws<BusinessRuleException>(() => NewDeskReservation().Cancel(Author, Start, Cutoff));
        Assert.Equal(ErrorCodes.ReservationExpired, ex.Code);

        var rejected = NewDeskReservation();
        rejected.Reject(Manager, "Motivo", Start.AddDays(-1));
        ex = Assert.Throws<BusinessRuleException>(() => rejected.Cancel(Author, Start.AddDays(-1), Cutoff));
        Assert.Equal(ErrorCodes.ReservationInvalidStatus, ex.Code);
    }

    private static readonly TimeZoneInfo Brasilia = TimeZoneResolver.Resolve(TimeZoneResolver.BrasiliaId);

    [Fact]
    public void Aprovada_sem_check_in_ate_o_fim_da_tolerancia_e_nao_comparecimento()
    {
        var approved = Approved();

        Assert.Equal(ReservationStatus.Approved, approved.StatusAt(Start.AddMinutes(14), Attendance));
        Assert.Equal(ReservationStatus.NoShow, approved.StatusAt(Start.AddMinutes(15), Attendance));
        Assert.Equal(ReservationStatus.NoShow, approved.StatusAt(Start.AddDays(1), Attendance));
        Assert.Equal(Start.AddMinutes(15), approved.NoShowAt(Attendance));
        Assert.Equal(ReservationStatus.Approved, approved.Status);

        Assert.True(approved.IsActiveAt(Start.AddMinutes(-30), Attendance));
        Assert.True(approved.IsActiveAt(Start.AddMinutes(14), Attendance));
        Assert.False(approved.IsActiveAt(Start.AddMinutes(15), Attendance));
    }

    [Fact]
    public void Check_in_na_janela_deixa_a_reserva_em_andamento_e_depois_concluida()
    {
        var reservation = Approved();
        var now = Start.AddMinutes(-10);

        reservation.CheckIn(Author, now, Attendance, Brasilia);

        Assert.Equal(now, reservation.CheckedInAt);
        Assert.Equal(ReservationStatus.InProgress, reservation.StatusAt(Start.AddMinutes(30), Attendance));
        Assert.Equal(ReservationStatus.Completed, reservation.StatusAt(Start.AddMinutes(60), Attendance));
        Assert.Null(reservation.NoShowAt(Attendance));
    }

    [Fact]
    public void Check_in_vale_de_15_minutos_antes_ate_15_minutos_depois_do_inicio()
    {
        var early = Assert.Throws<BusinessRuleException>(() => Approved().CheckIn(Author, Start.AddMinutes(-16), Attendance, Brasilia));
        Assert.Equal(ErrorCodes.CheckInNotOpen, early.Code);
        Assert.Equal("O check-in desta reserva abre às 09:45, 15 minutos antes do início.", early.Message);

        var late = Assert.Throws<BusinessRuleException>(() => Approved().CheckIn(Author, Start.AddMinutes(15), Attendance, Brasilia));
        Assert.Equal(ErrorCodes.CheckInClosed, late.Code);
        Assert.Equal("O prazo para o check-in terminou às 10:15; a reserva conta como não comparecimento, e o horário foi liberado para outras reservas.", late.Message);

        var onTime = Approved();
        onTime.CheckIn(Author, Start.AddMinutes(14), Attendance, Brasilia);
        Assert.NotNull(onTime.CheckedInAt);
    }

    [Fact]
    public void Check_in_e_do_autor_e_so_da_reserva_aprovada()
    {
        var notOwner = Assert.Throws<ForbiddenException>(() => Approved().CheckIn(Guid.NewGuid(), Start, Attendance, Brasilia));
        Assert.Equal(ErrorCodes.ReservationNotOwner, notOwner.Code);

        var pending = Assert.Throws<BusinessRuleException>(() => NewDeskReservation().CheckIn(Author, Start.AddMinutes(-5), Attendance, Brasilia));
        Assert.Equal(ErrorCodes.CheckInNotApproved, pending.Code);

        var revoked = Approved();
        revoked.Revoke(Manager, "Manutenção", Start.AddHours(-1));
        var invalid = Assert.Throws<BusinessRuleException>(() => revoked.CheckIn(Author, Start, Attendance, Brasilia));
        Assert.Equal(ErrorCodes.ReservationInvalidStatus, invalid.Code);

        var done = Approved();
        done.CheckIn(Author, Start.AddMinutes(-5), Attendance, Brasilia);
        var again = Assert.Throws<BusinessRuleException>(() => done.CheckIn(Author, Start, Attendance, Brasilia));
        Assert.Equal(ErrorCodes.ReservationAlreadyCheckedIn, again.Code);
        Assert.Equal("O check-in desta reserva já foi feito às 09:55.", again.Message);
    }
}
