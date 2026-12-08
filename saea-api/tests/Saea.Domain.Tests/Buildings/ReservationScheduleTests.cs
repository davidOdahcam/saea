using Saea.CrossCutting.Time;
using Saea.Domain.Buildings.Entities;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;

namespace Saea.Domain.Tests.Buildings;

public class ReservationScheduleTests
{
    private static readonly TimeZoneInfo Brasilia = TimeZoneResolver.Resolve(TimeZoneResolver.BrasiliaId);

    /// <summary>Segunda-feira, 2 de novembro de 2026, 9:00 em Brasília.</summary>
    private static readonly DateTime Now = new(2026, 11, 2, 12, 0, 0, DateTimeKind.Utc);

    private static Building NewBuilding()
    {
        var building = new Building("BCP", "Biblioteca Central");
        foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            building.SetOperatingHours(day, new TimeOnly(8, 0), new TimeOnly(20, 0));
        building.SetOperatingHours(DayOfWeek.Saturday, new TimeOnly(8, 0), new TimeOnly(17, 0));
        return building;
    }

    private static TimeRange Local(int day, int hour, int minute, int durationMinutes)
        => TimeRange.FromDuration(new DateTime(2026, 11, day, hour, minute, 0, DateTimeKind.Utc).AddHours(3), durationMinutes);

    private static BusinessRuleException Rejected(TimeRange period, DateTime? now = null)
        => Assert.Throws<BusinessRuleException>(() => NewBuilding().EnsureAcceptsReservation(period, now ?? Now, Brasilia));

    private static void Accepted(TimeRange period, DateTime? now = null)
        => NewBuilding().EnsureAcceptsReservation(period, now ?? Now, Brasilia);

    [Fact]
    public void Periodo_alinhado_com_antecedencia_e_dentro_do_horario_e_aceito()
    {
        Accepted(Local(3, 10, 0, 60));
        Accepted(Local(3, 8, 0, 30));
        Accepted(Local(3, 19, 0, 60));
        Accepted(Local(7, 16, 0, 60));
    }

    [Theory]
    [InlineData(10, 15, 60)]
    [InlineData(10, 0, 45)]
    public void Inicio_e_termino_devem_ser_multiplos_do_slot(int hour, int minute, int duration)
    {
        var ex = Rejected(Local(3, hour, minute, duration));
        Assert.Equal(ErrorCodes.ReservationSlot, ex.Code);
        Assert.Equal(30, ex.Args[0]);
    }

    [Fact]
    public void Reserva_deve_respeitar_a_antecedencia_minima()
    {
        var now = Now.AddMinutes(27);

        var ex = Rejected(Local(2, 9, 30, 30), now);
        Assert.Equal(ErrorCodes.ReservationAdvance, ex.Code);

        Accepted(Local(2, 9, 30, 30), Now.AddMinutes(25));
    }

    [Fact]
    public void Reserva_deve_respeitar_a_antecedencia_maxima()
    {
        Accepted(TimeRange.FromDuration(Now.AddDays(30), 60));

        var ex = Rejected(TimeRange.FromDuration(Now.AddDays(30).AddMinutes(30), 60));
        Assert.Equal(ErrorCodes.ReservationAdvance, ex.Code);
    }

    [Theory]
    [InlineData(8, 10, 0, 60)]
    [InlineData(3, 7, 30, 60)]
    [InlineData(3, 19, 30, 60)]
    [InlineData(7, 16, 30, 60)]
    [InlineData(3, 23, 30, 60)]
    public void Reserva_deve_ficar_dentro_do_funcionamento_do_dia(int day, int hour, int minute, int duration)
    {
        var ex = Rejected(Local(day, hour, minute, duration));
        Assert.Equal(ErrorCodes.ReservationOutsideHours, ex.Code);
    }

    [Fact]
    public void Dia_marcado_como_fechado_nao_aceita_reservas()
    {
        var building = NewBuilding();
        building.HoursOn(DayOfWeek.Tuesday)!.MarkClosed();

        var ex = Assert.Throws<BusinessRuleException>(() => building.EnsureAcceptsReservation(Local(3, 10, 0, 60), Now, Brasilia));
        Assert.Equal(ErrorCodes.ReservationOutsideHours, ex.Code);
    }

    [Fact]
    public void Funcionamento_e_avaliado_no_fuso_do_negocio_e_nao_em_utc()
    {
        var evening = Local(3, 19, 0, 60);
        Assert.Equal(22, evening.Start.Hour);
        Accepted(evening);

        var ex = Rejected(Local(3, 7, 0, 60));
        Assert.Equal(ErrorCodes.ReservationOutsideHours, ex.Code);
    }

    [Fact]
    public void Mensagem_informa_o_horario_de_funcionamento_do_dia()
    {
        var ex = Rejected(Local(7, 16, 30, 60));

        Assert.Equal("A reserva deve ficar dentro do horário de funcionamento do dia, das 08:00 às 17:00.", ex.Message);
    }
}
