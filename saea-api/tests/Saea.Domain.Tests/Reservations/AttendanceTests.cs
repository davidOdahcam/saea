using Saea.Domain.Common;
using Saea.Domain.Reservations;

namespace Saea.Domain.Tests.Reservations;

public class AttendanceTests
{
    private static readonly DateTime Now = new(2026, 11, 20, 15, 0, 0, DateTimeKind.Utc);

    /// <summary>Check-in de 15 minutos antes até 15 minutos depois do início; 3 faltas em 30 dias suspendem por 7 dias.</summary>
    private static readonly AttendancePolicy Policy = new(TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(15), 3, TimeSpan.FromDays(30), TimeSpan.FromDays(7));

    [Fact]
    public void Janela_de_check_in_vai_de_antes_do_inicio_ate_a_tolerancia()
    {
        var window = Policy.CheckInWindow(TimeRange.FromDuration(Now, 60));

        Assert.Equal(Now.AddMinutes(-15), window.Start);
        Assert.Equal(Now.AddMinutes(15), window.End);
    }

    [Fact]
    public void Janela_de_check_in_nao_passa_do_termino()
    {
        var longTolerance = Policy with { CheckInClosesAfter = TimeSpan.FromMinutes(45) };

        var window = longTolerance.CheckInWindow(TimeRange.FromDuration(Now, 30));

        Assert.Equal(Now.AddMinutes(30), window.End);
    }

    [Fact]
    public void Abaixo_do_limite_os_nao_comparecimentos_so_sao_contados()
    {
        var standing = AttendanceStanding.Evaluate([Now.AddDays(-3), Now.AddDays(-1)], Now, Policy);

        Assert.Equal(2, standing.RecentNoShows);
        Assert.Null(standing.SuspendedUntil);
        Assert.False(standing.IsSuspendedAt(Now));
    }

    [Fact]
    public void Ao_atingir_o_limite_suspende_ate_o_ultimo_nao_comparecimento_mais_a_suspensao()
    {
        var last = Now.AddDays(-1);

        var standing = AttendanceStanding.Evaluate([Now.AddDays(-10), last, Now.AddDays(-5)], Now, Policy);

        Assert.Equal(3, standing.RecentNoShows);
        Assert.Equal(last.AddDays(7), standing.SuspendedUntil);
        Assert.True(standing.IsSuspendedAt(Now));
        Assert.False(standing.IsSuspendedAt(last.AddDays(7)));
    }

    [Fact]
    public void Nao_comparecimentos_fora_da_janela_ou_futuros_nao_contam()
    {
        var standing = AttendanceStanding.Evaluate([Now.AddDays(-31), Now.AddDays(-30), Now.AddDays(-2), Now.AddMinutes(10)], Now, Policy);

        Assert.Equal(1, standing.RecentNoShows);
        Assert.Null(standing.SuspendedUntil);
    }

    [Fact]
    public void Suspensao_vencida_deixa_de_valer()
    {
        var standing = AttendanceStanding.Evaluate([Now.AddDays(-20), Now.AddDays(-15), Now.AddDays(-10)], Now, Policy);

        Assert.Equal(3, standing.RecentNoShows);
        Assert.Null(standing.SuspendedUntil);
    }
}
