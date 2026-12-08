using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;

namespace Saea.Domain.Tests.Common;

public class TimeRangeTests
{
    private static DateTime Utc(int hour, int minute = 0) => new(2026, 11, 3, hour, minute, 0, DateTimeKind.Utc);

    [Fact]
    public void Periodo_valido_guarda_inicio_fim_e_duracao()
    {
        var period = TimeRange.FromDuration(Utc(13), 90);

        Assert.Equal(Utc(13), period.Start);
        Assert.Equal(Utc(14, 30), period.End);
        Assert.Equal(TimeSpan.FromMinutes(90), period.Duration);
    }

    [Fact]
    public void Termino_igual_ou_anterior_ao_inicio_viola_regra()
    {
        var ex = Assert.Throws<BusinessRuleException>(() => new TimeRange(Utc(14), Utc(13)));
        Assert.Equal(ErrorCodes.InvalidPeriod, ex.Code);

        Assert.Throws<BusinessRuleException>(() => new TimeRange(Utc(14), Utc(14)));
    }

    [Fact]
    public void Datas_fora_de_utc_violam_regra()
    {
        var local = new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Local);
        var unspecified = new DateTime(2026, 11, 3, 11, 0, 0, DateTimeKind.Unspecified);

        Assert.Throws<BusinessRuleException>(() => new TimeRange(local, Utc(15)));
        Assert.Throws<BusinessRuleException>(() => new TimeRange(Utc(13), unspecified));
    }

    [Theory]
    [InlineData(9, 10, false)]
    [InlineData(12, 13, false)]
    [InlineData(9, 11, true)]
    [InlineData(11, 13, true)]
    [InlineData(10, 12, true)]
    [InlineData(9, 13, true)]
    [InlineData(10, 11, true)]
    public void Sobreposicao_considera_intervalos_semiabertos(int startHour, int endHour, bool overlaps)
    {
        var booked = new TimeRange(Utc(10), Utc(12));
        var other = new TimeRange(Utc(startHour), Utc(endHour));

        Assert.Equal(overlaps, booked.Overlaps(other));
        Assert.Equal(overlaps, other.Overlaps(booked));
    }

    [Fact]
    public void Contem_o_inicio_mas_nao_o_termino()
    {
        var period = new TimeRange(Utc(10), Utc(12));

        Assert.True(period.Contains(Utc(10)));
        Assert.True(period.Contains(Utc(11, 59)));
        Assert.False(period.Contains(Utc(12)));
        Assert.False(period.Contains(Utc(9, 59)));
    }

    [Fact]
    public void Periodos_com_as_mesmas_datas_sao_iguais()
        => Assert.Equal(new TimeRange(Utc(10), Utc(12)), TimeRange.FromDuration(Utc(10), 120));
}
